using System.Linq;
using Ducks.Rules;
using NUnit.Framework;

namespace Ducks.Tests
{
    public class HelperTests
    {
        private const int Tries = 20000;

        [Test]
        public void UndoRightAfterAMatchBringsTheTrioBack()
        {
            Round round = Tub.Of("R R R Y1 Y Y");
            round.Tap(0, 1);
            string before = Tub.StateOf(round);

            round.Tap(2);
            Assert.AreEqual("", Tub.TrayOf(round));
            Assert.IsTrue(round.CanTap(3), "the match melted the ice");

            round.Undo();
            Assert.AreEqual(before, Tub.StateOf(round));
            Assert.IsFalse(round.CanTap(3), "the ice is back");
        }

        [Test]
        public void UndoPutsThePouredDuckBackIntoTheBucket()
        {
            Round round = Tub.Of(
                "(RG",
                "Y");

            string before = Tub.StateOf(round);
            int id = round.Board.Cells[1].Id;
            round.Tap(1);
            Assert.AreEqual(1, round.Board.Cells[0].Waiting);

            round.Undo();
            Assert.AreEqual(before, Tub.StateOf(round));
            Assert.AreEqual(2, round.Board.Cells[0].Waiting);
            Assert.AreEqual(id, round.Board.Cells[1].Id);
        }

        [Test]
        public void UndoClosesTheFoamAgain()
        {
            Round round = Tub.Of("R~ Y");
            round.Tap(1);
            round.Undo();
            Assert.IsTrue(round.Board.Cells[0].Foam);
            Assert.IsFalse(round.CanTap(0));
        }

        [Test]
        public void UndoWorksBackToTheFirstMove()
        {
            Round round = Tub.Of(
                "R  (YB Y",
                "Y~ B   R2",
                "Y  B   B");
            string start = Tub.StateOf(round);

            while (round.Result == Result.Playing) round.Tap(Bot.Pick(round));
            Assert.Greater(round.Log.Count, 3);

            while (round.CanUndo) round.Undo();
            Assert.AreEqual(start, Tub.StateOf(round));
            Assert.AreEqual(0, round.Log.Count);
        }

        [Test]
        public void UndoStopsAtAHelper()
        {
            Round round = Tub.Of("R Y B R Y B R Y B");
            Assert.IsFalse(round.CanUndo, "nothing happened yet");

            round.Tap(0);
            round.Shuffle();
            Assert.IsFalse(round.CanUndo, "a helper is not taken back");

            round.Tap(1);
            Assert.IsTrue(round.CanUndo);
            round.Undo();
            Assert.IsFalse(round.CanUndo);
        }

        [Test]
        public void ShuffleOnlyMovesDucks()
        {
            Round round = Tub.Of(
                "R  Y~ # B2",
                "(G .  Y G",
                "R  B  G R",
                "Y  B  . .");
            round.Tap(12);
            string tray = Tub.TrayOf(round);
            Cell[] before = (Cell[])round.Board.Cells.Clone();

            Assert.IsTrue(round.Shuffle());

            Cell[] after = round.Board.Cells;
            Assert.AreEqual(tray, Tub.TrayOf(round));
            CollectionAssert.AreEquivalent(before.Select(Words), after.Select(Words));
            for (int i = 0; i < before.Length; i++)
                if (before[i].Kind != CellKind.Duck) Assert.AreEqual(before[i].Id, after[i].Id);
        }

        private static (CellKind, int, DuckColor, bool, int) Words(Cell cell) => (cell.Kind, cell.Id, cell.Color, cell.Foam, cell.Ice);

        [Test]
        public void ShuffleMakesALostPositionWinnable()
        {
            Round round = Tub.Of("B", "Y", "R", "G", "G", "G", "B", "B", "Y", "Y", "R", "R");
            Assert.IsNull(Solver.Solve(round, Tries), "in a single line the first seven ducks fill the tray");

            Assert.IsTrue(round.Shuffle());
            Assert.IsNotNull(Solver.Solve(round, Tries));
        }

        [Test]
        public void ShuffleChangesNothingWhenOnlyBlockedDucksAreLeft()
        {
            Round round = Tub.Of("Y R1 Y1 Y1 R1 R1");
            round.Tap(0);
            Assert.AreEqual(Result.Stuck, round.Result);
            string before = Tub.StateOf(round);

            Assert.IsFalse(round.Shuffle());
            Assert.AreEqual(before, Tub.StateOf(round));
        }

        [Test]
        public void ShuffleChangesNothingWhenNoMixCanBeWon()
        {
            Round round = Tub.Of("R Y B G P Y1 Y1");
            round.Tap(0, 1);
            string before = Tub.StateOf(round);

            Assert.IsFalse(round.Shuffle(), "no trio is left to melt the ice");
            Assert.AreEqual(before, Tub.StateOf(round));
            Assert.AreEqual(2, round.Log.Count, "the helper is not used");
            Assert.IsTrue(round.CanUndo);
        }

