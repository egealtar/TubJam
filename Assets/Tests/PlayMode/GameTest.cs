using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Ducks.Core;
using Ducks.Gameplay;
using Ducks.Rules;
using Ducks.Save;
using Ducks.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ducks.PlayTests
{
    /// <summary>Plays the real scene. After every frame the log is empty and a calm screen matches the rules.</summary>
    public abstract class GameTest
    {
        private const float LongestWipe = 1.2f;
        private const float LongestEnd = 12f;
        // Messages of the editor that have nothing to do with the game.
        private static readonly string[] NotTheGame = { "Default audio device was changed", "Unable to list connected devices" };

        private static readonly string[] SaveFiles = { "save.json", "save.json.old", "save.json.new" };

        private readonly Dictionary<string, byte[]> _playersFiles = new Dictionary<string, byte[]>();
        private readonly List<string> _complaints = new List<string>();
        private RenderTexture _screen;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        private Popup[] _popups;
        private float _wipeTime;
        private float _endTime;

        protected GameController Game { get; private set; }
        protected BoardController Board { get; private set; }
        protected SlotController Tray { get; private set; }
        protected UIManager Ui { get; private set; }

        protected Round Round => Read<Round>(Game, "_round");
        protected SaveData Save => Read<SaveData>(Game, "_save");
        protected GameState State => Read<GameStateMachine>(Game, "_state").Current;
        protected Popup Open => Read<Popup>(Ui, "_open");
        protected bool IsCalm => Board.IsCalm && Ui.Hud.Progress.IsCalm;
        protected bool CanPlay => State == GameState.Playing && !Ui.HasPopup && !Ui.IsWiping;

        [SetUp]
        public void Prepare()
        {
            foreach (string file in SaveFiles)
                if (File.Exists(PathOf(file))) _playersFiles[file] = File.ReadAllBytes(PathOf(file));

            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(_keyboard);
            _screen = new RenderTexture(540, 1170, 24);
            Time.captureDeltaTime = 1f / 30f;
            Application.logMessageReceived += Listen;
        }

        [TearDown]
        public void PutBack()
        {
            Application.logMessageReceived -= Listen;
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            WriteSave(null);
            foreach (KeyValuePair<string, byte[]> file in _playersFiles) File.WriteAllBytes(PathOf(file.Key), file.Value);
            _playersFiles.Clear();
        }

        protected void UseScreen(int width, int height) => _screen = new RenderTexture(width, height, 24);

        protected IEnumerator StartFresh() => StartWith((string)null);

        protected IEnumerator StartWith(SaveData save) => StartWith(JsonUtility.ToJson(save));

        protected IEnumerator StartWith(string save)
        {
            WriteSave(save);
            yield return StartAgain();
        }

        protected IEnumerator StartAgain()
        {
            _complaints.Clear();
            yield return SceneManager.LoadSceneAsync("Game");
            Camera.main.targetTexture = _screen;
            Game = Object.FindFirstObjectByType<GameController>();
            Board = Object.FindFirstObjectByType<BoardController>();
            Tray = Object.FindFirstObjectByType<SlotController>();
            Ui = Object.FindFirstObjectByType<UIManager>();
            _popups = Object.FindObjectsByType<Popup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            // The browser stays closed during the tests.
            foreach (WebLink link in Object.FindObjectsByType<WebLink>(FindObjectsInactive.Include, FindObjectsSortMode.None)) link.GetComponent<Button>().interactable = false;
            _wipeTime = 0f;
            _endTime = 0f;
            yield return null;
            yield return Until(() => !Ui.IsWiping, "the curtain at the start", LongestWipe);
        }

        protected IEnumerator Frame()
        {
            yield return null;
            Check();
        }

        protected IEnumerator Wait(float seconds)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime) yield return Frame();
        }

        protected IEnumerator Until(Func<bool> condition, string what, float limit = 20f)
        {
            for (float time = 0f; !condition(); time += Time.deltaTime)
            {
                Assert.Less(time, limit, "waited too long: " + what);
                yield return Frame();
            }
        }

        protected IEnumerator Tap(string button)
        {
            yield return Until(() => Find(button) != null && Finger.Reaches(Find(button)), "the button " + button, 2f);
            Finger.Tap(Find(button));
            yield return Frame();
        }

        protected static Button Find(string button) => Buttons().FirstOrDefault(b => b.name == button);

        protected static IEnumerable<Button> Buttons() =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(button => button.IsInteractable());

        protected void TapCell(int cell, Vector2 beside = default)
        {
            var finger = new Finger();
            finger.Press(PlaceOf(cell, beside));
            finger.Release();
        }

        protected Vector2 PlaceOf(int cell, Vector2 beside = default) =>
            Camera.main.WorldToScreenPoint(Board.PlaceOf(cell) + new Vector3(beside.x, 0.45f, beside.y));

        // Android 13 and newer send down and up in the same frame, older versions hold the key.
        protected IEnumerator PressBack(bool held)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            if (held) yield return Frame();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return Frame();
        }

        protected IEnumerator PlayToTheEnd(bool waitForCalm)
        {
            while (Round.Result == Result.Playing)
            {
                yield return Until(() => CanPlay && (!waitForCalm || IsCalm), "the next tap");
                TapCell(GoodMove());
                yield return Frame();
            }
        }

        protected IEnumerator FillTheTray()
        {
            while (Round.Result == Result.Playing)
            {
                yield return Until(() => CanPlay, "the next tap");
                TapCell(BadMove());
                yield return Frame();
            }
        }

        protected int GoodMove()
        {
            List<int> way = Solver.Solve(Round, 5000);
            return way != null ? way[0] : Bot.Pick(Round);
        }

        protected int BadMove() => Enumerable.Range(0, Round.Board.Cells.Length)
            .Where(Round.CanTap)
            .OrderBy(cell => MatchResolver.Count(Round.Tray, Round.Board.Cells[cell].Color))
            .First();

        protected static T Read<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);

        private static string PathOf(string file) => Path.Combine(Application.persistentDataPath, file);

        private static void WriteSave(string text)
        {
            foreach (string file in SaveFiles) File.Delete(PathOf(file));
            if (text != null) File.WriteAllText(PathOf(SaveFiles[0]), text);
        }

        private void Listen(string message, string trace, LogType type)
        {
            if (type == LogType.Log || NotTheGame.Any(message.StartsWith)) return;
            _complaints.Add(type + ": " + message + "\n" + trace);
        }

        private void Check()
        {
            Assert.IsEmpty(_complaints);
            Assert.LessOrEqual(_popups.Count(popup => popup.gameObject.activeSelf && popup.GetComponent<CanvasGroup>().interactable), 1, "open popups");
            Assert.GreaterOrEqual(Save.Coins, 0);
            Assert.GreaterOrEqual(Save.Helpers.Min(), 0);

            _wipeTime = Ui.IsWiping ? _wipeTime + Time.deltaTime : 0f;
            Assert.Less(_wipeTime, LongestWipe, "the curtain stays");
            bool waitsForTheEnd = State != GameState.Home && Round.Result != Result.Playing && !Ui.HasPopup && !Ui.IsWiping;
            _endTime = waitsForTheEnd ? _endTime + Time.deltaTime : 0f;
            Assert.Less(_endTime, LongestEnd, "no popup after the end");

            if (State != GameState.Home && State != GameState.Helping && IsCalm) CheckTub();
        }

        private void CheckTub()
        {
            Dictionary<int, DuckView> views = Board.GetComponentsInChildren<DuckView>().ToDictionary(view => view.Id);
            for (int i = 0; i < Round.Board.Cells.Length; i++)
            {
                Cell cell = Round.Board.Cells[i];
                if (cell.Kind != CellKind.Duck) continue;
                Assert.IsTrue(views.Remove(cell.Id, out DuckView view), "no duck on the screen for cell " + i);
                Assert.Less(Vector3.Distance(view.transform.position, Board.PlaceOf(i)), 0.01f, "a duck beside its cell");
                Assert.IsFalse(view.InTray);
                Assert.AreEqual((cell.Color, cell.Foam, cell.Ice), (view.Color, view.HasFoam, view.Ice));
                Assert.AreEqual(Round.Exits.IsFree(i), view.Awake, "awake");
            }
            for (int i = 0; i < Round.Tray.Count; i++)
            {
                Assert.IsTrue(views.Remove(Round.Tray[i].Id, out DuckView view), "no duck on the screen for place " + i);
                Assert.IsTrue(view.InTray);
                Assert.AreEqual(Round.Tray[i].Color, view.Color);
                Assert.AreEqual(Tray.PlaceAt(i), Tray.PlaceOf(view), "order in the tray");
            }
            Assert.IsEmpty(views, "ducks on the screen that are gone in the round");

            int[] waiting = Round.Board.Cells.Where(cell => cell.Waiting > 0).Select(cell => cell.Waiting).OrderBy(n => n).ToArray();
            int[] shown = Board.GetComponentsInChildren<BucketView>()
                .Select(bucket => bucket.GetComponentInChildren<TMP_Text>()).Where(text => text != null)
                .Select(text => int.Parse(text.text)).OrderBy(n => n).ToArray();
            Assert.AreEqual(waiting, shown, "numbers on the buckets");
            Assert.AreEqual(Round.DucksToGo.ToString(), Read<TMP_Text>(Ui.Hud.Progress, "count").text, "number in the bar");
        }
    }
}
