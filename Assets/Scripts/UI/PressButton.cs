using System.Collections;
using Ducks.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class PressButton : Button
    {
        private const float PressedSize = 0.92f;
        private const float DownTime = 0.05f;
        private const float UpTime = 0.22f;

        private Coroutine _moving;
        private Vector4 _touchPadding;

        protected override void Awake()
        {
            base.Awake();
            _touchPadding = targetGraphic.raycastPadding;
        }

        // Buttons ignore taps while their popup moves, but keep their normal color.
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Disabled && interactable) state = SelectionState.Normal;
            base.DoStateTransition(state, instant);
            float size = state == SelectionState.Pressed ? PressedSize : 1f;
            bool seen = isActiveAndEnabled && Application.isPlaying;
            if (seen) KeepTouchArea(size);
            if (!seen || instant)
            {
                transform.localScale = Vector3.one * size;
                return;
            }
            if (Mathf.Approximately(transform.localScale.x, size)) return;
            if (_moving != null) StopCoroutine(_moving);
            _moving = StartCoroutine(Scale(size));
        }

        // The touch area does not shrink with the button, otherwise a tap on the edge is released outside.
        private void KeepTouchArea(float size)
        {
            Vector2 rect = ((RectTransform)transform).rect.size / 2f;
            var half = new Vector4(rect.x, rect.y, rect.x, rect.y);
            targetGraphic.raycastPadding = half - (half - _touchPadding) / size;
        }

        private IEnumerator Scale(float size)
        {
            float from = transform.localScale.x;
            bool down = size < 1f;
            yield return Tweener.Run(down ? DownTime : UpTime, down ? Easing.OutQuad : Easing.OutBack, t =>
                transform.localScale = Vector3.one * Mathf.LerpUnclamped(from, size, t));
        }
    }
}
