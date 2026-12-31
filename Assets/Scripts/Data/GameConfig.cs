using System;
using UnityEngine;

namespace Ducks.Data
{
    [Serializable]
    public class Lesson
    {
        [Tooltip("Number of the level, the first one is 1.")]
        public int Level;
        [Tooltip("No picture: no popup.")]
        public Sprite Picture;
        public string Title;
        public string Text;
        public string[] Tips;
    }

    [Serializable]
    public class HelperInfo
    {
        [Tooltip("Number of the level that brings this helper.")]
        public int Level;
        public Sprite Picture;
        public string Text;
    }

    [CreateAssetMenu(fileName = "GameConfig", menuName = "Ducks/Game Config", order = 1)]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Played in this order.")]
        public LevelData[] Levels;
        public Lesson[] Lessons;

        [Header("Moving, in cells and seconds")]
        public float SwimSpeed = 15f;
        public float LeapDuration = 0.30f;
        public float LeapHeight = 1.1f;
        [Tooltip("How long the wave of waking ducks needs for one cell.")]
        public float WakeDelay = 0.05f;
        [Tooltip("When the front row bobs after the foam begins to leave.")]
        public float GreetDelay = 0.30f;

        [Header("Match")]
        public float CrouchDuration = 0.10f;
        public float GatherDuration = 0.20f;
        public float GatherHeight = 1.7f;
        [Tooltip("How long a trio in the net flies.")]
        public float NetDuration = 0.42f;
        public float SqueezeDuration = 0.10f;
        [Tooltip("How long the empty places can be seen before the others move up.")]
        public float CloseDelay = 0.16f;
        [Tooltip("How hard the ducks in the tray are pulled to their place, and how fast they calm down.")]
        public float TraySpring = 260f;
        public float TrayDamping = 17f;

        [Header("Helpers and coins")]
        [Tooltip("In the order of Helper.")]
        public HelperInfo[] Helpers;
        public int HelpersAtStart = 3;
        public int HelpersPerPack = 3;
        public int PackPrice = 120;
        public int RescuePrice = 100;
        public int CoinsAtStart = 100;
        public int CoinsPerWin = 30;

        [Header("Hint")]
        [Tooltip("Seconds without a tap until a good duck shows itself.")]
        public float HintDelay = 7f;

        public Lesson LessonOf(int level)
        {
            foreach (Lesson lesson in Lessons)
                if (lesson.Level == level + 1) return lesson;
            return null;
        }

        public bool HasHelper(Helper helper, int level) => level + 1 >= Helpers[(int)helper].Level;
    }
}
