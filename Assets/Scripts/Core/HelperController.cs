using System;
using System.Collections;
using Ducks.Data;
using Ducks.Gameplay;
using Ducks.Rules;
using Ducks.Save;
using Ducks.UI;
using UnityEngine;

namespace Ducks.Core
{
    public class HelperController : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private BoardController board;
        [SerializeField] private UIManager ui;

        private GameStateMachine _state;
        private SaveData _save;
        private Round _round;
        private Helper _wanted;

        public event Action<Helper> Started;
        public event Action Used;
        public event Action Bought;

        public void Setup(GameStateMachine state, SaveData save)
        {
            _state = state;
            _save = save;
            ui.Hud.HelperPressed += OnPressed;
            ui.Shop.Accepted += Buy;
            ui.Shop.Declined += ui.ClosePopup;
        }

        public void Begin(Round round)
        {
            Stop();
            _round = round;
            ShowCounts();
        }

        public void Stop() => StopAllCoroutines();

        public void ShowRestored()
        {
            board.Restore();
            ui.Hud.Progress.SetLeft(_round.DucksToGo);
        }

        private void OnPressed(Helper helper)
        {
            if (!_state.IsPlaying || ui.HasPopup) return;
            if (_save.Helpers[(int)helper] > 0) StartCoroutine(UseRoutine(helper));
            else OpenShop(helper);
        }

        // Waits before and after, so that no duck and no star in the air gets lost.
        private IEnumerator UseRoutine(Helper helper)
        {
            _state.Current = GameState.Helping;
            yield return Calm();
            bool done = Use(helper);
            if (done)
            {
                _save.Helpers[(int)helper]--;
                ShowCounts();
                Started?.Invoke(helper);
            }
            else ui.Hud.Button(helper).Refuse();
            yield return Calm();
            _state.Current = GameState.Playing;
            if (done) Used?.Invoke();
        }

        private IEnumerator Calm()
        {
            while (!board.IsCalm || !ui.Hud.Progress.IsCalm) yield return null;
        }

        private bool Use(Helper helper)
        {
            switch (helper)
            {
                case Helper.Undo:
                    if (!_round.CanUndo) return false;
                    _round.Undo();
                    ShowRestored();
                    return true;
                case Helper.Shuffle:
                    if (!_round.Shuffle()) return false;
                    ShowRestored();
                    return true;
                default:
                    if (_round.NetColor() == null) return false;
                    board.Catch(_round.Net());
                    return true;
            }
        }

        private void OpenShop(Helper helper)
        {
            _wanted = helper;
            HelperInfo info = config.Helpers[(int)helper];
            ui.Shop.Fill(config.HelpersPerPack + " x " + helper, info.Text);
            ui.Shop.SetPicture(info.Picture);
            ui.Shop.SetMain(config.PackPrice.ToString(), _save.Coins >= config.PackPrice);
            ui.Shop.ShowCoins(_save.Coins, _save.Coins);
            ui.Open(ui.Shop);
        }

        private void Buy()
        {
            _save.Coins -= config.PackPrice;
            _save.Helpers[(int)_wanted] += config.HelpersPerPack;
            ShowCounts();
            ui.ClosePopup();
            Bought?.Invoke();
        }

        private void ShowCounts()
        {
            for (int i = 0; i < config.Helpers.Length; i++)
                ui.Hud.Button((Helper)i).Show(_save.Helpers[i], config.Helpers[i].Level, config.HasHelper((Helper)i, _save.Level));
            ui.Hud.ShowMat(config.HasHelper(Helper.Undo, _save.Level));
        }
    }
}
