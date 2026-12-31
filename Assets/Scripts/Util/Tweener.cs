using System;
using System.Collections;
using UnityEngine;

namespace Ducks.Util
{
    public static class Tweener
    {
        public static IEnumerator Run(float duration, EaseFunc ease, Action<float> step)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                step(ease(time / duration));
                yield return null;
            }
            step(1f);
        }
    }
}
