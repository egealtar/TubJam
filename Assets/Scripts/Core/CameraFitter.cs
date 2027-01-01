using System.Collections;
using Ducks.Gameplay;
using UnityEngine;

namespace Ducks.Core
{
    /// <summary>
    /// Fits the board between the two bars of the HUD. The tray always lies right above the lower bar,
    /// the tub is centered in the space that is left.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        private const int LowerLeft = 0;
        private const int UpperLeft = 1;
        private const float Tolerance = 0.001f;

        [SerializeField] private TubView tub;
        [Tooltip("Canvas of the two bars.")]
        [SerializeField] private RectTransform canvas;
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [Tooltip("Visible width at the front edge of the tub, in cells.")]
        [SerializeField] private float visibleWidth = 7f;
        [Tooltip("Front edge of the tub.")]
        [SerializeField] private Vector3 tubFront = new Vector3(0f, 0.3f, -1.5f);
        [Tooltip("Top of the tap, relative to the back edge of the tub.")]
        [SerializeField] private Vector3 tapTop = new Vector3(0f, 1.2f, 0.3f);
        [Tooltip("Lower front edge of the tray, relative to the tray.")]
        [SerializeField] private Vector3 trayFront = new Vector3(0f, -0.4f, -0.53f);
        [SerializeField] private Transform tray;
        [Tooltip("Smallest distance of the tray from the front row.")]
        [SerializeField] private float trayDistance = 3.2f;
        [SerializeField] private float kickDuration = 0.25f;

        private readonly Vector3[] _corners = new Vector3[4];
        private Camera _camera;
        private float _aspect;
        private float _high;
        private float _deep;
        private Vector3 _place;
        private Coroutine _kick;

        private void Awake() => _camera = GetComponent<Camera>();

        private void LateUpdate()
        {
            bool moved = Mathf.Abs(Edge(topBar, LowerLeft) - _high) > Tolerance || Mathf.Abs(Edge(bottomBar, UpperLeft) - _deep) > Tolerance;
            if (moved || !Mathf.Approximately(_camera.aspect, _aspect)) Fit();
        }

        public void Fit()
        {
            Canvas.ForceUpdateCanvases();
            _aspect = _camera.aspect;
            _high = Edge(topBar, LowerLeft);
            _deep = Edge(bottomBar, UpperLeft);

            // Everything below is in camera space. A point is seen at (y - up) / (distance + z).
            Quaternion turn = transform.rotation;
            Quaternion toCamera = Quaternion.Inverse(turn);
            Vector3 top = toCamera * (tapTop + Vector3.forward * tub.Back);
            Vector3 low = toCamera * (PlaceTray(trayDistance) + trayFront);
            Vector3 away = toCamera * Vector3.back;

            float half = Mathf.Tan(_camera.fieldOfView * Mathf.Deg2Rad / 2f);
            float high = _high * half;
            float deep = _deep * half;

            float distance = visibleWidth / 2f / (half * _camera.aspect) - (toCamera * tubFront).z;
            float room = distance * (high - deep) - (top.y - low.y - high * top.z + deep * low.z);
            if (room < 0f)
            {
                distance -= room / (high - deep);
            }
            else
            {
                float shift = room / 2f / (deep * away.z - away.y);
                PlaceTray(trayDistance + shift);
                low += away * shift;
            }
            float up = low.y - deep * (distance + low.z);

            _place = turn * new Vector3(0f, up, -distance);
            transform.position = _place;
        }

        public void Kick(float strength)
        {
            if (_kick != null) StopCoroutine(_kick);
            _kick = StartCoroutine(KickRoutine(strength));
        }

        private IEnumerator KickRoutine(float strength)
        {
            for (float time = 0f; time < kickDuration; time += Time.deltaTime)
            {
                float t = time / kickDuration;
                transform.position = _place + transform.forward * (strength * (1f - t) * Mathf.Cos(t * Mathf.PI * 3f));
                yield return null;
            }
            transform.position = _place;
        }

        private Vector3 PlaceTray(float distance)
        {
            Vector3 place = tray.position;
            place.z = -distance;
            return tray.position = place;
        }

        /// <summary>-1 is the bottom of the screen, 1 the top. Measured in the canvas, which follows the camera one frame later.</summary>
        private float Edge(RectTransform bar, int corner)
        {
            bar.GetWorldCorners(_corners);
            return canvas.InverseTransformPoint(_corners[corner]).y / canvas.rect.yMax;
        }
    }
}
