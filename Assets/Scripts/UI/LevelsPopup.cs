using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class LevelsPopup : Popup
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Transform grid;
        [SerializeField] private LevelButton levelButton;

        private readonly List<LevelButton> _buttons = new List<LevelButton>();

        public event Action Closed;
        public event Action<int> Picked;

        private void Awake() => closeButton.onClick.AddListener(() => Closed?.Invoke());

        public void Fill(int count, int reached)
        {
            while (_buttons.Count < count)
            {
                LevelButton button = Instantiate(levelButton, grid);
                button.gameObject.SetActive(true);
                button.Pressed += index => Picked?.Invoke(index);
                _buttons.Add(button);
            }
            for (int i = 0; i < count; i++) _buttons[i].Show(i, reached);
        }
    }
}
