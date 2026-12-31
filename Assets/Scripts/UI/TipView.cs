using TMPro;
using UnityEngine;

namespace Ducks.UI
{
    public class TipView : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;

        public void Show(string tip)
        {
            text.text = tip;
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
