using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ducks.Core;
using Ducks.Rules;
using Ducks.Save;
using Ducks.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Random = System.Random;

namespace Ducks.PlayTests
{
    /// <summary>Two fingers press everything they find for some minutes, with frames of every length.</summary>
    public class MonkeyTests : GameTest
    {
        private const int Frames = 6000;

        [UnityTest, Timeout(900000)]
        public IEnumerator NothingBreaks([Values(1, 2, 3, 4)] int seed)
        {
            yield return StartWith(new SaveData { Level = seed * 7, Coins = 2000, Helpers = new[] { 2, 2, 2 }, LessonsSeen = seed * 7 });
            var random = new Random(seed);
            var fingers = new[] { new Finger(), new Finger() };
            var visited = new SortedDictionary<string, int>();

            for (int i = 0; i < Frames; i++)
            {
                Time.captureDeltaTime = 1f / random.Next(20, 90);
                foreach (Finger finger in fingers)
                {
                    if (finger.IsDown)
                    {
                        if (random.Next(3) > 0) finger.Release();
                    }
                    else if (random.Next(3) == 0)
                    {
                        string name = NameOf(finger.Press(Aim(random)));
                        visited[name] = visited.GetValueOrDefault(name) + 1;
                    }
                }
                if (random.Next(1500) == 0)
                {
                    Game.SendMessage("OnApplicationPause", true);
                    fingers = new[] { new Finger(), new Finger() };
                    yield return StartAgain();
                }
                yield return random.Next(250) == 0 ? PressBack(random.Next(2) == 0) : Frame();
            }

            Debug.Log($"seed {seed} pressed: " + string.Join(", ", visited.Select(pair => pair.Key + " " + pair.Value)));
            Debug.Log($"seed {seed} reached level {Save.Level + 1} with {Save.Coins} coins");
        }

        private Vector2 Aim(Random random)
        {
            int choice = random.Next(100);
            if (choice < 70 && CanPlay)
            {
                int cell = random.Next(3) == 0 ? random.Next(Round.Board.Cells.Length) : Bot.Pick(Round, random, 700);
                if (cell >= 0) return PlaceOf(cell);
            }
            Button[] buttons = Ui.HasPopup ? Open.GetComponentsInChildren<Button>() : Buttons().ToArray();
            if (choice < 95 && buttons.Length > 0) return Finger.MiddleOf(buttons[random.Next(buttons.Length)]);
            return new Vector2(random.Next(Camera.main.pixelWidth), random.Next(Camera.main.pixelHeight));
        }

        private static string NameOf(GameObject hit)
        {
            if (hit == null) return "nothing";
            Button button = hit.GetComponentInParent<Button>();
            Popup popup = hit.GetComponentInParent<Popup>();
            string name = (button != null ? button.name : hit.name).Replace("(Clone)", "");
            return popup != null ? popup.name + "/" + name : name;
        }
    }
}
