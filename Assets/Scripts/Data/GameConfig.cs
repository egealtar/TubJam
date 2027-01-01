using System;
using UnityEngine;

namespace Ducks.Data
{
    [Serializable]
    public class Lesson
    {
        [Tooltip("Number of the level, the first one is 1.")]
        public int Level;
        [Tooltip("Leave empty for a lesson without a popup.")]
        public Sprite Picture;
        public string Title;
        public string Text;
        public string[] Tips;
    }

    [Serializable]
    public class HelperInfo
    {
        [Tooltip("Number of the level that unlocks this helper.")]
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
        [Tooltip("Delay per cell when ducks with a free path wake up.")]
        public float WakeDelay = 0.05f;
        [Tooltip("Delay of the front row's bob after the curtain starts to open.")]
        public float GreetDelay = 0.30f;

        [Tooltip("Scale of a duck in the tray, 1 on the board.")]
        public float TrayDuckSize = 0.83f;

        [Header("Match")]
        public float CrouchDuration = 0.10f;
        public float GatherDuration = 0.20f;
        public float GatherHeight = 1.7f;
        [Tooltip("Flight time of the three ducks caught by the net.")]
        public float NetDuration = 0.42f;
        public float SqueezeDuration = 0.10f;
        [Tooltip("Pause before the remaining ducks close the gap.")]
        public float CloseDelay = 0.16f;
        [Tooltip("Stiffness and damping of the spring that holds the ducks in the tray.")]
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
        [Tooltip("Seconds without a tap before a hint is shown.")]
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
