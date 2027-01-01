using System.Collections;
using Ducks.Util;
using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>Shows where to tap in the first levels.</summary>
    public class TapMarker : MonoBehaviour
    {
        private const float TapTime = 1.1f;
        private const float MoveTime = 0.25f;
        private const float PressedSize = 0.72f;

        [SerializeField] private Transform dot;
        [SerializeField] private ParticleSystem ring;

        private Coroutine _tapping;

        public void PointAt(Vector3 place)
        {
            bool wasHidden = !gameObject.activeSelf;
            gameObject.SetActive(true);
            if (_tapping != null) StopCoroutine(_tapping);
            _tapping = StartCoroutine(TapRoutine(wasHidden ? place : transform.position, place));
        }

        public void Hide() => gameObject.SetActive(false);

        private IEnumerator TapRoutine(Vector3 from, Vector3 to)
        {
            yield return Tweener.Run(MoveTime, Easing.OutCubic, t => transform.position = Vector3.Lerp(from, to, t));
            while (true)
            {
                ring.Play();
                yield return Tweener.Run(TapTime, Easing.Linear, t =>
                {
                    float lifted = t < 0.2f ? t / 0.2f : t > 0.8f ? (1f - t) / 0.2f : 1f;
                    dot.localScale = Vector3.one * Mathf.Lerp(PressedSize, 1f, Easing.InOutQuad(lifted));
                });
            }
        }
    }
}
