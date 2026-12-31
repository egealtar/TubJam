using System;
using UnityEngine;

namespace Ducks.Data
{
    [Serializable]
    public class DuckMotion
    {
        [Min(0.01f)] public float Duration = 0.3f;
        [Tooltip("Height above its place, in cells.")]
        public AnimationCurve Height = AnimationCurve.Constant(0, 1, 0);
        [Tooltip("Above 0 tall and thin, below 0 flat and wide.")]
        public AnimationCurve Stretch = AnimationCurve.Constant(0, 1, 0);
        [Tooltip("Turn to the side in degrees.")]
        public AnimationCurve Turn = AnimationCurve.Constant(0, 1, 0);
        [Tooltip("Lean to the side in degrees.")]
        public AnimationCurve Lean = AnimationCurve.Constant(0, 1, 0);
    }

    [CreateAssetMenu(fileName = "DuckMotions", menuName = "Ducks/Duck Motions", order = 3)]
    public class DuckMotions : ScriptableObject
    {
        public DuckMotion Wake;
        public DuckMotion Refuse;
        public DuckMotion Leap;
        public DuckMotion Land;
        public DuckMotion Crouch;
        public DuckMotion Squeeze;
        public DuckMotion Hint;
        public DuckMotion Sob;
        public DuckMotion Bob;
    }
}
