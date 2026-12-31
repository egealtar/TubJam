using System.Collections;
using System.IO;
using Ducks.Core;
using Ducks.Rules;
using Ducks.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ducks.PlayTests
{
    public class SaveTests : GameTest
    {
        [UnityTest]
        public IEnumerator AnAppThatIsPutAwayComesBackToTheSameTub([Values(0, 2, 6, 12, 20)] int framesAfterTheTap)
        {
            yield return StartWith(new SaveData { Level = 11, RunningLevel = 11, Coins = 100, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99 });
            while (Round.DucksToGo > Round.DucksLeft || Round.Log.Count == 0)
            {
                TapCell(GoodMove());
                yield return Frame();
            }
            for (int i = 0; i < framesAfterTheTap; i++) yield return Frame();

            int[] log = Round.Log.ToArray();
            int ducks = Round.DucksToGo;
            Game.SendMessage("OnApplicationPause", true);
            yield return StartAgain();

            Assert.AreEqual(GameState.Playing, State);
            Assert.AreEqual(log, Round.Log.ToArray());
            Assert.AreEqual(ducks, Round.DucksToGo);
            yield return PlayToTheEnd(false);
        }

        [UnityTest]
        public IEnumerator ALostLevelIsStillLostAfterTheStart()
        {
            yield return StartWith(new SaveData { Level = 11, RunningLevel = 11, Coins = 100, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99 });
            yield return FillTheTray();
            Game.SendMessage("OnApplicationPause", true);
            yield return StartAgain();
            yield return Until(() => Open == Ui.Lose, "the popup");
            yield return Tap("Main");
            yield return Until(() => CanPlay && IsCalm, "the rescue");
        }

        [UnityTest]
        public IEnumerator AWonLevelIsKeptEvenWithoutTheButton()
        {
            yield return StartFresh();
            yield return PlayToTheEnd(false);
            yield return StartAgain();
            Assert.AreEqual((1, 130), (Save.Level, Save.Coins));
        }

        [UnityTest]
        public IEnumerator BrokenFilesStartANewGame([Values("", "not json", "null", "[]", "{", "{\"Level\":", "\0\0\0")] string text)
        {
            yield return StartWith(text);
            Assert.AreEqual((0, 100), (Save.Level, Save.Coins));
            yield return PlayToTheEnd(false);
        }

        [UnityTest]
        public IEnumerator OddNumbersStillGiveAPlayableGame([Values(
            "{}",
            "{\"Level\":-5,\"Coins\":-100,\"Helpers\":[-1,-1,-1],\"RunningLevel\":-7}",
            "{\"Level\":999,\"Coins\":2147483647,\"Helpers\":[1],\"RunningLevel\":999}",
            "{\"Level\":3,\"RunningLevel\":20,\"Moves\":[1,2,3]}",
            "{\"Level\":3,\"RunningLevel\":3,\"Moves\":[-99,500,2147483647]}",
            "{\"Level\":30,\"Coins\":5,\"Helpers\":[9999999,0,0],\"AtHome\":true}")] string text)
        {
            yield return StartWith(text);
            if (State == GameState.Home) yield return Tap("Play");
            yield return Until(() => CanPlay || Ui.HasPopup, "the level");
            if (Ui.HasPopup) yield return Tap("Main");
            yield return PlayToTheEnd(false);
            yield return Until(() => Ui.HasPopup, "the popup");
        }

        [UnityTest]
        public IEnumerator ABrokenFileFallsBackToTheOneBefore()
        {
            yield return StartWith(new SaveData { Level = 7, Coins = 210, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99, AtHome = true });
            Game.SendMessage("OnApplicationPause", true);
            Game.SendMessage("OnApplicationPause", true);
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "save.json"), "{\"Level\":7,\"Co");
            yield return StartAgain();
            Assert.AreEqual((7, 210), (Save.Level, Save.Coins));
        }
    }
}
