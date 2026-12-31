using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ducks.UI
{
    public class HomeDuck : MonoBehaviour, IPointerDownHandler
    {
        private const float RockSpeed = 1.6f;
        private const float RockHeight = 5f;
        private const float RockTurn = 1.8f;
        private const float HopTime = 0.5f;
        private const float HopHeight = 60f;
        private const float HopSquash = 0.10f;

        [Tooltip("So that the ducks do not rock in step.")]
        [SerializeField] private float phase;

        private RectTransform _rect;
        private Vector2 _place;
        private float _hop = 1f;

        public event Action Tapped;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _place = _rect.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _hop = 0f;
            Tapped?.Invoke();
        }

        private void Update()
        {
            _hop = Mathf.Min(1f, _hop + Time.deltaTime / HopTime);
            float rock = Time.time * RockSpeed + phase;
            float air = Mathf.Sin(_hop * Mathf.PI);
            float squash = Mathf.Sin(_hop * Mathf.PI * 3f) * (1f - _hop) * HopSquash;

            _rect.anchoredPosition = _place + Vector2.up * (Mathf.Sin(rock) * RockHeight + air * HopHeight);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(rock * 0.7f) * RockTurn);
            _rect.localScale = new Vector3(1f + squash, 1f - squash, 1f);
        }
    }
}
