using System;
using UnityEngine;

namespace Ducks.Audio
{
    public enum Sound
    {
        Button = 0,
        Splash = 1,
        Land = 2,
        Burst = 3,
        Refuse = 4,
        Foam = 5,
        IceCrack = 6,
        IceBreak = 7,
        Pour = 8,
        Wake = 9,
        Collect = 10,
        Shuffle = 11,
        Net = 12,
        Undo = 13,
        Popup = 14,
        Curtain = 15,
        Coin = 16,
        Win = 17,
        Lose = 18,
        Squeak = 19,
        Alarm = 20,
        Drip = 21
    }

    public class SoundPlayer : MonoBehaviour
    {
        private const float MinGap = 0.04f;
        private const float QuietMusic = 0.3f;
        private const float FadeSpeed = 2.5f;

        [Serializable]
        private struct Entry
        {
            public AudioClip Clip;
            [Range(0f, 1f)] public float Volume;
        }

        [Tooltip("In the order of Sound.")]
        [SerializeField] private Entry[] sounds;
        [SerializeField] private AudioSource[] voices;
        [SerializeField] private AudioSource music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

        private readonly float[] _lastTimes = new float[Enum.GetValues(typeof(Sound)).Length];
        private int _nextVoice;
        private float _quietUntil;
        private bool _musicOn;

        public bool SoundOn { get; set; } = true;

        public void SetMusic(bool on)
        {
            _musicOn = on;
            if (!on) music.Pause();
            else if (!music.isPlaying) music.Play();
        }

        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += KeepMusic;

        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= KeepMusic;

        public void Play(Sound sound, float pitch = 1f)
        {
            int index = (int)sound;
            if (!SoundOn || Time.time < _lastTimes[index] + MinGap) return;
            _lastTimes[index] = Time.time;

            AudioSource voice = voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % voices.Length;
            voice.clip = sounds[index].Clip;
            voice.volume = sounds[index].Volume;
            voice.pitch = pitch;
            voice.Play();
        }

        public void PlayJingle(Sound sound)
        {
            Play(sound);
            if (SoundOn) _quietUntil = Time.time + sounds[(int)sound].Clip.length;
        }

        private void Update()
        {
            float goal = Time.time < _quietUntil ? musicVolume * QuietMusic : musicVolume;
            music.volume = Mathf.MoveTowards(music.volume, goal, FadeSpeed * Time.deltaTime);
        }

        // Plugging in headphones stops everything that plays.
        private void KeepMusic(bool deviceChanged) => SetMusic(_musicOn);
    }
}
