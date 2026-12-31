using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text number;
        [SerializeField] private GameObject clearedSign;
        [SerializeField] private GameObject nextSign;
        [SerializeField] private GameObject lockSign;

        private int _index;

        public event Action<int> Pressed;

        private void Awake() => button.onClick.AddListener(() => Pressed?.Invoke(_index));

        public void Show(int index, int reached)
        {
            _index = index;
            number.text = (index + 1).ToString();
            button.interactable = index <= reached;
            number.gameObject.SetActive(index <= reached);
            clearedSign.SetActive(index < reached);
            nextSign.SetActive(index == reached);
            lockSign.SetActive(index > reached);
        }
    }
}
