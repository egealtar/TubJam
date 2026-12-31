namespace Ducks.Rules
{
    public enum DuckColor
    {
        Yellow = 0,
        Red = 1,
        Blue = 2,
        Green = 3,
        Purple = 4,
        Orange = 5,
        Pink = 6
    }

    public static class DuckColors
    {
        public const int Count = 7;
    }

    public readonly struct Duck
    {
        public readonly int Id;
        public readonly DuckColor Color;

        public Duck(int id, DuckColor color)
        {
            Id = id;
            Color = color;
        }
    }
}
