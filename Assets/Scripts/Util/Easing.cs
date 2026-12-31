using UnityEngine;

namespace Ducks.Util
{
    public delegate float EaseFunc(float t);

    public static class Easing
    {
        public static float Linear(float t) => t;

        public static float InQuad(float t) => t * t;

        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);

        public static float InOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);

        public static float OutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        public static float OutBack(float t)
        {
            const float over = 1.70158f;
            float p = t - 1f;
            return 1f + (over + 1f) * p * p * p + over * p * p;
        }
    }
}
