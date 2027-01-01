using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class MessagePopup : Popup
    {
        private const float CoinDelay = 0.6f;
        private const float OffAlpha = 0.45f;

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Image picture;
        [SerializeField] private Button mainButton;
        [SerializeField] private TMP_Text mainLabel;
        [Tooltip("Label and price on the main button. Optional.")]
        [SerializeField] private CanvasGroup priceRow;
        [SerializeField] private Button secondButton;
        [SerializeField] private CoinCounter coins;
        [Tooltip("Coins won in this level. Optional.")]
        [SerializeField] private TMP_Text gain;

        public event Action Accepted;
        public event Action Declined;

        public CoinCounter Coins => coins;

        private void Awake()
        {
            mainButton.onClick.AddListener(() => Accepted?.Invoke());
            if (secondButton != null) secondButton.onClick.AddListener(() => Declined?.Invoke());
        }

        public void Fill(string newTitle, string newText)
        {
            title.text = newTitle;
            text.text = newText;
        }

        public void SetPicture(Sprite sprite) => picture.sprite = sprite;

        public void ShowCoins(int before, int now)
        {
            coins.CountUp(before, now, CoinDelay);
            if (gain == null) return;
            gain.gameObject.SetActive(now > before);
            gain.text = "+" + (now - before);
        }

        public void SetMain(string label, bool possible = true)
        {
            mainLabel.text = label;
            mainButton.interactable = possible;
            if (priceRow != null) priceRow.alpha = possible ? 1f : OffAlpha;
        }
    }
}
