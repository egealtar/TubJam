using System.Collections.Generic;
using System.Linq;
using Ducks.Data;
using Ducks.Rules;
using NUnit.Framework;
using UnityEditor;

namespace Ducks.Tests
{
    public class LevelTests
    {
        private const int Tries = 200000;

        private static IEnumerable<int> Levels() => Enumerable.Range(0, Config.Levels.Length);
        private static GameConfig Config => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Config/GameConfig.asset");

        [Test]
        public void ThereAreThirtyDifferentLevels()
        {
            Assert.AreEqual(30, Config.Levels.Length);
            Assert.AreEqual(30, Config.Levels.Select(level => Tub.BoardOf(level.CreateRound(0))).Distinct().Count());
        }

        [TestCaseSource(nameof(Levels))]
        public void TheSolverWinsTheLevel(int index)
        {
            LevelData level = Config.Levels[index];
            Assert.IsNull(level.OddColor(), "every color comes in threes");

            Round round = level.CreateRound(index);
            List<int> moves = Solver.Solve(round, Tries);
            Assert.IsNotNull(moves);

            foreach (int cell in moves)
            {
                Assert.IsTrue(round.CanTap(cell));
                round.Tap(cell);
            }
            Assert.AreEqual(Result.Won, round.Result);
            Assert.AreEqual(0, round.DucksLeft);
            Assert.AreEqual(0, round.Tray.Count);
        }

        [TestCase(6)]
        [TestCase(11)]
        [TestCase(16)]
        public void ALessonBeginsWithItsNewThing(int number)
        {
            Round round = Config.Levels[number - 1].CreateRound(0);
            int before = Obstacles(round);
            foreach (int cell in Solver.Solve(round, Tries).Take(MatchResolver.MatchSize)) round.Tap(cell);
            Assert.Less(Obstacles(round), before);
        }

        private static int Obstacles(Round round) => round.Board.Cells.Sum(cell => (cell.Foam ? 1 : 0) + cell.Ice + cell.Waiting);

        [TestCaseSource(nameof(Levels))]
        public void CarelessPlayKeepsAllRules(int index)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var random = new System.Random(seed);
                Round round = Config.Levels[index].CreateRound(seed);
                int gone = 0, all = round.DucksLeft, rescues = 0;

                for (int step = 0; step < 400 && round.Result != Result.Won; step++)
                {
                    string before = Tub.StateOf(round);
                    if (round.Result != Result.Playing)
                    {
                        if (++rescues > 5) break;
                        round.Rescue();
                        Assert.AreEqual(Result.Playing, round.Result, before);
                    }
                    else if (random.Next(12) == 0) round.Shuffle();
                    else if (random.Next(12) == 0 && round.NetColor() != null) round.Net();
                    else
                    {
                        round.Tap(Bot.Pick(round, random, 900));
                        if (random.Next(4) == 0)
                        {
                            round.Undo();
                            Assert.AreEqual(before, Tub.StateOf(round));
                        }
                    }
                    CheckRules(round);
                    CheckFreeDucks(round);
                }

                gone = all - round.DucksLeft - round.Tray.Count;
                Assert.AreEqual(0, gone % MatchResolver.MatchSize, "ducks only leave in threes");

                Round copy = Config.Levels[index].CreateRound(seed);
                Assert.IsTrue(copy.Replay(round.Log));
                Assert.AreEqual(Tub.StateOf(round), Tub.StateOf(copy));
            }
        }

        private static void CheckRules(Round round)
        {
            Assert.LessOrEqual(round.Tray.Count, Round.TraySize);
            for (int i = 0; i < round.Tray.Count; i++)
            {
                Assert.Less(MatchResolver.Count(round.Tray, round.Tray[i].Color), MatchResolver.MatchSize);
                bool newColor = i == 0 || round.Tray[i].Color != round.Tray[i - 1].Color;
                if (newColor) Assert.IsFalse(round.Tray.Take(i).Any(duck => duck.Color == round.Tray[i].Color), "a color is split");
            }
        }

        // Simple reference implementation to compare with.
        private static void CheckFreeDucks(Round round)
        {
            for (int cell = 0; cell < round.Board.Cells.Length; cell++)
            {
                bool expected = round.Board.Cells[cell].CanSwim && ReachesTheFront(round.Board, cell, new HashSet<int>());
                Assert.AreEqual(expected, round.Exits.IsFree(cell), $"cell {cell} in {Tub.StateOf(round)}");
            }
        }

        private static bool ReachesTheFront(Board board, int cell, HashSet<int> seen)
        {
            if (!seen.Add(cell)) return false;
            if (board.IsFrontRow(cell)) return true;
            for (int side = 0; side < Board.Sides; side++)
            {
                int next = board.Next(cell, side);
                if (next >= 0 && board.Cells[next].Kind == CellKind.Water && ReachesTheFront(board, next, seen)) return true;
            }
            return false;
        }
    }
}
