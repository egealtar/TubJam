using System.Collections.Generic;

namespace Ducks.Rules
{
    /// <summary>Ducks of one color sit side by side in the tray, so a match is a run of three.</summary>
    public static class MatchResolver
    {
        public const int MatchSize = 3;

        public static int PlaceFor(List<Duck> tray, DuckColor color)
        {
            for (int i = tray.Count - 1; i >= 0; i--)
                if (tray[i].Color == color) return i + 1;
            return tray.Count;
        }

        public static int Count(List<Duck> tray, DuckColor color)
        {
            int count = 0;
            for (int i = 0; i < tray.Count; i++)
                if (tray[i].Color == color) count++;
            return count;
        }

        public static bool TakeMatch(List<Duck> tray, DuckColor color, List<Duck> match)
        {
            if (Count(tray, color) < MatchSize) return false;
            int first = PlaceFor(tray, color) - MatchSize;
            match?.AddRange(tray.GetRange(first, MatchSize));
            tray.RemoveRange(first, MatchSize);
            return true;
        }
    }
}
