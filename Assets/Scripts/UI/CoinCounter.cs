using System;
using System.Collections;
using Ducks.Util;
using TMPro;
using UnityEngine;

namespace Ducks.UI
{
    public class CoinCounter : MonoBehaviour
    {
        private const float CountTime = 0.6f;
        private const float BumpSize = 0.15f;

        [SerializeField] private TMP_Text count;
        [SerializeField] private Transform coin;

        public event Action Counted;

        public void Show(int coins) => count.text = coins.ToString();

        public void CountUp(int from, int to, float delay)
        {
            Show(from);
            coin.localScale = Vector3.one;
            if (from != to) StartCoroutine(CountRoutine(from, to, delay));
        }

        private IEnumerator CountRoutine(int from, int to, float delay)
        {
            yield return new WaitForSeconds(delay);
            Counted?.Invoke();
            yield return Tweener.Run(CountTime, Easing.OutQuad, t =>
            {
                Show(Mathf.RoundToInt(Mathf.Lerp(from, to, t)));
                coin.localScale = Vector3.one * (1f + BumpSize * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)));
            });
        }
    }
}
