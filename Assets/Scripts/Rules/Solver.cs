using System.Collections.Generic;

namespace Ducks.Rules
{
    /// <summary>Depth first search, best move first. The ducks that are gone decide everything else, so each set is tried once.</summary>
    public class Solver
    {
        private readonly HashSet<ulong> _seen = new HashSet<ulong>();
        private readonly List<Round> _rounds = new List<Round>();
        private readonly List<int> _moves = new List<int>();
        private int _left;

        public static List<int> Solve(Round round, int tries)
        {
            var solver = new Solver { _left = tries };
            solver._rounds.Add(new Round(round));
            return solver.Search(0, 0) ? solver._moves : null;
        }

        private bool Search(int depth, ulong gone)
        {
            Round round = _rounds[depth];
            if (round.Result == Result.Won) return true;
            if (round.Result != Result.Playing || _left-- <= 0 || !_seen.Add(gone)) return false;

            if (_rounds.Count == depth + 1) _rounds.Add(new Round(round));
            foreach (int cell in Order(round))
            {
                Round next = _rounds[depth + 1];
                next.CopyFrom(round);
                Duck duck = next.Take(cell);
                _moves.Add(cell);
                if (Search(depth + 1, gone ^ Mark(duck.Id))) return true;
                _moves.RemoveAt(_moves.Count - 1);
            }
            return false;
        }

        private static List<int> Order(Round round)
        {
            var cells = new List<int>();
            var scores = new Dictionary<int, double>();
            for (int cell = 0; cell < round.Board.Cells.Length; cell++)
            {
                if (!round.Exits.IsFree(cell)) continue;
                cells.Add(cell);
                scores[cell] = Bot.Score(round, cell);
            }
            cells.Sort((a, b) => scores[b].CompareTo(scores[a]));
            return cells;
        }

        // A random looking number per duck. Combined with XOR, a set of ducks is one number.
        private static ulong Mark(int id)
        {
            ulong x = (ulong)(id + 1) * 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }
}
