using System.Collections;
using System.Linq;
using Ducks.Core;
using Ducks.Data;
using Ducks.Gameplay;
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
            Assert.IsNotNull(Ui.Settings.GetComponentInChildren<WebLink>(), "the privacy policy at home");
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
            Assert.IsNull(Find("Close"), "a level is left or resumed");
            Assert.IsNull(Ui.Settings.GetComponentInChildren<WebLink>(), "no privacy policy in a level");
            yield return Tap("Resume");
            Assert.IsNull(Open);
            Assert.IsTrue(CanPlay);
        }

        [UnityTest]
        public IEnumerator ASlowPressOnTheEdgeCounts()
        {
            yield return StartWith(At(4));
            foreach (string name in new[] { "Levels", "Close", "Settings", "Close" })
            {
                yield return Until(() => Find(name) != null && Finger.Reaches(Find(name)), "the button " + name, 2f);
                yield return Wait(0.5f);
                Button button = Find(name);
                Popup before = Open;
                var finger = new Finger();
                finger.Press(EdgeOf(button));
                yield return Until(() => button.transform.localScale.x < 0.925f, "the small button", 2f);
                finger.Release();
                Assert.AreNotSame(before, Open, "a slow press on the edge of " + name);
            }
        }

        private static Vector2 EdgeOf(Button button)
        {
            Rect rect = button.targetGraphic.rectTransform.rect;
            var edge = new Vector2(rect.xMax - button.targetGraphic.raycastPadding.z - 2f, rect.center.y);
            return Camera.main.WorldToScreenPoint(button.transform.TransformPoint(edge));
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

        [UnityTest, Timeout(600000)]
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

        [UnityTest, Timeout(600000)]
        public IEnumerator TheTrayFitsEveryScreen([Values(1170, 960, 720)] int height)
        {
            UseScreen(540, height);
            float lowerEdge = 0f;
            for (int level = 0; level < 30; level++)
            {
                yield return StartWith(At(level));
                if (level > 0) yield return Tap("Play");
                yield return Until(() => State == GameState.Playing && !Ui.IsWiping, "the level");

                CameraFitter fitter = Object.FindFirstObjectByType<CameraFitter>();
                float top = HeightOf(Read<RectTransform>(fitter, "topBar"), 0);
                float bottom = HeightOf(Read<RectTransform>(fitter, "bottomBar"), 1);
                Bounds wood = Read<Transform>(Tray, "wood").GetComponentInChildren<Renderer>().bounds;
                foreach (Vector3 edge in new[] { wood.min, wood.max })
                    Assert.That(SeenAt(edge), Is.InRange(bottom, top), "between the bars in level " + (level + 1));

                float front = SeenAt(wood.min);
                if (level == 0) lowerEdge = front;
                Assert.That(front, Is.EqualTo(lowerEdge).Within(0.005f), "the same place in every level");
                Bounds tub = Read<MeshFilter[]>(Read<TubView>(fitter, "tub"), "parts")[0].GetComponent<Renderer>().bounds;
                Assert.That(SeenAt(tub.min), Is.GreaterThan(SeenAt(wood.max)), "no contact with the tub in level " + (level + 1));

                Vector3 radius = (Tray.PlaceAt(1) - Tray.PlaceAt(0)) * 0.45f;
                Assert.That(Camera.main.WorldToViewportPoint(Tray.PlaceAt(0) - radius).x, Is.GreaterThan(0f), "first slot in level " + (level + 1));
                Assert.That(Camera.main.WorldToViewportPoint(Tray.PlaceAt(Round.TraySize - 1) + radius).x, Is.LessThan(1f), "last slot in level " + (level + 1));
            }
        }

        [UnityTest]
        public IEnumerator TheViewFollowsTheBars()
        {
            UseScreen(540, 1170);
            yield return StartWith(At(0));
            yield return Until(() => State == GameState.Playing && !Ui.IsWiping, "the level");

            CameraFitter fitter = Object.FindFirstObjectByType<CameraFitter>();
            Vector3 place = fitter.transform.position;
            fitter.Fit();
            fitter.Fit();
            Assert.That(Vector3.Distance(place, fitter.transform.position), Is.LessThan(0.01f), "the same view after every call");

            var bar = Read<RectTransform>(fitter, "bottomBar");
            bar.anchoredPosition += Vector2.up * 120f;
            yield return null;
            yield return null;
            Bounds wood = Read<Transform>(Tray, "wood").GetComponentInChildren<Renderer>().bounds;
            Assert.That(SeenAt(wood.min), Is.GreaterThan(HeightOf(bar, 1)), "above the bar at its new place");
        }

        private float SeenAt(Vector3 place) => Camera.main.WorldToViewportPoint(new Vector3(0f, place.y, place.z)).y;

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
