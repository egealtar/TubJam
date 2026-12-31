using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ducks.PlayTests
{
    /// <summary>Touches the screen like a player: only what lies on top at that point feels it.</summary>
    public class Finger
    {
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        private PointerEventData _touch;
        private GameObject _pressed;
        private GameObject _clicked;

        public bool IsDown => _touch != null;

        public GameObject Press(Vector2 place)
        {
            _touch = new PointerEventData(EventSystem.current) { position = place };
            GameObject top = Top();
            if (top == null) return null;

            _touch.pointerPressRaycast = _touch.pointerCurrentRaycast;
            _pressed = ExecuteEvents.ExecuteHierarchy(top, _touch, ExecuteEvents.pointerDownHandler);
            _clicked = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top);
            return top;
        }

        public void Release()
        {
            GameObject top = Top();
            if (_pressed != null) ExecuteEvents.Execute(_pressed, _touch, ExecuteEvents.pointerUpHandler);
            if (_clicked != null && top != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) == _clicked)
                ExecuteEvents.Execute(_clicked, _touch, ExecuteEvents.pointerClickHandler);
            _touch = null;
            _pressed = null;
            _clicked = null;
        }

        public static void Tap(Component target)
        {
            var finger = new Finger();
            finger.Press(MiddleOf(target));
            finger.Release();
        }

        public static bool Reaches(Component target)
        {
            var finger = new Finger { _touch = new PointerEventData(EventSystem.current) { position = MiddleOf(target) } };
            GameObject top = finger.Top();
            return top != null && top.transform.IsChildOf(target.transform);
        }

        public static Vector2 MiddleOf(Component target)
        {
            var rect = (RectTransform)target.transform;
            return Camera.main.WorldToScreenPoint(rect.TransformPoint(rect.rect.center));
        }

        private GameObject Top()
        {
            EventSystem.current.RaycastAll(_touch, Hits);
            if (Hits.Count == 0) return null;
            _touch.pointerCurrentRaycast = Hits[0];
            return Hits[0].gameObject;
        }
    }
}
