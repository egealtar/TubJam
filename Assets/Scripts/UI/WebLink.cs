using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    /// <summary>A button that opens a page in the browser.</summary>
    [RequireComponent(typeof(Button))]
    public class WebLink : MonoBehaviour
    {
        [SerializeField] private string address;

        private void Awake() => GetComponent<Button>().onClick.AddListener(() => Application.OpenURL(address));
    }
}
