using Ducks.Rules;
using UnityEngine;

namespace Ducks.Data
{
    /// <summary>Unity does not serialize 2D arrays, so the grid is flat: index = y * Width + x.</summary>
    [CreateAssetMenu(fileName = "Level_", menuName = "Ducks/Level", order = 0)]
    public class LevelData : ScriptableObject
    {
        public const int MaxWidth = 7;
        public const int MaxHeight = 9;

        [SerializeField, HideInInspector] private int width = 5;
        [SerializeField, HideInInspector] private int height = 5;
        [SerializeField, HideInInspector] private Cell[] cells = new Cell[25];

        public int Width => width;
        public int Height => height;

        public Cell this[int x, int y]
        {
            get => cells[y * width + x];
            set => cells[y * width + x] = value;
        }

        public Round CreateRound(int seed) => new Round(width, height, cells, seed);

        public void Resize(int newWidth, int newHeight)
        {
            newWidth = Mathf.Clamp(newWidth, 1, MaxWidth);
            newHeight = Mathf.Clamp(newHeight, 1, MaxHeight);
            var resized = new Cell[newWidth * newHeight];
            for (int y = 0; y < Mathf.Min(height, newHeight); y++)
                for (int x = 0; x < Mathf.Min(width, newWidth); x++)
                    resized[y * newWidth + x] = cells[y * width + x];
            width = newWidth;
            height = newHeight;
            cells = resized;
        }

        public DuckColor? OddColor()
        {
            var counts = new int[DuckColors.Count];
            foreach (Cell cell in cells)
            {
                if (cell.Kind == CellKind.Duck) counts[(int)cell.Color]++;
                if (cell.Kind != CellKind.Bucket || cell.Queue == null) continue;
                foreach (DuckColor color in cell.Queue) counts[(int)color]++;
            }
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] % MatchResolver.MatchSize != 0) return (DuckColor)i;
            return null;
        }
    }
}
