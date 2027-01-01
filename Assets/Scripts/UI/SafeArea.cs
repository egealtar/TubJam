using UnityEngine;

namespace Ducks.UI
{
    public class SafeArea : MonoBehaviour
    {
        [Tooltip("Share of the lower inset that is kept free. The home indicator is much thinner than the inset.")]
        [Range(0f, 1f)]
        [SerializeField] private float bottomShare = 1f;

        private Rect _area;
        private Vector2Int _screen;

        private void Awake() => Fit();

        private void Update()
        {
            if (Screen.safeArea != _area || Screen.width != _screen.x || Screen.height != _screen.y) Fit();
        }

        private void Fit()
        {
            _area = Screen.safeArea;
            _screen = new Vector2Int(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(_area.xMin / _screen.x, _area.yMin * bottomShare / _screen.y);
            rect.anchorMax = new Vector2(_area.xMax / _screen.x, _area.yMax / _screen.y);
        }
    }
}
