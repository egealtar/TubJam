using System;
using System.Collections.Generic;

namespace Ducks.Rules
{
    public enum Result
    {
        Playing,
        Won,
        TrayFull,
        Stuck
    }

    public class Move
    {
        public Duck Duck;
        public readonly List<int> Path = new List<int>();
        public readonly List<Duck> Match = new List<Duck>(MatchResolver.MatchSize);
    }

    /// <summary>Every rule of one level. A tap is settled at once, the views only play what happened.</summary>
    public class Round
    {
        public const int TraySize = 7;
        public const int ShuffleEntry = -1;
        public const int NetEntry = -2;

        private const int RescueMoves = 3;
        private const int ShuffleTries = 40;
        private const int ShuffleSearch = 400;

        public readonly Board Board;
        public readonly ExitMap Exits;
        public readonly List<Duck> Tray = new List<Duck>(TraySize);

        // A cell for a tap, a negative number for a helper. Enough to replay the round.
        public readonly List<int> Log = new List<int>();

        private readonly Stack<Snapshot> _past = new Stack<Snapshot>();
        private readonly int _seed;

        public Result Result { get; private set; }

        public bool CanUndo => Log.Count > 0 && Log[Log.Count - 1] >= 0;

        private struct Snapshot
        {
            public Cell[] Cells;
            public Duck[] Tray;
        }

        public Round(int width, int height, Cell[] cells, int seed = 0)
        {
            _seed = seed;
            Board = new Board(width, height, cells);
            Exits = new ExitMap(Board);

            int id = 0;
            for (int i = 0; i < Board.Cells.Length; i++)
            {
                Board.Cells[i].Id = id;
                if (Board.Cells[i].Kind == CellKind.Duck) id++;
                else id += Board.Cells[i].Waiting;
            }
            Settle();
        }

        public Round(Round other)
        {
            Board = new Board(other.Board.Width, other.Board.Height, other.Board.Cells);
            Exits = new ExitMap(Board);
            CopyFrom(other);
        }

        public void CopyFrom(Round other)
        {
            Board.CopyFrom(other.Board.Cells);
            Tray.Clear();
            Tray.AddRange(other.Tray);
            Settle();
        }

        public int DucksLeft
        {
            get
            {
                int count = 0;
                foreach (Cell cell in Board.Cells) count += cell.Kind == CellKind.Duck ? 1 : cell.Waiting;
                return count;
            }
        }

        public int DucksToGo => DucksLeft + Tray.Count;

        public bool CanTap(int cell) => Result == Result.Playing && Exits.IsFree(cell);

        public Move Tap(int cell)
        {
            Remember(cell);
            var move = new Move();
            Exits.FindPath(cell, move.Path);
            move.Duck = Take(cell, move.Match);
            return move;
        }

        public Duck Take(int cell, List<Duck> match = null)
        {
            Duck duck = Leave(cell);
            Tray.Insert(MatchResolver.PlaceFor(Tray, duck.Color), duck);
            if (MatchResolver.TakeMatch(Tray, duck.Color, match)) Melt();
            Settle();
            return duck;
        }

        public void Undo()
        {
            Snapshot last = _past.Pop();
            Board.CopyFrom(last.Cells);
            Tray.Clear();
            Tray.AddRange(last.Tray);
            Log.RemoveAt(Log.Count - 1);
            Settle();
        }

        public bool Shuffle()
        {
            Remember(ShuffleEntry);
            var random = new Random(_seed * 1000 + Log.Count);
            var cells = new List<int>();
            for (int i = 0; i < Board.Cells.Length; i++)
                if (Board.Cells[i].Kind == CellKind.Duck) cells.Add(i);

            for (int i = 0; i < ShuffleTries; i++)
            {
                Mix(cells, random);
                if (Solver.Solve(this, ShuffleSearch) != null) return true;
            }
            Undo();
            return false;
        }

