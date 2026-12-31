using System.Collections;
using Ducks.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public class Popup : MonoBehaviour
    {
        private const float OpenTime = 0.34f;
        private const float CloseTime = 0.16f;
        private const float SmallSize = 0.7f;

        [SerializeField] private Transform window;
        [Tooltip("What the back button of the phone presses.")]
        [SerializeField] private Button backButton;

        private CanvasGroup _group;
        private Coroutine _moving;

        public void Open()
        {
            gameObject.SetActive(true);
            _group = GetComponent<CanvasGroup>();
            _group.interactable = false;
            Move(OpenRoutine());
        }

        public void Close()
        {
            _group.interactable = false;
            Move(CloseRoutine());
        }

        public void PressBack()
        {
            if (_group.interactable) backButton.onClick.Invoke();
        }

        private IEnumerator OpenRoutine()
        {
            yield return Tweener.Run(OpenTime, Easing.Linear, t =>
            {
                _group.alpha = Mathf.Min(1f, t * 3f);
                window.localScale = Vector3.one * Mathf.LerpUnclamped(SmallSize, 1f, Easing.OutBack(t));
            });
            _group.interactable = true;
        }

        private IEnumerator CloseRoutine()
        {
            float from = _group.alpha;
            yield return Tweener.Run(CloseTime, Easing.InQuad, t =>
            {
                _group.alpha = from * (1f - t);
                window.localScale = Vector3.one * Mathf.Lerp(1f, SmallSize, t);
            });
            gameObject.SetActive(false);
        }

        private void Move(IEnumerator routine)
        {
            if (_moving != null) StopCoroutine(_moving);
            _moving = StartCoroutine(routine);
        }
    }
}
