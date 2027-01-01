using System;
using System.Collections;
using Ducks.Util;
using UnityEngine;

namespace Ducks.UI
{
    /// <summary>A shower curtain that closes over the screen while the scene behind it changes.</summary>
    public class Curtain : MonoBehaviour
    {
        private const float CloseTime = 0.38f;
        private const float OpenTime = 0.42f;

        [SerializeField] private RectTransform left;
        [SerializeField] private RectTransform right;
        [SerializeField] private CanvasGroup logo;

        public bool IsMoving { get; private set; }

        // The closed curtain is identical to the launch screen.
        public void Lift() => Begin(OpenRoutine());

        public void Wipe(Action change) => Begin(WipeRoutine(change));

        private void Begin(IEnumerator routine)
        {
            IsMoving = true;
            gameObject.SetActive(true);
            StartCoroutine(routine);
        }

        private IEnumerator WipeRoutine(Action change)
        {
            yield return Tweener.Run(CloseTime, Easing.OutQuad, Show);
            change();
            yield return OpenRoutine();
        }

        private IEnumerator OpenRoutine()
        {
            Show(1f);
            yield return null;
            yield return Tweener.Run(OpenTime, Easing.InQuad, t => Show(1f - t));
            IsMoving = false;
            gameObject.SetActive(false);
        }

        // Squeezing the two halves sideways gathers the folds of the cloth.
        private void Show(float closed)
        {
            left.localScale = right.localScale = new Vector3(closed, 1f, 1f);
            logo.alpha = Mathf.InverseLerp(0.75f, 1f, closed);
        }
    }
}
