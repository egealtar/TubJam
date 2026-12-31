using System.Collections.Generic;
using Ducks.Rules;
using NUnit.Framework;

namespace Ducks.Tests
{
    public class RoundTests
    {
        [Test]
        public void OnlyDucksWithAWayToTheFrontAreFree()
        {
            Round round = Tub.Of(
                "R Y B",
                "G # .",
                "P O .");

            Assert.IsTrue(round.CanTap(2), "blue has water in front");
            Assert.IsTrue(round.CanTap(6), "purple is on the front row");
            Assert.IsTrue(round.CanTap(7), "orange is on the front row");
            Assert.IsFalse(round.CanTap(0));
            Assert.IsFalse(round.CanTap(1));
            Assert.IsFalse(round.CanTap(3));
            Assert.IsFalse(round.CanTap(4), "soap is no duck");
            Assert.IsFalse(round.CanTap(5), "water is no duck");
        }

        [Test]
        public void ADuckThatLeavesOpensTheWayForItsNeighbours()
        {
            Round round = Tub.Of(
                "R Y",
                "G #");

            round.Tap(2);
            Assert.IsTrue(round.CanTap(0));
            Assert.IsFalse(round.CanTap(1));

            round.Tap(0);
            Assert.IsTrue(round.CanTap(1));
        }

        [Test]
        public void ThePathIsTheShortestWayAroundTheSoap()
        {
            Round round = Tub.Of(
                "R . .",
                "# # .",
                ". . .");

            Move move = round.Tap(0);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 5, 8 }, move.Path);
        }

        [Test]
        public void EqualColorsSitSideBySide()
        {
            Round round = Tub.Of("R Y R B Y");
            round.Tap(0, 1, 2, 3, 4);
            Assert.AreEqual("RRYYB", Tub.TrayOf(round));
        }

        [Test]
        public void ThreeOfAColorLeaveTheTrayAtOnce()
        {
            Round round = Tub.Of("R Y R B R Y");
            round.Tap(0, 1, 2, 3);

            Move move = round.Tap(4);
            Assert.AreEqual("YB", Tub.TrayOf(round));
            Assert.AreEqual(3, move.Match.Count);
            Assert.IsTrue(move.Match.TrueForAll(duck => duck.Color == DuckColor.Red));
            Assert.IsTrue(round.CanTap(5), "the next tap does not wait for the match on the screen");
        }

        [Test]
        public void TheSeventhDuckLosesWithoutAMatch()
        {
            Round round = Tub.Of("R R Y Y B B G G");
            round.Tap(0, 1, 2, 3, 4, 5);
            Assert.AreEqual(Result.Playing, round.Result);

            round.Tap(6);
            Assert.AreEqual(Result.TrayFull, round.Result);
            Assert.IsFalse(round.CanTap(7), "a lost round takes no taps");
        }

        [Test]
        public void TheSeventhDuckDoesNotLoseWhenItCompletesATrio()
        {
            Round round = Tub.Of("R R Y Y B B R Y B");
            round.Tap(0, 1, 2, 3, 4, 5, 6);
            Assert.AreEqual("YYBB", Tub.TrayOf(round));
            Assert.AreEqual(Result.Playing, round.Result);

            round.Tap(7, 8);
            Assert.AreEqual(Result.Won, round.Result);
        }

        [Test]
        public void AFullTrayLosesEvenWhenTheTubIsEmpty()
        {
            Round round = Tub.Of("R Y B G P O K");
            round.Tap(0, 1, 2, 3, 4, 5, 6);
            Assert.AreEqual(0, round.DucksLeft);
            Assert.AreEqual(Result.TrayFull, round.Result);
        }

        [Test]
        public void ALevelWithAMissingDuckIsNotWon()
        {
            Round round = Tub.Of("R R");
            round.Tap(0, 1);
            Assert.AreEqual(Result.Stuck, round.Result);
        }

        [Test]
        public void NoDuckWithAWayOutEndsTheRound()
        {
            Round round = Tub.Of(
                "Y R1 Y",
                "# R1 #",
                "Y R1 #");

            Assert.AreEqual(Result.Playing, round.Result);
            round.Tap(6);
            Assert.AreEqual(Result.Stuck, round.Result);
        }

        [Test]
        public void FoamOpensWhenADuckNextToItLeaves()
        {
            Round round = Tub.Of(
                "R~ Y .",
                ".  . .");

            Assert.IsFalse(round.CanTap(0), "water next to foam does not open it");
            round.Tap(1);
            Assert.IsFalse(round.Board.Cells[0].Foam);
            Assert.IsTrue(round.CanTap(0));
        }

        [Test]
        public void IceMeltsWithEveryMatchAndNotWithEveryTap()
        {
            Round round = Tub.Of("R2 Y Y Y B B B");
            round.Tap(1, 2);
            Assert.AreEqual(2, round.Board.Cells[0].Ice);

            round.Tap(3);
            Assert.AreEqual(1, round.Board.Cells[0].Ice);
            Assert.IsFalse(round.CanTap(0));

            round.Tap(4, 5, 6);
            Assert.AreEqual(0, round.Board.Cells[0].Ice);
            Assert.IsTrue(round.CanTap(0));
        }

        [Test]
        public void ABucketPoursTheNextDuckWhenThePlaceInFrontIsEmpty()
        {
            Round round = Tub.Of(
                "(RGB #",
                "Y    Y");

            Assert.AreEqual(5, round.DucksLeft);
            Assert.AreEqual(3, round.Board.Cells[0].Waiting);

            var colors = new List<DuckColor>();
            for (int i = 0; i < 4; i++) colors.Add(round.Tap(2).Duck.Color);

            CollectionAssert.AreEqual(new[] { DuckColor.Yellow, DuckColor.Red, DuckColor.Green, DuckColor.Blue }, colors);
            Assert.AreEqual(0, round.Board.Cells[0].Waiting);
            Assert.AreEqual(CellKind.Water, round.Board.Cells[2].Kind);
        }

        [Test]
        public void EveryDuckHasItsOwnNumber()
        {
            Round round = Tub.Of(
                "(RGB Y (KK",
                "R    G Y");

            var ids = new HashSet<int>();
            while (round.Result == Result.Playing) Assert.IsTrue(ids.Add(round.Tap(Bot.Pick(round)).Duck.Id));
            Assert.Greater(ids.Count, 6);
        }
    }
}
