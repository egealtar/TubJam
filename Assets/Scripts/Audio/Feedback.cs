using Ducks.Core;
using Ducks.Data;
using Ducks.Gameplay;
using Ducks.Save;
using Ducks.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ducks.Audio
{
    public class Feedback : MonoBehaviour
    {
        private const float ShakeGap = 0.06f;
        private const float ChainGap = 3f;

        // Pitch of the first, second and third duck of a color: C, E, G.
        private static readonly float[] Chord = { 1f, 1.26f, 1.5f };

        // Pitch of matches in quick succession, up to a fifth.
        private static readonly float[] Scale = { 1f, 1.122f, 1.26f, 1.335f, 1.5f };

        [SerializeField] private SoundPlayer sounds;
        [SerializeField] private BoardController board;
        [SerializeField] private SlotController tray;
        [SerializeField] private VfxPool effects;
        [SerializeField] private HelperController helpers;
        [SerializeField] private UIManager ui;

        private bool _shakes;
        private float _lastShake;
        private int _step;
        private float _lastBurst;

        public void Setup()
        {
            effects.Played += OnEffect;
            tray.Landed += sameColor => sounds.Play(Sound.Land, Chord[(sameColor - 1) % Chord.Length]);
            tray.Alarmed += () => Answer(Sound.Alarm, Shake.Medium);
            board.Refused += () => Answer(Sound.Refuse, Shake.Light);
            board.DuckWoke += () => sounds.Play(Sound.Wake, Random.Range(0.85f, 1.2f));
            board.DuckPoured += () => sounds.Play(Sound.Pour);
            board.Lost += () => Announce(Sound.Lose);
            helpers.Started += OnHelper;
            ui.Hud.Progress.BubbleArrived += () => sounds.Play(Sound.Collect, Scale[_step]);
            ui.Home.DuckTapped += () => Answer(Sound.Squeak, Shake.Light, Random.Range(0.85f, 1.2f));
            ui.PopupOpened += () => sounds.Play(Sound.Popup);
            ui.WipeStarted += () => sounds.Play(Sound.Curtain);
            ui.Win.Coins.Counted += () => sounds.Play(Sound.Coin);
            ui.Levels.Picked += _ => OnButton();
            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                button.onClick.AddListener(OnButton);
        }

        public void Apply(SaveData save)
        {
            sounds.SoundOn = save.Sound;
            sounds.SetMusic(save.Music);
            _shakes = save.Vibration;
        }

        private void OnButton() => Answer(Sound.Button, Shake.Light);

        private void OnEffect(Effect effect)
        {
            switch (effect)
            {
                case Effect.Splash: Answer(Sound.Splash, Shake.Light, Random.Range(0.9f, 1.1f)); break;
                case Effect.Match: Answer(Sound.Burst, Shake.Medium, NextStep()); break;
                case Effect.Foam: Answer(Sound.Foam, Shake.Light); break;
                case Effect.IceCrack: Answer(Sound.IceCrack, Shake.Light); break;
                case Effect.IceBreak: Answer(Sound.IceBreak, Shake.Medium); break;
                case Effect.Net: sounds.Play(Sound.Net); break;
                case Effect.Ripple: sounds.Play(Sound.Drip, Random.Range(0.85f, 1.2f)); break;
                case Effect.Win: Announce(Sound.Win); break;
            }
        }

        private float NextStep()
        {
            _step = Time.time < _lastBurst + ChainGap ? Mathf.Min(_step + 1, Scale.Length - 1) : 0;
            _lastBurst = Time.time;
            return Scale[_step];
        }

        private void OnHelper(Helper helper)
        {
            if (helper == Helper.Undo) sounds.Play(Sound.Undo);
            if (helper == Helper.Shuffle) sounds.Play(Sound.Shuffle);
        }

        private void Announce(Sound sound)
        {
            sounds.PlayJingle(sound);
            ShakePhone(Shake.Heavy);
        }

        private void Answer(Sound sound, Shake shake, float pitch = 1f)
        {
            sounds.Play(sound, pitch);
            ShakePhone(shake);
        }

        private void ShakePhone(Shake shake)
        {
            if (!_shakes || Time.time < _lastShake + ShakeGap) return;
            _lastShake = Time.time;
            Haptics.Play(shake);
        }
    }
}
