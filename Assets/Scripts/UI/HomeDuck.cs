using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ducks.UI
{
    public class HomeDuck : MonoBehaviour, IPointerDownHandler
    {
        private const float RockSpeed = 1.6f;
        private const float RockHeight = 4f;
        private const float RockTurn = 1.8f;
        private const float DipTime = 1.4f;
        private const float DipDepth = 20f;
        private const float DipTurn = 6f;
        private const float DipSwings = 3f;

        [Tooltip("Phase offset, so the ducks do not bob in sync.")]
        [SerializeField] private float phase;

        private RectTransform _rect;
        private Vector2 _place;
        private float _dip = 1f;

        public event Action Tapped;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _place = _rect.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _dip = 0f;
            Tapped?.Invoke();
        }

        private void Update()
        {
            _dip = Mathf.Min(1f, _dip + Time.deltaTime / DipTime);
            float swing = Mathf.Sin(_dip * Mathf.PI * 2f * DipSwings) * (1f - _dip) * (1f - _dip);
            float rock = Time.time * RockSpeed + phase;

            _rect.anchoredPosition = _place + Vector2.up * (Mathf.Sin(rock) * RockHeight - swing * DipDepth);
            _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(rock * 0.7f) * RockTurn + swing * DipTurn);
        }
    }
}
