using System;
using Ducks.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ducks.Core
{
    /// <summary>Lies behind all buttons, so a finger on a button never taps the tub.</summary>
    public class InputRouter : Blocker, IPointerDownHandler
    {
        public event Action<Vector2> Pressed;

        public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke(eventData.position);
    }
}
