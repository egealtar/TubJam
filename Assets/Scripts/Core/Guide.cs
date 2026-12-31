using System.Collections.Generic;
using Ducks.Data;
using Ducks.Gameplay;
using Ducks.Rules;
using Ducks.UI;
using UnityEngine;

namespace Ducks.Core
{
    public class Guide : MonoBehaviour
    {
        private const int SearchTries = 2000;
        private const float HintPause = 3f;
        private const float FingerHeight = 0.35f;

        [SerializeField] private GameConfig config;
        [SerializeField] private BoardController board;
        [SerializeField] private UIManager ui;
        [SerializeField] private HandView hand;
        [SerializeField] private TipView tip;

        private Round _round;
        private string[] _tips;
        private int _tap;
        private float _idle;
        private bool _pointing;

        private bool HasTip => _tips != null && _tap < _tips.Length;

        public void Begin(Round round, Lesson lesson)
        {
            Stop();
            _round = round;
            _tips = lesson?.Tips;
            _tap = round.Log.Count;
        }

        public void Stop()
        {
            _round = null;
            _pointing = false;
            hand.Hide();
            tip.Hide();
        }

        public void OnMove()
        {
            _tap++;
            _idle = 0f;
            _pointing = false;
            hand.Hide();
            tip.Hide();
        }

        private void Update()
        {
            if (_round == null || _round.Result != Result.Playing || ui.HasPopup || ui.IsWiping) return;

            if (HasTip && !_pointing && board.IsCalm) Point();
            _idle += Time.deltaTime;
            if (HasTip || _idle < config.HintDelay || !board.IsCalm) return;

            board.DuckAt(BestMove()).ShowHint();
            _idle = config.HintDelay - HintPause;
        }

        private void Point()
        {
            _pointing = true;
            tip.Show(_tips[_tap]);
            hand.PointAt(board.PlaceOf(BestMove()) + Vector3.up * FingerHeight);
        }

        private int BestMove()
        {
            List<int> way = Solver.Solve(_round, SearchTries);
            return way != null ? way[0] : Bot.Pick(_round);
        }
    }
}
