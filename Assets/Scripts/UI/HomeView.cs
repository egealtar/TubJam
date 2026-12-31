using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class HomeView : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private TMP_Text level;
        [SerializeField] private CoinCounter coins;
        [SerializeField] private HomeDuck[] ducks;

        public event Action PlayPressed;
        public event Action LevelsPressed;
        public event Action SettingsPressed;
        public event Action DuckTapped;

        public void Setup()
        {
            playButton.onClick.AddListener(() => PlayPressed?.Invoke());
            levelsButton.onClick.AddListener(() => LevelsPressed?.Invoke());
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
            foreach (HomeDuck duck in ducks) duck.Tapped += () => DuckTapped?.Invoke();
        }

        public void Show(int levelNumber, int coinCount)
        {
            level.text = "Level " + levelNumber;
            coins.Show(coinCount);
        }
    }
}
