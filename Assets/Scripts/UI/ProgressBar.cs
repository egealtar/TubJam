using System;
using System.Collections;
using System.Collections.Generic;
using Ducks.Util;
using TMPro;
using UnityEngine;

namespace Ducks.UI
{
    public class ProgressBar : MonoBehaviour
    {
        private const float FlightTime = 0.55f;
        private const float FlightCurve = 260f;
        private const float BumpTime = 0.3f;
        private const float BumpSize = 0.12f;
        private const float Spring = 220f;
        private const float Damping = 16f;

        [Tooltip("Anchored to the left. Its width goes from its own height to the width of the parent.")]
        [SerializeField] private RectTransform fill;
        [SerializeField] private RectTransform counter;
        [SerializeField] private TMP_Text count;
        [SerializeField] private ParticleSystem sparkle;
        [SerializeField] private RectTransform[] bubbles;

        private readonly Stack<RectTransform> _free = new Stack<RectTransform>();
        private float _filled;
        private float _speed;
        private int _total;
        private int _left;

        public event Action BubbleArrived;

        public bool IsCalm => _free.Count == bubbles.Length;

        public void Begin(int total, int left)
        {
            StopAllCoroutines();
            _free.Clear();
            foreach (RectTransform bubble in bubbles)
            {
                bubble.gameObject.SetActive(false);
                _free.Push(bubble);
            }
            _total = total;
            _speed = 0f;
            SetLeft(left);
            _filled = Goal;
            counter.localScale = Vector3.one;
        }

        public void SetLeft(int left)
        {
            _left = left;
            count.text = left.ToString();
        }

        public void Fly(Vector3 from, int ducks)
        {
            if (_free.Count > 0) StartCoroutine(FlyRoutine(_free.Pop(), from, ducks));
            else SetLeft(_left - ducks);
        }

        private float Goal => _total == 0 ? 0f : 1f - (float)_left / _total;

        private void Update()
        {
            _speed += ((Goal - _filled) * Spring - _speed * Damping) * Time.deltaTime;
            _filled += _speed * Time.deltaTime;
            float height = fill.sizeDelta.y;
            float width = Mathf.Lerp(height, ((RectTransform)fill.parent).rect.width, _filled);
            if (Mathf.Abs(width - fill.sizeDelta.x) > 0.1f) fill.sizeDelta = new Vector2(width, height);
            fill.gameObject.SetActive(_filled > 0.001f);
        }

        private IEnumerator FlyRoutine(RectTransform bubble, Vector3 from, int ducks)
        {
            bubble.position = from;
            Vector2 start = bubble.localPosition;
            Vector2 side = Vector2.right * (start.x < 0f ? -FlightCurve : FlightCurve);
            bubble.gameObject.SetActive(true);
            yield return Tweener.Run(FlightTime, Easing.InOutQuad, t =>
            {
                Vector2 end = counter.localPosition;
                Vector2 middle = (start + end) / 2f + side;
                bubble.localPosition = Vector2.Lerp(Vector2.Lerp(start, middle, t), Vector2.Lerp(middle, end, t), t);
                bubble.localScale = Vector3.one * Mathf.Lerp(1.25f, 0.6f, t) * Mathf.Min(1f, t * 8f);
            });
            bubble.gameObject.SetActive(false);
            _free.Push(bubble);
            SetLeft(_left - ducks);
            sparkle.Play();
            BubbleArrived?.Invoke();
            yield return Tweener.Run(BumpTime, Easing.Linear, t =>
                counter.localScale = Vector3.one * (1f + BumpSize * Mathf.Sin(t * Mathf.PI)));
        }
    }
}
