using System;

namespace Ducks.Rules
{
    public static class Bot
    {
        // With a slip above 0 it sometimes overlooks the best move, like a casual player.
        public static int Pick(Round round, Random random = null, double slip = 0)
        {
            int best = -1;
            double bestScore = double.MinValue;
            for (int cell = 0; cell < round.Board.Cells.Length; cell++)
            {
                if (!round.Exits.IsFree(cell)) continue;
                double score = Score(round, cell);
                if (random != null) score += (random.NextDouble() - 0.5) * slip;
                if (score <= bestScore) continue;
                bestScore = score;
                best = cell;
            }
            return best;
        }

        public static double Score(Round round, int cell)
        {
            DuckColor color = round.Board.Cells[cell].Color;
            int inTray = MatchResolver.Count(round.Tray, color);
            int free = 0;
            for (int i = 0; i < round.Board.Cells.Length; i++)
                if (round.Board.Cells[i].Color == color && round.Exits.IsFree(i)) free++;

            int missing = MatchResolver.MatchSize - inTray;
            int room = Round.TraySize - round.Tray.Count;
            double score = Woken(round, cell) * 12;

            if (missing == 1) return score + 1000;
            if (free >= missing && room > missing) return score + 300 + inTray * 60;
            return score + inTray * 60 + free * 15 - (inTray == 0 ? round.Tray.Count * 12 : 0);
        }

        private static int Woken(Round round, int cell)
        {
            int count = 0;
            for (int side = 0; side < Board.Sides; side++)
            {
                int next = round.Board.Next(cell, side);
                if (next >= 0 && round.Board.Cells[next].Kind == CellKind.Duck && !round.Exits.IsFree(next)) count++;
            }
            return count;
        }
    }
}
