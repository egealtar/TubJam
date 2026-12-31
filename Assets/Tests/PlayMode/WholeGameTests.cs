using System.Collections;
using Ducks.Core;
using Ducks.Rules;
using Ducks.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ducks.PlayTests
{
    public class WholeGameTests : GameTest
    {
        private const int Levels = 30;

        [UnityTest, Timeout(900000)]
        public IEnumerator EveryLevelLeadsToTheNext([Values(true, false)] bool patient)
        {
            yield return StartFresh();
            int objects = 0;
            for (int level = 0; level < Levels; level++)
            {
                yield return Until(() => State == GameState.Playing && !Ui.IsWiping, "level " + (level + 1));
                yield return Wait(0.1f);
                if (Ui.HasPopup) yield return Tap("Main");
                yield return PlayToTheEnd(patient);
                Assert.AreEqual(Result.Won, Round.Result);
                yield return Until(() => Open == Ui.Win, "the popup");
                Assert.AreEqual((level + 1, 130 + level * 30), (Save.Level, Save.Coins));
                if (level == 20) objects = CountObjects();
                yield return Tap("Main");
            }
            yield return Until(() => State == GameState.Home && !Ui.IsWiping, "home after the last level");
            Assert.LessOrEqual(CountObjects(), objects + 20, "objects that nobody takes back");

            yield return Tap("Play");
            yield return Until(() => CanPlay, "the last level again");
            Assert.AreEqual(Levels, Save.Level);
        }

        private static int CountObjects() => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
    }
}
