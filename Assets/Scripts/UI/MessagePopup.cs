using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class MessagePopup : Popup
    {
        private const float CoinDelay = 0.6f;

        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text text;
        [SerializeField] private Image picture;
        [SerializeField] private Button mainButton;
        [SerializeField] private TMP_Text mainLabel;
        [SerializeField] private Button secondButton;
        [SerializeField] private CoinCounter coins;
        [Tooltip("Shows how many coins were won. May be empty.")]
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
        }
    }
}
