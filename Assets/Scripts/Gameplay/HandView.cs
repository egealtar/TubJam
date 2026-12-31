using System.Collections;
using Ducks.Util;
using UnityEngine;

namespace Ducks.Gameplay
{
    public class HandView : MonoBehaviour
    {
        private const float TapTime = 0.9f;
        private const float MoveTime = 0.25f;
        private const float Reach = 0.38f;

        [SerializeField] private Transform hand;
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
                    float away = t < 0.15f ? t / 0.15f : t > 0.75f ? (1f - t) / 0.25f : 1f;
                    hand.localPosition = new Vector3(Reach * 0.5f, -Reach, 0f) * Easing.InOutQuad(away);
                });
            }
        }
    }
}
