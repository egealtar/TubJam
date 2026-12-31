using System;
using System.Collections;
using Ducks.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class SwitchButton : MonoBehaviour
    {
        private const float SlideTime = 0.16f;

        [SerializeField] private Button button;
        [SerializeField] private Image track;
        [SerializeField] private RectTransform knob;
        [SerializeField] private Sprite onPicture;
        [SerializeField] private Sprite offPicture;
        [SerializeField] private float knobWay = 38f;

        private Coroutine _slide;

        public bool IsOn { get; private set; }

        public event Action Changed;

        private void Awake() => button.onClick.AddListener(() =>
        {
            Show(!IsOn);
            _slide = StartCoroutine(Slide());
            Changed?.Invoke();
        });

        public void Show(bool on)
        {
            if (_slide != null) StopCoroutine(_slide);
            IsOn = on;
            track.sprite = on ? onPicture : offPicture;
            knob.anchoredPosition = Vector2.right * Side;
        }

        private float Side => IsOn ? knobWay : -knobWay;

        private IEnumerator Slide() => Tweener.Run(SlideTime, Easing.OutQuad, t =>
            knob.anchoredPosition = Vector2.right * Mathf.Lerp(-Side, Side, t));
    }
}
