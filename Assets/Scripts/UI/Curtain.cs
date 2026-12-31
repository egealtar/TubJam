using System;
using System.Collections;
using Ducks.Util;
using UnityEngine;

namespace Ducks.UI
{
    public class Curtain : MonoBehaviour
    {
        private const float RiseTime = 0.38f;
        private const float LeaveTime = 0.42f;

        [SerializeField] private RectTransform foam;

        public bool IsMoving { get; private set; }

        private float Way => ((RectTransform)transform).rect.height / 2f + foam.rect.height / 2f;

        // The closed curtain looks like the launch screen.
        public void Lift() => Begin(LeaveRoutine());

        public void Wipe(Action change) => Begin(WipeRoutine(change));

        private void Begin(IEnumerator routine)
        {
            IsMoving = true;
            gameObject.SetActive(true);
            StartCoroutine(routine);
        }

        private IEnumerator WipeRoutine(Action change)
        {
            float way = Way;
            yield return Tweener.Run(RiseTime, Easing.OutQuad, t => foam.anchoredPosition = Vector2.up * Mathf.Lerp(-way, 0f, t));
            change();
            yield return LeaveRoutine();
        }

        private IEnumerator LeaveRoutine()
        {
            float way = Way;
            yield return null;
            yield return Tweener.Run(LeaveTime, Easing.InQuad, t => foam.anchoredPosition = Vector2.up * Mathf.Lerp(0f, way, t));
            IsMoving = false;
            gameObject.SetActive(false);
        }
    }
}
