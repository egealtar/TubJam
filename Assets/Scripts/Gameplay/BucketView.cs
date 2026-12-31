using System.Collections;
using Ducks.Data;
using Ducks.Rules;
using Ducks.Util;
using TMPro;
using UnityEngine;

namespace Ducks.Gameplay
{
    public class BucketView : MonoBehaviour
    {
        private const float KickSize = 0.16f;
        private const float KickTip = -20f;
        private const float KickDuration = 0.4f;

        [SerializeField] private ColorPalette palette;
        [SerializeField] private Transform body;
        [SerializeField] private MeshFilter nextDuck;
        [SerializeField] private TMP_Text count;

        private Coroutine _kick;

        public Vector3 Mouth => nextDuck.transform.position;

        public void Show(Cell cell)
        {
            count.text = cell.Waiting.ToString();
            count.transform.parent.gameObject.SetActive(cell.Waiting > 0);
            nextDuck.gameObject.SetActive(cell.Waiting > 0);
            if (cell.Waiting > 0) nextDuck.sharedMesh = palette.MeshOf(cell.Queue[cell.Poured]);
        }

        public void Kick()
        {
            if (_kick != null) StopCoroutine(_kick);
            _kick = StartCoroutine(Tweener.Run(KickDuration, Easing.OutBack, t => Tip(1f - t)));
        }

        private void OnDisable() => Tip(0f);

        private void Tip(float amount)
        {
            body.localScale = Vector3.one * (1f + KickSize * amount);
            body.localRotation = Quaternion.Euler(KickTip * amount, 0f, 0f);
        }
    }
}