        [Test]
        public void TheNetCompletesTheColorWithTheMostDucksInTheTray()
        {
            Round round = Tub.Of(
                "Y~ B Y1",
                "B  B Y",
                "R  Y Y",
                "R  Y R");
            round.Tap(11, 10);
            round.Tap(7);
            Assert.AreEqual("RYY", Tub.TrayOf(round));
            Assert.AreEqual(DuckColor.Yellow, round.NetColor());

            Move move = round.Net();
            Assert.AreEqual("R", Tub.TrayOf(round));
            Assert.AreEqual(3, move.Match.Count);
            Assert.AreEqual(CellKind.Water, round.Board.Cells[8].Kind, "the duck in front goes first");
            Assert.AreEqual(0, round.Board.Cells[2].Ice, "it counts as a match");
            Assert.AreEqual(Result.Playing, round.Result);
        }

        [Test]
        public void TheNetReachesFrozenAndHiddenDucks()
        {
            Round round = Tub.Of(
                "Y~ B Y3",
                "B  Y B");
            round.Tap(4);
            Move move = round.Net();
            Assert.AreEqual(3, move.Match.Count);
            Assert.AreEqual(3, round.DucksLeft);
            Assert.AreEqual("", Tub.TrayOf(round));
        }

        [Test]
        public void TheNetWorksWithSixDucksInTheTray()
        {
            Round round = Tub.Of(
                "R Y B G P O",
                "R Y B G P O",
                "R Y B G P O");
            round.Tap(12, 13, 14, 15, 16, 17);
            round.Net();
            Assert.AreEqual(5, round.Tray.Count);
            Assert.AreEqual(Result.Playing, round.Result);
        }

        [Test]
        public void TheNetHasNothingToCatchWhenTheTrioIsStillInABucket()
        {
            Round round = Tub.Of(
                "(YYY",
                "Y",
                "#");
            Assert.IsNull(round.NetColor());
            Assert.IsFalse(round.Replay(new[] { Round.NetEntry }));
        }

        [Test]
        public void TheLastTrioInTheNetWins()
        {
            Round round = Tub.Of("Y1 Y~ Y");
            round.Net();
            Assert.AreEqual(Result.Won, round.Result);
        }

        [Test]
        public void RescueAfterAFullTrayCanBeWon()
        {
            Round round = FullTray();
            round.Rescue();
            Assert.AreEqual(Result.Playing, round.Result);
            Assert.LessOrEqual(round.Tray.Count, 4);
            Assert.IsNotNull(Solver.Solve(round, Tries));
        }

        [Test]
        public void RescueTwiceInARow()
        {
            Round round = FullTray();
            round.Rescue();
            while (round.Result == Result.Playing) round.Tap(Worst(round));
            Assert.AreEqual(Result.TrayFull, round.Result);

            round.Rescue();
            Assert.AreEqual(Result.Playing, round.Result);
            Assert.IsNotNull(Solver.Solve(round, Tries));
        }

        [Test]
        public void RescueWhenNoDuckCanMove()
        {
            Round round = Tub.Of(
                "Y  Y",
                "R1 R1",
                "Y  R1");
            round.Tap(4);
            Assert.AreEqual(Result.Stuck, round.Result);

            round.Rescue();
            Assert.AreEqual(Result.Playing, round.Result);
            Assert.IsNotNull(Solver.Solve(round, Tries), "the ice has made way");
        }

        [Test]
        public void RescueGoesBackToTheStartWhenNoMixCanBeWon()
        {
            Round round = Tub.Of("R Y B G P O K");
            string start = Tub.StateOf(round);
            round.Tap(0, 1, 2, 3, 4, 5, 6);
            Assert.AreEqual(Result.TrayFull, round.Result);

            round.Rescue();
            Assert.AreEqual(start, Tub.StateOf(round));
        }

        [Test]
        public void ASavedLogBringsBackTheSameRound()
        {
            Round round = FullTray();
            round.Rescue();
            round.Tap(Worst(round));
            round.Net();
            round.Tap(Worst(round));
            round.Undo();
            round.Shuffle();
            round.Tap(Bot.Pick(round));

            Round copy = Many();
            Assert.IsTrue(copy.Replay(round.Log));
            Assert.AreEqual(Tub.StateOf(round), Tub.StateOf(copy));

            copy.Undo();
            round.Undo();
            Assert.AreEqual(Tub.StateOf(round), Tub.StateOf(copy));
        }

        [TestCase(1)]
        [TestCase(99)]
        [TestCase(-3)]
        [TestCase(int.MaxValue)]
        [TestCase(int.MinValue)]
        public void AWrongEntryIsRefused(int entry)
        {
            Round round = Tub.Of("R .");
            string before = Tub.StateOf(round);
            Assert.IsFalse(round.Replay(new[] { entry }));
            Assert.AreEqual(before, Tub.StateOf(round));
        }

        private static Round Many() => Tub.Of(
            "R Y B G P O",
            "R Y B G P O",
            "R Y B G P O",
            "K K K R R R",
            "Y B G P O K",
            "Y B G P O K",
            "Y B G P O K");

        private static Round FullTray()
        {
            Round round = Many();
            while (round.Result == Result.Playing) round.Tap(Worst(round));
            Assert.AreEqual(Result.TrayFull, round.Result);
            return round;
        }

        private static int Worst(Round round) => Enumerable.Range(0, round.Board.Cells.Length)
            .Where(round.CanTap)
            .OrderBy(cell => MatchResolver.Count(round.Tray, round.Board.Cells[cell].Color))
            .ThenBy(cell => cell)
            .First();
    }
}
