using System;
using System.Collections.Generic;

namespace Ducks.Rules
{
    /// <summary>One breadth first search from the front edge tells for all ducks at once which of them are free.</summary>
    public class ExitMap
    {
        private const int Closed = int.MaxValue;

        private readonly Board _board;
        private readonly int[] _steps;
        private readonly int[] _queue;

        public ExitMap(Board board)
        {
            _board = board;
            _steps = new int[board.Cells.Length];
            _queue = new int[board.Cells.Length];
        }

        public void Measure()
        {
            Array.Fill(_steps, Closed);
            int count = 0;

            for (int cell = _steps.Length - _board.Width; cell < _steps.Length; cell++)
                count = Reach(cell, 1, count);

            for (int i = 0; i < count; i++)
                for (int side = 0; side < Board.Sides; side++)
                {
                    int next = _board.Next(_queue[i], side);
                    if (next >= 0) count = Reach(next, _steps[_queue[i]] + 1, count);
                }
        }

        public bool IsFree(int cell) => _board.Cells[cell].CanSwim && (_board.IsFrontRow(cell) || NextStep(cell) >= 0);

        public void FindPath(int cell, List<int> path)
        {
            path.Clear();
            path.Add(cell);
            while (!_board.IsFrontRow(cell))
            {
                cell = NextStep(cell);
                path.Add(cell);
            }
        }

        private int Reach(int cell, int steps, int count)
        {
            if (_board.Cells[cell].Kind != CellKind.Water || _steps[cell] != Closed) return count;
            _steps[cell] = steps;
            _queue[count] = cell;
            return count + 1;
        }

        private int NextStep(int cell)
        {
            int best = -1;
            for (int side = 0; side < Board.Sides; side++)
            {
                int next = _board.Next(cell, side);
                if (next >= 0 && _steps[next] < (best < 0 ? _steps[cell] : _steps[best])) best = next;
            }
            return best;
        }
    }
}
