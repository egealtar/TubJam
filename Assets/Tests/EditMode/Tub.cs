using System;
using System.Collections.Generic;
using System.Linq;
using Ducks.Rules;

namespace Ducks.Tests
{
    /// <summary>Boards as text. Water ".", soap "#", duck "R", in foam "R~", frozen "R2", bucket "(RGB".</summary>
    public static class Tub
    {
        private const string Letters = "YRBGPOK";

        public static Round Of(params string[] rows)
        {
            string[][] words = rows.Select(row => row.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();
            return new Round(words[0].Length, words.Length, words.SelectMany(row => row).Select(Read).ToArray(), seed: 1);
        }

        public static string BoardOf(Round round) => string.Join(" ", round.Board.Cells.Select(Write));

        public static string TrayOf(Round round) => string.Concat(round.Tray.Select(duck => Letters[(int)duck.Color]));

        public static string StateOf(Round round) => BoardOf(round) + " | " + TrayOf(round) + " | " + round.Result;

        public static List<DuckColor> ColorsOf(Round round) =>
            round.Board.Cells.Where(cell => cell.Kind == CellKind.Duck).Select(cell => cell.Color).OrderBy(color => color).ToList();

        public static void Tap(this Round round, params int[] cells)
        {
            foreach (int cell in cells)
            {
                if (!round.CanTap(cell)) throw new InvalidOperationException($"cell {cell} is not free in {StateOf(round)}");
                round.Tap(cell);
            }
        }

        private static Cell Read(string word)
        {
            if (word == ".") return default;
            if (word == "#") return new Cell { Kind = CellKind.Soap };
            if (word[0] == '(') return new Cell { Kind = CellKind.Bucket, Queue = word.Substring(1).Select(ColorOf).ToArray() };
            return new Cell
            {
                Kind = CellKind.Duck,
                Color = ColorOf(word[0]),
                Foam = word.EndsWith("~"),
                Ice = char.IsDigit(word[word.Length - 1]) ? word[word.Length - 1] - '0' : 0
            };
        }

        private static string Write(Cell cell)
        {
            if (cell.Kind == CellKind.Water) return ".";
            if (cell.Kind == CellKind.Soap) return "#";
            if (cell.Kind == CellKind.Bucket) return "(" + string.Concat(cell.Queue.Skip(cell.Poured).Select(color => Letters[(int)color]));
            return Letters[(int)cell.Color] + (cell.Foam ? "~" : "") + (cell.Ice > 0 ? cell.Ice.ToString() : "");
        }

        private static DuckColor ColorOf(char letter) => (DuckColor)Letters.IndexOf(letter);
    }
}
