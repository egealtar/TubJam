using System.Collections;
using Ducks.Audio;
using Ducks.Data;
using Ducks.Gameplay;
using Ducks.Rules;
using Ducks.Save;
using Ducks.UI;
using UnityEngine;

namespace Ducks.Core
{
    /// <summary>Connects the systems of the game. They report back through events and do not know each other.</summary>
    public class GameController : MonoBehaviour
    {
        private const int FrameRate = 60;
        private const float WinPause = 1.1f;
        private const float LosePause = 1.2f;
        private const float BurstKick = 0.25f;

        [SerializeField] private GameConfig config;
        [SerializeField] private BoardController board;
        [SerializeField] private SlotController tray;
        [SerializeField] private VfxPool effects;
        [SerializeField] private InputRouter input;
        [SerializeField] private CameraFitter cameraFitter;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private UIManager ui;
        [SerializeField] private HelperController helpers;
        [SerializeField] private Guide guide;
        [SerializeField] private Feedback feedback;
        [Tooltip("Root of the 3D scene. Off while the home screen is open.")]
        [SerializeField] private GameObject world;

        private readonly GameStateMachine _state = new GameStateMachine();
        private SaveSystem _storage;
        private SaveData _save;
        private Round _round;
        private int _level;

        private int NextLevel => Mathf.Min(_save.Level, config.Levels.Length - 1);

        private void Start()
        {
            Application.targetFrameRate = FrameRate;
            _storage = new SaveSystem(Application.persistentDataPath);
            _save = _storage.Load(config);

            effects.Setup();
            board.Setup();
            ui.Setup();
            helpers.Setup(_state, _save);
            feedback.Setup();
            feedback.Apply(_save);
            Listen();

            // Made behind the closed curtain. 30 buttons at once would stutter when the popup opens.
            ui.Levels.Fill(config.Levels.Length, _save.Level);

            if (_save.RunningLevel != SaveData.NoLevel && !_save.AtHome) OpenLevel(_save.RunningLevel);
            else if (_save.Level == 0) OpenLevel(0);
            else OpenHome();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _save != null) Save();
        }

        private void OnApplicationQuit()
        {
            if (_save != null) Save();
        }

        private void Listen()
        {
            input.Pressed += OnPressed;
            tray.Burst += OnBurst;
            helpers.Used += OnMoved;
            helpers.Bought += Save;
            ui.BackPressed += OnBack;

            ui.Home.PlayPressed += () => GoToLevel(NextLevel);
            ui.Home.LevelsPressed += OpenLevels;
            ui.Home.SettingsPressed += OpenSettings;
            ui.Hud.SettingsPressed += OnBack;

            ui.Settings.Closed += ui.ClosePopup;
            ui.Settings.Changed += OnSettingsChanged;
            ui.Settings.HomePressed += GoHome;
            ui.Settings.RestartPressed += Restart;
            ui.Levels.Closed += ui.ClosePopup;
            ui.Levels.Picked += GoToLevel;
            ui.News.Accepted += ui.ClosePopup;
            ui.Win.Accepted += OnNext;
            ui.Win.Declined += GoHome;
            ui.Lose.Accepted += Rescue;
            ui.Lose.Declined += Restart;
        }

        private void GoHome()
        {
            if (_round.Result != Result.Playing) _save.RunningLevel = SaveData.NoLevel;
            Save();
            ui.Wipe(OpenHome);
        }

        private void GoToLevel(int index) => ui.Wipe(() => OpenLevel(index));

        private void Restart()
        {
            _save.RunningLevel = SaveData.NoLevel;
            GoToLevel(_level);
        }

        private void OnNext()
        {
            if (_level + 1 < config.Levels.Length) GoToLevel(_level + 1);
            else GoHome();
        }

        private void OpenHome()
        {
            StopAllCoroutines();
            _state.Current = GameState.Home;
            guide.Stop();
            helpers.Stop();
            board.Clear();
            world.SetActive(false);
            ui.ShowHome(true);
            ui.Home.Show(NextLevel + 1, _save.Coins);
        }

        private void OpenLevel(int index)
        {
            StopAllCoroutines();
            _level = index;
            _round = config.Levels[index].CreateRound(index);
            int ducks = _round.DucksToGo;
            if (_save.RunningLevel == index && !_round.Replay(_save.Moves)) _round = config.Levels[index].CreateRound(index);
            _save.RunningLevel = index;

            world.SetActive(true);
            board.Build(_round);
            board.Greet();
            ui.ShowHome(false);
            ui.Hud.ShowLevel(index + 1);
            ui.Hud.Progress.Begin(ducks, _round.DucksToGo);
            helpers.Begin(_round);
            cameraFitter.Fit();
            _state.Current = GameState.Playing;
            Teach(index == _save.Level ? config.LessonOf(index) : null);
            CheckResult();
        }

