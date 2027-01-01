using System;
using Ducks.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ducks.Core
{
    /// <summary>Receives the taps that no button has handled.</summary>
    public class InputRouter : Blocker, IPointerDownHandler
    {
        public event Action<Vector2> Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke(eventData.position);
    }
}
