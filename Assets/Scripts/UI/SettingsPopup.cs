using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class SettingsPopup : Popup
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private SwitchButton sound;
        [SerializeField] private SwitchButton music;
        [SerializeField] private SwitchButton vibration;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private GameObject levelButtons;
        [SerializeField] private WebLink privacyPolicy;

        public event Action Closed;
        public event Action HomePressed;
        public event Action RestartPressed;
        public event Action Changed;

        public bool Sound => sound.IsOn;
        public bool Music => music.IsOn;
        public bool Vibration => vibration.IsOn;

        private void Awake()
        {
            closeButton.onClick.AddListener(() => Closed?.Invoke());
            resumeButton.onClick.AddListener(() => Closed?.Invoke());
            homeButton.onClick.AddListener(() => HomePressed?.Invoke());
            restartButton.onClick.AddListener(() => RestartPressed?.Invoke());
            sound.Changed += () => Changed?.Invoke();
            music.Changed += () => Changed?.Invoke();
            vibration.Changed += () => Changed?.Invoke();
        }

        public void Fill(bool soundOn, bool musicOn, bool vibrationOn, bool inLevel)
        {
            sound.Show(soundOn);
            music.Show(musicOn);
            vibration.Show(vibrationOn);
            title.text = inLevel ? "Paused" : "Settings";
            levelButtons.SetActive(inLevel);
            closeButton.gameObject.SetActive(!inLevel);
            privacyPolicy.gameObject.SetActive(!inLevel);
        }
    }
}