        private void Teach(Lesson lesson)
        {
            guide.Begin(_round, lesson);
            if (lesson != null && lesson.Picture != null && _save.LessonsSeen < lesson.Level) StartCoroutine(NewsRoutine(lesson));
        }

        private IEnumerator NewsRoutine(Lesson lesson)
        {
            while (ui.IsWiping) yield return null;
            _save.LessonsSeen = lesson.Level;
            ui.News.Fill(lesson.Title, lesson.Text);
            ui.News.SetPicture(lesson.Picture);
            ui.Open(ui.News);
        }

        private void OpenLevels()
        {
            ui.Levels.Fill(config.Levels.Length, _save.Level);
            ui.Open(ui.Levels);
        }

        private void OpenSettings()
        {
            ui.Settings.Fill(_save.Sound, _save.Music, _save.Vibration, _state.Current != GameState.Home);
            ui.Open(ui.Settings);
        }

        private void OnSettingsChanged()
        {
            _save.Sound = ui.Settings.Sound;
            _save.Music = ui.Settings.Music;
            _save.Vibration = ui.Settings.Vibration;
            feedback.Apply(_save);
            Save();
        }

        private void OnBack()
        {
            if (_state.Current == GameState.Home) Application.Quit();
            else if (_round.Result == Result.Playing) OpenSettings();
        }

        private void OnPressed(Vector2 position)
        {
            if (!_state.IsPlaying || ui.HasPopup || ui.IsWiping) return;
            Ray ray = gameCamera.ScreenPointToRay(position);
            int cell = board.CellAt(ray);
            if (cell < 0)
            {
                board.TouchWater(ray);
                return;
            }
            if (!_round.CanTap(cell))
            {
                board.Refuse(cell);
                return;
            }
            board.Play(_round.Tap(cell));
            OnMoved();
        }

        private void OnMoved()
        {
            guide.OnMove();
            CheckResult();
        }

        private void OnBurst(Vector3 place, DuckColor color)
        {
            cameraFitter.Kick(BurstKick);
            ui.Hud.Progress.Fly(ui.OnCanvas(place), MatchResolver.MatchSize);
        }

        private void CheckResult()
        {
            if (_round.Result == Result.Playing) return;
            bool won = _round.Result == Result.Won;
            _state.Current = won ? GameState.Won : GameState.Lost;
            StartCoroutine(won ? WinRoutine() : LoseRoutine());
        }

        private IEnumerator WinRoutine()
        {
            int before = _save.Coins;
            if (_level == _save.Level)
            {
                _save.Level++;
                _save.Coins += config.CoinsPerWin;
            }
            _save.RunningLevel = SaveData.NoLevel;
            Save();

            while (!board.IsCalm || !ui.Hud.Progress.IsCalm) yield return null;
            effects.Play(Effect.Win, board.Middle);
            yield return new WaitForSeconds(WinPause);
            bool last = _level == config.Levels.Length - 1;
            ui.Win.Fill(last ? "Every duck is clean!" : "Squeaky clean!", "Level " + (_level + 1));
            ui.Open(ui.Win);
            ui.Win.ShowCoins(before, _save.Coins);
        }

        private IEnumerator LoseRoutine()
        {
            while (!board.IsCalm) yield return null;
            board.ShowLoss();
            yield return new WaitForSeconds(LosePause);
            string title = _round.Result == Result.TrayFull ? "The tray is full" : "No duck can swim";
            ui.Lose.Fill(title, "Continue: three ducks go back to the tub and the rest are shuffled.");
            ui.Lose.SetMain(config.RescuePrice.ToString(), _save.Coins >= config.RescuePrice);
            ui.Open(ui.Lose);
            ui.Lose.ShowCoins(_save.Coins, _save.Coins);
        }

        private void Rescue()
        {
            _save.Coins -= config.RescuePrice;
            _round.Rescue();
            Save();
            ui.ClosePopup();
            helpers.ShowRestored();
            guide.OnMove();
            _state.Current = GameState.Playing;
        }

        private void Save()
        {
            _save.AtHome = _state.Current == GameState.Home;
            if (!_save.AtHome) _save.Moves = _round.Log.ToArray();
            _storage.Write(_save);
        }
    }
}
