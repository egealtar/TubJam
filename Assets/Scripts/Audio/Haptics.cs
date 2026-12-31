#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#elif UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace Ducks.Audio
{
    public enum Shake
    {
        Light = 0,
        Medium = 1,
        Heavy = 2
    }

    public static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ShakePhone(int strength);

        public static void Play(Shake shake) => ShakePhone((int)shake);
#elif UNITY_ANDROID && !UNITY_EDITOR
        private const int FirstVersionWithEffects = 29;

        // EFFECT_TICK, EFFECT_CLICK and EFFECT_HEAVY_CLICK of android.os.VibrationEffect
        private static readonly int[] Effects = { 2, 0, 5 };

        private static AndroidJavaObject[] _ready;
        private static AndroidJavaObject _vibrator;

        public static void Play(Shake shake)
        {
            try
            {
                if (_ready == null) Prepare();
                _vibrator?.Call("vibrate", _ready[(int)shake]);
            }
            catch (AndroidJavaException)
            {
                _vibrator = null;
            }
        }

        private static void Prepare()
        {
            _ready = new AndroidJavaObject[Effects.Length];
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") < FirstVersionWithEffects) return;

            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var effect = new AndroidJavaClass("android.os.VibrationEffect");
            for (int i = 0; i < Effects.Length; i++)
                _ready[i] = effect.CallStatic<AndroidJavaObject>("createPredefined", Effects[i]);
            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
        }
#else
        public static void Play(Shake shake)
        {
        }
#endif
    }
}
