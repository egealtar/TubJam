using System;
using System.Collections;
using System.Linq;
using Ducks.Core;
using Ducks.Data;
using Ducks.Gameplay;
using Ducks.Rules;
using Ducks.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ducks.PlayTests
{
    public class TapTests : GameTest
    {
        [UnityTest]
        public IEnumerator FastTapsOverARunningMatch([Values(3, 11, 17, 27)] int level)
        {
            yield return StartIn(level);
            yield return PlayToTheEnd(false);
            yield return Until(() => Ui.HasPopup, "the end");
        }

        [UnityTest]
        public IEnumerator TwoFingersTapTwoDucksInOneFrame()
        {
            yield return StartIn(11);
            for (int pairs = 0; pairs < 3; pairs++)
            {
                int[] free = Enumerable.Range(0, Round.Board.Cells.Length).Where(Round.CanTap).Take(2).ToArray();
                int before = Round.Log.Count;
                foreach (int cell in free) TapCell(cell);
                Assert.AreEqual(before + free.Length, Round.Log.Count);
                yield return Frame();
            }
            yield return Until(() => IsCalm, "calm");
        }

        [UnityTest]
        public IEnumerator TheSameDuckTwiceIsOneMove()
        {
            yield return StartIn(11);
            foreach (Vector2 beside in new[] { Vector2.zero, new Vector2(0.3f, 0f), new Vector2(-0.3f, 0.2f) })
            {
                int moves = Round.Log.Count;
                int cell = GoodMove();
                TapCell(cell, beside);
                TapCell(cell, beside);
                yield return Frame();
                TapCell(cell, beside);
                Assert.AreEqual(moves + 1, Round.Log.Count);
            }
            yield return Until(() => IsCalm, "calm");
        }

        [UnityTest]
        public IEnumerator BlockedDucksAndWaterChangeNothing()
        {
            yield return StartIn(17);
            for (int cell = 0; cell < Round.Board.Cells.Length; cell++)
            {
                if (Round.CanTap(cell)) continue;
                for (int i = 0; i < 3; i++)
                {
                    TapCell(cell);
                    yield return Frame();
                }
            }
            Assert.AreEqual(0, Round.Log.Count);
            yield return Wait(1f);
        }

        [UnityTest]
        public IEnumerator AHelperWaitsForWhatIsInTheAir([Values] Helper helper, [Values(0, 4, 9, 14, 20, 26)] int framesAfterTheThirdDuck)
        {
            yield return StartIn(12);
            while (Round.DucksToGo > Round.DucksLeft || Round.Log.Count == 0)
            {
                TapCell(GoodMove());
                yield return Frame();
            }
            for (int i = 0; i < framesAfterTheThirdDuck; i++) yield return Frame();

            int left = Round.DucksToGo;
            yield return Tap(helper.ToString());
            Assert.AreEqual(GameState.Helping, State);
            TapCell(GoodMove());
            yield return Until(() => State != GameState.Helping, "the helper");
            Assert.AreEqual(2, Save.Helpers[(int)helper]);
            Assert.AreEqual(helper == Helper.Undo ? left + 3 : helper == Helper.Net ? left - 3 : left, Round.DucksToGo);
            yield return PlayToTheEnd(false);
        }

        [UnityTest]
        public IEnumerator TwoHelpersAtOnceAreOne()
        {
            yield return StartIn(12);
            TapCell(GoodMove());
            yield return Until(() => IsCalm, "calm");
            var one = new Finger();
            var two = new Finger();
            one.Press(Finger.MiddleOf(Find("Net")));
            two.Press(Finger.MiddleOf(Find("Undo")));
            one.Release();
            two.Release();
            yield return Until(() => CanPlay, "the helper");
            Assert.AreEqual(8, Save.Helpers.Sum());
        }

        [UnityTest]
        public IEnumerator AHelperWithoutAUseIsKept()
        {
            yield return StartIn(12);
            yield return Tap("Undo");
            yield return Until(() => CanPlay, "the helper");
            Assert.AreEqual(3, Save.Helpers[0]);
        }

        // The win starts when the tray is calm.
        [UnityTest]
        public IEnumerator TheTrayIsNotCalmBeforeTheLastBurst()
        {
            yield return StartIn(0);
            bool burst = false;
            Tray.Burst += (place, color) => burst = true;
            while (Round.Result == Result.Playing)
            {
                yield return Until(() => IsCalm, "calm");
                burst = false;
                TapCell(GoodMove());
            }
            while (!burst)
            {
                Assert.IsFalse(Tray.IsCalm);
                yield return Frame();
            }
        }

        [UnityTest]
        public IEnumerator ADuckInTheAirSwimsOnFromThere()
        {
            yield return StartIn(10);
            bool poured = false;
            Board.DuckPoured += () => poured = true;
            while (!poured)
            {
                yield return Until(() => IsCalm, "calm");
                TapCell(GoodMove());
                yield return Frame();
            }
            yield return Wait(0.1f);
            int cell = Enumerable.Range(0, Round.Board.Cells.Length).First(i => Round.CanTap(i) && Board.DuckAt(i).IsMoving);
            DuckView duck = Board.DuckAt(cell);

            Vector3 place = duck.transform.position;
            TapCell(cell);
            yield return Frame();
            Assert.Less(Vector3.Distance(place, duck.transform.position), 1f, "a jump");
            yield return Until(() => IsCalm, "calm");
            Assert.IsTrue(duck.InTray);
        }

        [UnityTest]
        public IEnumerator TheLastPlaceRaisesAnAlarmUntilThereIsRoom()
        {
            yield return StartIn(17);
            int alarms = 0;
            Tray.Alarmed += () => alarms++;
            while (Round.Tray.Count < Round.TraySize - 1)
            {
                Assert.AreEqual(0, alarms);
                TapCell(BadMove());
                yield return Until(() => IsCalm, "calm");
            }
            Assert.AreEqual(1, alarms);
            Assert.IsTrue(Alarm.isEmitting);

            yield return Tap("Undo");
            yield return Until(() => CanPlay && IsCalm, "the helper");
            Assert.IsFalse(Alarm.isEmitting);
            TapCell(BadMove());
            yield return Until(() => IsCalm, "calm");
            Assert.AreEqual(2, alarms);

            yield return FillTheTray();
            yield return Until(() => Ui.HasPopup, "the end");
            Assert.AreEqual(2, alarms);
            Assert.IsFalse(Alarm.isEmitting);
        }

        [UnityTest]
        public IEnumerator OnlyFreeWaterRipples()
        {
            yield return StartIn(11);
            int ripples = 0;
            UnityEngine.Object.FindFirstObjectByType<VfxPool>().Played += effect => ripples += effect == Effect.Ripple ? 1 : 0;
            int cell = GoodMove();
            TapCell(cell);
            yield return Until(() => IsCalm, "calm");
            Assert.AreEqual(0, ripples);

            TapWorld(Board.PlaceOf(cell));
            yield return Frame();
            Assert.AreEqual(1, ripples);
            TapWorld(Tray.PlaceAt(5));
            TapWorld(new Vector3(0f, 0f, -4f));
            yield return Frame();
            Assert.AreEqual(1, ripples);
        }

        private ParticleSystem Alarm => Read<ParticleSystem>(Tray, "alarm");

        private static void TapWorld(Vector3 place)
        {
            var finger = new Finger();
            finger.Press(Camera.main.WorldToScreenPoint(place));
            finger.Release();
        }

        private IEnumerator StartIn(int level)
        {
            yield return StartWith(new SaveData { Level = Math.Max(level, 12), RunningLevel = level, Coins = 100, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99 });
            Assert.IsTrue(CanPlay);
        }
    }
}
