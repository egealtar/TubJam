using System;

namespace Ducks.Rules
{
    public enum CellKind
    {
        Water = 0,
        Duck = 1,
        Soap = 2,
        Bucket = 3
    }

    [Serializable]
    public struct Cell
    {
        public CellKind Kind;
        public DuckColor Color;

        // Foam is gone when a duck next to it leaves. Ice loses one layer with every match.
        public bool Foam;

        public int Ice;

        public DuckColor[] Queue;

        [NonSerialized] public int Id;
        [NonSerialized] public int Poured;

        public bool CanSwim => Kind == CellKind.Duck && !Foam && Ice == 0;
        public int Waiting => Kind == CellKind.Bucket && Queue != null ? Queue.Length - Poured : 0;
    }
}