        public DuckColor? NetColor()
        {
            DuckColor? best = null;
            int most = -1;
            for (int i = 0; i < DuckColors.Count; i++)
            {
                var color = (DuckColor)i;
                int inTray = MatchResolver.Count(Tray, color);
                int onBoard = 0;
                foreach (Cell cell in Board.Cells)
                    if (cell.Kind == CellKind.Duck && cell.Color == color) onBoard++;

                if (onBoard == 0 || inTray + onBoard < MatchResolver.MatchSize || inTray <= most) continue;
                most = inTray;
                best = color;
            }
            return best;
        }

        public Move Net()
        {
            DuckColor color = NetColor().Value;
            Remember(NetEntry);
            var move = new Move();
            for (int cell = Board.Cells.Length - 1; move.Match.Count == 0; cell--)
            {
                if (Board.Cells[cell].Kind != CellKind.Duck || Board.Cells[cell].Color != color) continue;
                Tray.Insert(MatchResolver.PlaceFor(Tray, color), Leave(cell));
                MatchResolver.TakeMatch(Tray, color, move.Match);
            }
            Melt();
            Settle();
            return move;
        }

        public void Rescue()
        {
            do
            {
                for (int i = 0; i < RescueMoves && _past.Count > 0; i++) Undo();
            }
            while (!Shuffle() && _past.Count > 0);
        }

        public bool Replay(IEnumerable<int> log)
        {
            foreach (int entry in log)
                if (!Replay(entry)) return false;
            return true;
        }

        private bool Replay(int entry)
        {
            if (Result != Result.Playing || entry >= Board.Cells.Length) return false;
            if (entry >= 0 && !CanTap(entry)) return false;
            if (entry == NetEntry && NetColor() == null) return false;

            if (entry == ShuffleEntry) return Shuffle();
            if (entry >= 0) Tap(entry);
            else if (entry == NetEntry) Net();
            else return false;
            return true;
        }

        private Duck Leave(int cell)
        {
            Cell left = Board.Cells[cell];
            Board.Cells[cell] = default;
            for (int side = 0; side < Board.Sides; side++)
            {
                int next = Board.Next(cell, side);
                if (next >= 0) Board.Cells[next].Foam = false;
            }
            return new Duck(left.Id, left.Color);
        }

        private void Melt()
        {
            for (int i = 0; i < Board.Cells.Length; i++)
                if (Board.Cells[i].Ice > 0) Board.Cells[i].Ice--;
        }

        private void Settle()
        {
            Pour();
            Exits.Measure();
            Result = Decide();
        }

        private void Pour()
        {
            for (int i = 0; i < Board.Cells.Length; i++)
            {
                if (Board.Cells[i].Waiting == 0) continue;
                int front = Board.InFrontOf(i);
                if (front < 0 || Board.Cells[front].Kind != CellKind.Water) continue;

                Cell bucket = Board.Cells[i];
                Board.Cells[front] = new Cell
                {
                    Kind = CellKind.Duck,
                    Color = bucket.Queue[bucket.Poured],
                    Id = bucket.Id + bucket.Poured
                };
                Board.Cells[i].Poured++;
            }
        }

        private Result Decide()
        {
            if (Tray.Count >= TraySize) return Result.TrayFull;
            bool empty = Tray.Count == 0;
            for (int i = 0; i < Board.Cells.Length; i++)
            {
                if (Exits.IsFree(i)) return Result.Playing;
                if (Board.Cells[i].Kind == CellKind.Duck || Board.Cells[i].Waiting > 0) empty = false;
            }
            return empty ? Result.Won : Result.Stuck;
        }

        private void Mix(List<int> cells, Random random)
        {
            for (int i = cells.Count - 1; i > 0; i--)
            {
                int a = cells[i];
                int b = cells[random.Next(i + 1)];
                (Board.Cells[a], Board.Cells[b]) = (Board.Cells[b], Board.Cells[a]);
            }
        }

        private void Remember(int entry)
        {
            _past.Push(new Snapshot { Cells = (Cell[])Board.Cells.Clone(), Tray = Tray.ToArray() });
            Log.Add(entry);
        }
    }
}
