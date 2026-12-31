using System;

namespace Ducks.Rules
{
    /// <summary>Index = y * Width + x. Row 0 is the back, the ducks leave over the last row.</summary>
    public class Board
    {
        public const int Sides = 4;

        private static readonly int[] StepX = { 0, 1, -1, 0 };
        private static readonly int[] StepY = { 1, 0, 0, -1 };

        public readonly int Width;
        public readonly int Height;
        public readonly Cell[] Cells;

        public Board(int width, int height, Cell[] cells)
        {
            Width = width;
            Height = height;
            Cells = (Cell[])cells.Clone();
        }

        public int InFrontOf(int cell) => Next(cell, 0);

        public bool IsFrontRow(int cell) => cell / Width == Height - 1;

        public int Next(int cell, int side)
        {
            int x = cell % Width + StepX[side];
            int y = cell / Width + StepY[side];
            return x < 0 || x >= Width || y < 0 || y >= Height ? -1 : y * Width + x;
        }

        public void CopyFrom(Cell[] cells) => Array.Copy(cells, Cells, Cells.Length);
    }
}
