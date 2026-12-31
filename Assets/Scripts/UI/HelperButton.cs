using System;
using System.Collections;
using Ducks.Data;
using Ducks.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    public class HelperButton : MonoBehaviour
    {
        private const float ShakeTime = 0.35f;
        private const float ShakeWay = 14f;

        [SerializeField] private Helper helper;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform picture;
        [SerializeField] private TMP_Text count;
        [SerializeField] private GameObject countBadge;
        [SerializeField] private GameObject plusBadge;
        [SerializeField] private GameObject lockSign;
        [SerializeField] private TMP_Text label;

        private Coroutine _shake;

        public event Action<Helper> Pressed;

        private void Awake() => button.onClick.AddListener(() => Pressed?.Invoke(helper));

        public void Show(int left, int unlockLevel, bool unlocked)
        {
            button.interactable = unlocked;
            picture.gameObject.SetActive(unlocked);
            lockSign.SetActive(!unlocked);
            countBadge.SetActive(unlocked && left > 0);
            plusBadge.SetActive(unlocked && left == 0);
            count.text = left.ToString();
            label.text = unlocked ? helper.ToString() : "Level " + unlockLevel;
        }

        public void Refuse()
        {
            if (_shake != null) StopCoroutine(_shake);
            _shake = StartCoroutine(Tweener.Run(ShakeTime, Easing.Linear, t =>
                picture.anchoredPosition = Vector2.right * (ShakeWay * (1f - t) * Mathf.Sin(t * Mathf.PI * 6f))));
        }
    }
}
