using System;
using Ducks.Data;

namespace Ducks.Save
{
    [Serializable]
    public class SaveData
    {
        public const int NoLevel = -1;

        public int Level;
        public int LessonsSeen;
        public int Coins;
        public int[] Helpers;
        public bool Sound = true;
        public bool Music = true;
        public bool Vibration = true;

        public int RunningLevel = NoLevel;
        public int[] Moves = Array.Empty<int>();
        public bool AtHome;

        public static SaveData Fresh(GameConfig config)
        {
            int start = config.HelpersAtStart;
            return new SaveData { Coins = config.CoinsAtStart, Helpers = new[] { start, start, start } };
        }

        // A file from another version or with invalid values must not break the game.
        public void Repair(GameConfig config)
        {
            SaveData fresh = Fresh(config);
            Level = Math.Clamp(Level, 0, config.Levels.Length);
            LessonsSeen = Math.Max(0, LessonsSeen);
            Coins = Math.Max(0, Coins);
            if (Helpers == null || Helpers.Length != fresh.Helpers.Length) Helpers = fresh.Helpers;
            for (int i = 0; i < Helpers.Length; i++) Helpers[i] = Math.Max(0, Helpers[i]);
            Moves ??= Array.Empty<int>();
            if (RunningLevel < 0 || RunningLevel >= config.Levels.Length || RunningLevel > Level) RunningLevel = NoLevel;
        }
    }
}
