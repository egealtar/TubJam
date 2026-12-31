using System.Collections;
using System.Linq;
using Ducks.Core;
using Ducks.Data;
using Ducks.Rules;
using Ducks.Save;
using Ducks.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ducks.PlayTests
{
    public class ScreenTests : GameTest
    {
        [UnityTest]
        public IEnumerator ANewPlayerStartsInTheFirstLevel()
        {
            yield return StartFresh();
            Assert.AreEqual(GameState.Playing, State);
            Assert.AreEqual(0, Round.Log.Count);
            Assert.IsFalse(Ui.HasPopup);
        }

        [UnityTest]
        public IEnumerator HomeButtons()
        {
            yield return StartWith(At(4));
            Assert.AreEqual(GameState.Home, State);

            yield return Tap("Settings");
            Assert.AreSame(Ui.Settings, Open);
            Assert.IsNull(Find("Restart"), "no level buttons at home");
            float small = WindowHeight;
            yield return Tap("Close");
            Assert.IsNull(Open);

            yield return Tap("Levels");
            Assert.AreSame(Ui.Levels, Open);
            yield return Tap("Close");
            Assert.IsNull(Open);

            yield return Tap("Play");
            yield return Until(() => CanPlay, "the level");
            Assert.AreEqual("Level 5", Label(Ui.Hud, "level"));

            yield return Tap("Settings");
            yield return Until(() => Find("Restart") != null, "the level buttons", 2f);
            Assert.Less(small, WindowHeight, "the window is as tall as its rows");
        }

        private float WindowHeight => ((RectTransform)Ui.Settings.transform.Find("Window")).rect.height;

        [UnityTest]
        public IEnumerator AnyReachedLevelCanBePickedAndNoOther()
        {
            yield return StartWith(At(4));
            yield return Tap("Levels");
            yield return Until(() => Find("Close") != null, "the popup");
            Button[] levels = Open.GetComponentsInChildren<Button>().Where(b => b.name != "Close").ToArray();
            Assert.AreEqual(30, levels.Length);
            Assert.AreEqual(5, levels.Count(b => b.IsInteractable()));
            LevelButton[] buttons = Open.GetComponentsInChildren<LevelButton>();
            Assert.AreEqual(4, buttons.Count(b => Read<GameObject>(b, "clearedSign").activeSelf), "a duck on every cleared level");
            Assert.AreEqual(1, buttons.Count(b => Read<GameObject>(b, "nextSign").activeSelf));
            Assert.AreEqual(25, buttons.Count(b => Read<GameObject>(b, "lockSign").activeSelf));

            Finger.Tap(levels[5]);
            yield return Wait(0.5f);
            Assert.AreSame(Ui.Levels, Open, "a locked level does nothing");

            Finger.Tap(levels[1]);
            yield return Until(() => CanPlay, "the level");
            Assert.AreEqual("Level 2", Label(Ui.Hud, "level"));

            yield return PlayToTheEnd(false);
            yield return Until(() => Open == Ui.Win, "the popup");
            Assert.AreEqual(4, Save.Level, "an old level changes nothing");
            Assert.AreEqual(100, Save.Coins);
        }

        [UnityTest]
        public IEnumerator SettingsLeadHomeAndBackToTheSameTub()
        {
            yield return StartWith(At(4));
            yield return Tap("Play");
            yield return Until(() => CanPlay, "the level");
            for (int i = 0; i < 4; i++) TapCell(GoodMove());
            yield return Until(() => IsCalm, "calm");
            int[] log = Round.Log.ToArray();

            yield return Tap("Settings");
            yield return Tap("Home");
            yield return Until(() => State == GameState.Home && !Ui.IsWiping, "home");
            yield return Tap("Play");
            yield return Until(() => CanPlay, "the level");
            Assert.AreEqual(log, Round.Log.ToArray());

            yield return Tap("Settings");
            yield return Tap("Restart");
            yield return Until(() => CanPlay, "the level");
            Assert.AreEqual(0, Round.Log.Count);
        }

        [UnityTest]
        public IEnumerator SwitchesAreKept()
        {
            yield return StartWith(At(4));
            yield return Tap("Settings");
            yield return Tap("Sound");
            yield return Tap("Music");
            yield return Tap("Vibration");
            yield return Tap("Vibration");

            yield return StartAgain();
            Assert.AreEqual((false, false, true), (Save.Sound, Save.Music, Save.Vibration));
            yield return Tap("Settings");
            Assert.AreEqual((false, false, true), (Ui.Settings.Sound, Ui.Settings.Music, Ui.Settings.Vibration));
        }

        [UnityTest]
        public IEnumerator HelpersAreBoughtWhenThereAreCoins()
        {
            yield return StartWith(new SaveData { Level = 12, Coins = 150, Helpers = new int[3], LessonsSeen = 99, RunningLevel = 12 });
            yield return Tap("Net");
            Assert.AreSame(Ui.Shop, Open);
            yield return Tap("Second");
            Assert.AreEqual((150, 0), (Save.Coins, Save.Helpers[2]));

            yield return Tap("Net");
            yield return Tap("Main");
            Assert.AreEqual((30, 3), (Save.Coins, Save.Helpers[2]));

            yield return Tap("Undo");
            yield return Until(() => Find("Second") != null, "the shop");
            Assert.IsNull(Find("Main"), "too few coins");
            Finger.Tap(Open.GetComponentsInChildren<Button>().First(b => b.name == "Main"));
            yield return Wait(0.3f);
            Assert.AreEqual((30, 0), (Save.Coins, Save.Helpers[0]));
            Assert.AreSame(Ui.Shop, Open);
        }

        [UnityTest]
        public IEnumerator ALostLevelGoesOnOrStartsAgain()
        {
            yield return StartWith(new SaveData { Level = 11, Coins = 120, Helpers = new int[3], LessonsSeen = 99, RunningLevel = 11 });
            yield return FillTheTray();
            Assert.AreEqual(GameState.Lost, State);
            yield return Until(() => Open == Ui.Lose, "the popup");
            yield return Tap("Main");
            Assert.AreEqual((20, GameState.Playing), (Save.Coins, State));
            yield return Until(() => CanPlay && IsCalm, "the rescue");

            yield return FillTheTray();
            yield return Until(() => Open == Ui.Lose && Find("Second") != null, "the popup");
            Assert.IsNull(Find("Main"), "too few coins");
            yield return Tap("Second");
            yield return Until(() => CanPlay, "the level");
            Assert.AreEqual(0, Round.Log.Count);
        }

        [UnityTest]
        public IEnumerator NewsAreShownOnce()
        {
            yield return StartWith(new SaveData { Level = 5, Coins = 100, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 3 });
            yield return Tap("Play");
            yield return Until(() => Open == Ui.News, "the news");
            yield return Tap("Main");
            yield return Tap("Settings");
            yield return Tap("Restart");
            yield return Until(() => CanPlay, "the level without news");
            Assert.AreEqual(6, Save.LessonsSeen);
        }

        [UnityTest]
        public IEnumerator LocksShowOnlyLevelsAhead()
        {
            GameConfig config = null;
            for (int reached = 0; reached < 30; reached++)
            {
                yield return StartWith(At(reached));
                config ??= Read<GameConfig>(Game, "config");
                yield return Tap(reached == 0 ? "Settings" : "Play");
                yield return Until(() => State == GameState.Playing && !Ui.IsWiping, "the level");
                CheckLocks(config, reached);
                if (reached == 0) continue;

                yield return StartWith(new SaveData { Level = reached, RunningLevel = 0, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99 });
                CheckLocks(config, reached);
            }
        }

        private void CheckLocks(GameConfig config, int reached)
        {
            if (reached < 2) return;
            foreach (Helper helper in new[] { Helper.Undo, Helper.Shuffle, Helper.Net })
            {
                int level = config.Helpers[(int)helper].Level;
                bool open = Read<Button>(Ui.Hud.Button(helper), "button").interactable;
                Assert.AreEqual(reached + 1 >= level, open, $"{helper} at level {reached + 1}");
                Assert.AreEqual(open ? helper.ToString() : "Level " + level, Label(Ui.Hud.Button(helper), "label"));
            }
        }

        [UnityTest]
        public IEnumerator TheTrayFitsEveryScreen([Values(1170, 960, 720)] int height)
        {
            UseScreen(540, height);
            for (int level = 0; level < 30; level++)
            {
                yield return StartWith(At(level));
                if (level > 0) yield return Tap("Play");
                yield return Until(() => State == GameState.Playing && !Ui.IsWiping, "the level");

                CameraFitter fitter = Object.FindFirstObjectByType<CameraFitter>();
                float top = HeightOf(Read<RectTransform>(fitter, "topBar"), 0);
                float bottom = HeightOf(Read<RectTransform>(fitter, "bottomBar"), 1);
                Bounds wood = Read<Transform>(Tray, "wood").GetComponentInChildren<Renderer>().bounds;
                foreach (Vector3 corner in new[] { wood.min, wood.max, new Vector3(wood.max.x, wood.min.y, wood.min.z), new Vector3(wood.min.x, wood.max.y, wood.max.z) })
                {
                    Vector3 seen = Camera.main.WorldToViewportPoint(corner);
                    Assert.That(seen.x, Is.InRange(0.005f, 0.995f), "from side to side in level " + (level + 1));
                    Assert.That(seen.y, Is.InRange(bottom, top), "between the bars in level " + (level + 1));
                }
            }
        }

        private float HeightOf(RectTransform bar, int corner)
        {
            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            return Camera.main.WorldToViewportPoint(corners[corner]).y;
        }

        [UnityTest]
        public IEnumerator TheBackButtonAlwaysHasAnAnswer([Values] bool held)
        {
            yield return StartWith(At(4));
            yield return PressBack(held);
            yield return Tap("Levels");
            yield return PressBack(held);
            yield return Until(() => Find("Close") != null, "open");
            yield return PressBack(held);
            Assert.IsNull(Open, "the back button closes the levels");

            yield return Tap("Play");
            yield return PressBack(held);
            yield return Until(() => CanPlay, "the back button does nothing behind the curtain");
            yield return PressBack(held);
            Assert.AreSame(Ui.Settings, Open);
            yield return PressBack(held);
            Assert.AreSame(Ui.Settings, Open, "a popup that still opens stays");
            yield return Wait(0.5f);
            yield return PressBack(held);
            Assert.IsNull(Open);

            yield return PlayToTheEnd(false);
            yield return PressBack(held);
            Assert.IsNull(Open, "no settings after the last duck");
            yield return Until(() => Open == Ui.Win && Find("Second") != null, "the popup");
            yield return PressBack(held);
            yield return Until(() => State == GameState.Home && !Ui.IsWiping, "home");
        }

        [UnityTest]
        public IEnumerator TwoFingersOnTwoButtonsGetOneAnswer()
        {
            yield return StartWith(At(4));
            yield return Both("Levels", "Play");
            yield return Wait(0.6f);
            Assert.IsTrue(Open == Ui.Levels ^ Ui.IsWiping, "levels or play");

            yield return StartWith(At(4));
            yield return Both("Play", "Levels");
            yield return Until(() => !Ui.IsWiping, "the level");
            Assert.IsNull(Open);

            yield return Both("Settings", "Undo");
            yield return Wait(1f);
            Assert.AreSame(Ui.Settings, Open);
            yield return Both("Restart", "Home");
            yield return Until(() => !Ui.IsWiping, "the level again");
            Assert.AreEqual(GameState.Playing, State);

            yield return PlayToTheEnd(false);
            yield return Until(() => Open == Ui.Win && Find("Main") != null, "the popup");
            yield return Both("Main", "Second");
            yield return Until(() => CanPlay || Ui.HasPopup, "the next level");
            Assert.AreEqual("Level 6", Label(Ui.Hud, "level"));
        }

        private IEnumerator Both(string first, string second)
        {
            var one = new Finger();
            var two = new Finger();
            yield return Until(() => Find(first) != null && Find(second) != null && Finger.Reaches(Find(first)), first + " and " + second);
            one.Press(Finger.MiddleOf(Find(first)));
            two.Press(Finger.MiddleOf(Find(second)));
            yield return Frame();
            one.Release();
            two.Release();
            yield return Frame();
        }

        private static string Label(object owner, string field) => Read<TMP_Text>(owner, field).text;

        private static SaveData At(int level) =>
            new SaveData { Level = level, Coins = 100, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99, AtHome = true };
    }
}
