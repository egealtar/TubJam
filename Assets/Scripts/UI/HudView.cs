using System;
using Ducks.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text level;
        [SerializeField] private ProgressBar progress;
        [SerializeField] private Button settingsButton;
        [Tooltip("In the order of Helper.")]
        [SerializeField] private HelperButton[] helpers;
        [SerializeField] private GameObject helperMat;

        public event Action SettingsPressed;
        public event Action<Helper> HelperPressed;

        public ProgressBar Progress => progress;

        public void Setup()
        {
            settingsButton.onClick.AddListener(() => SettingsPressed?.Invoke());
            foreach (HelperButton helper in helpers) helper.Pressed += kind => HelperPressed?.Invoke(kind);
        }

        public void ShowLevel(int number) => level.text = "Level " + number;

        public void ShowMat(bool show) => helperMat.SetActive(show);

        public HelperButton Button(Helper helper) => helpers[(int)helper];
    }
}
