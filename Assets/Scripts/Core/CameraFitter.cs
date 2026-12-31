using System.Collections;
using Ducks.Gameplay;
using UnityEngine;

namespace Ducks.Core
{
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        private const int LowerLeft = 0;
        private const int UpperLeft = 1;

        [SerializeField] private TubView tub;
        [Tooltip("The picture has to fit between these two.")]
        [SerializeField] private RectTransform topBar;
        [SerializeField] private RectTransform bottomBar;
        [Tooltip("The tray with a little room at both ends. A small tub comes closer until this fills the screen from side to side.")]
        [SerializeField] private float trayWidth = 8.5f;
        [Tooltip("The highest thing at the back and the lowest thing at the front, seen from the edge of the tub.")]
        [SerializeField] private Vector3 backTop = new Vector3(0f, 0.9f, 0.75f);
        [SerializeField] private Vector3 frontLow = new Vector3(0f, -0.9f, -3.1f);
        [Tooltip("The highest leaf of the plant. A tall screen shows it right below the top bar.")]
        [SerializeField] private Vector3 plantTop = new Vector3(0f, 0.8f, 3.95f);
        [SerializeField] private float trayDepth = -1.55f;
        [SerializeField] private float kickDuration = 0.25f;

        private readonly Vector3[] _corners = new Vector3[4];
        private Camera _camera;
        private Vector2Int _screen;
        private Rect _safeArea;
        private Vector3 _place;
        private Coroutine _kick;

        private void Awake() => _camera = GetComponent<Camera>();

        private void LateUpdate()
        {
            bool resized = _screen.x != _camera.pixelWidth || _screen.y != _camera.pixelHeight;
            if (resized || _safeArea != Screen.safeArea) Fit();
        }

        public void Fit()
        {
            Canvas.ForceUpdateCanvases();
            _screen = new Vector2Int(_camera.pixelWidth, _camera.pixelHeight);
            _safeArea = Screen.safeArea;

            Quaternion turn = transform.rotation;
            Quaternion back = Quaternion.Inverse(turn);
            Vector3 top = back * (backTop + Vector3.forward * tub.Back);
            Vector3 plant = back * (plantTop + Vector3.forward * tub.Back);
            Vector3 low = back * frontLow;
            Vector3 tray = back * (Vector3.forward * trayDepth);

            float half = Mathf.Tan(_camera.fieldOfView * Mathf.Deg2Rad / 2f);
            float topEdge = Edge(topBar, LowerLeft);
            float bottomEdge = Edge(bottomBar, UpperLeft);
            float high = topEdge * half;
            float deep = bottomEdge * half;

            // A point is seen at (y - up) / (far + z). Both edges have to match, that gives far and up.
            float far = (top.y - low.y - high * top.z + deep * low.z) / (high - deep);
            float farForWidth = Mathf.Max(trayWidth, tub.OuterWidth) / 2f / (half * _camera.aspect) - tray.z;
            far = Mathf.Max(far, farForWidth);
            float highest = top.y - high * (far + top.z);
            float lowest = low.y - deep * (far + low.z);
            float withPlant = plant.y - high * (far + plant.z);
            float up = withPlant < lowest ? withPlant : (highest + lowest) / 2f;

            _place = turn * new Vector3(0f, up, -far);
            transform.position = _place;
            tub.HideCutThings(_camera, bottomEdge / 2f + 0.5f, topEdge / 2f + 0.5f);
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

        private float Edge(RectTransform bar, int corner)
        {
            bar.GetWorldCorners(_corners);
            return _camera.WorldToViewportPoint(_corners[corner]).y * 2f - 1f;
        }
    }
}
