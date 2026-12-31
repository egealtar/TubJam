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

        // A popup that still moves takes no taps, but its buttons keep their color.
        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Disabled && interactable) state = SelectionState.Normal;
            base.DoStateTransition(state, instant);
            float size = state == SelectionState.Pressed ? PressedSize : 1f;
            if (!isActiveAndEnabled || instant || !Application.isPlaying)
            {
                transform.localScale = Vector3.one * size;
                return;
            }
            if (Mathf.Approximately(transform.localScale.x, size)) return;
            if (_moving != null) StopCoroutine(_moving);
            _moving = StartCoroutine(Scale(size));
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
