using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ducks.UI
{
    public class UIManager : MonoBehaviour
    {
        [SerializeField] private HomeView home;
        [SerializeField] private HudView hud;
        [SerializeField] private Curtain curtain;
        [SerializeField] private MessagePopup win;
        [SerializeField] private MessagePopup lose;
        [SerializeField] private MessagePopup news;
        [SerializeField] private MessagePopup shop;
        [SerializeField] private SettingsPopup settings;
        [SerializeField] private LevelsPopup levels;
        [SerializeField] private RectTransform canvas;
        [SerializeField] private Camera view;

        private Popup _open;

        public HomeView Home => home;
        public HudView Hud => hud;
        public MessagePopup Win => win;
        public MessagePopup Lose => lose;
        public MessagePopup News => news;
        public MessagePopup Shop => shop;
        public SettingsPopup Settings => settings;
        public LevelsPopup Levels => levels;

        public bool HasPopup => _open != null;
        public bool IsWiping => curtain.IsMoving;

        public event Action BackPressed;
        public event Action PopupOpened;
        public event Action WipeStarted;

        public void Setup()
        {
            home.Setup();
            hud.Setup();
            curtain.Lift();
        }

        public void ShowHome(bool show)
        {
            home.gameObject.SetActive(show);
            hud.gameObject.SetActive(!show);
        }

        public void Open(Popup popup)
        {
            if (IsWiping) return;
            ClosePopup();
            _open = popup;
            popup.Open();
            PopupOpened?.Invoke();
        }

        public void ClosePopup()
        {
            if (_open != null) _open.Close();
            _open = null;
        }

        public void Wipe(Action change)
        {
            if (IsWiping) return;
            ClosePopup();
            curtain.Wipe(change);
            WipeStarted?.Invoke();
        }

        public Vector3 OnCanvas(Vector3 world)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(canvas, view.WorldToScreenPoint(world), view, out Vector3 point);
            return point;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame || IsWiping) return;
            if (HasPopup) _open.PressBack();
            else BackPressed?.Invoke();
        }
    }
}
