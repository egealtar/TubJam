using System;
using System.Collections;
using System.Linq;
using Ducks.Audio;
using Ducks.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ducks.PlayTests
{
    public class SoundTests : GameTest
    {
        private AudioSource[] Voices => Read<AudioSource[]>(Object.FindFirstObjectByType<SoundPlayer>(), "voices");
        private AudioSource Music => Read<AudioSource>(Object.FindFirstObjectByType<SoundPlayer>(), "music");

        [UnityTest]
        public IEnumerator EverySoundHasAClipAndAVolume()
        {
            yield return StartFresh();
            Array sounds = Read<Array>(Object.FindFirstObjectByType<SoundPlayer>(), "sounds");
            Assert.AreEqual(Enum.GetValues(typeof(Sound)).Length, sounds.Length);
            for (int i = 0; i < sounds.Length; i++)
            {
                object sound = sounds.GetValue(i);
                Assert.IsNotNull(sound.GetType().GetField("Clip").GetValue(sound), ((Sound)i).ToString());
                Assert.Greater((float)sound.GetType().GetField("Volume").GetValue(sound), 0f, ((Sound)i).ToString());
            }
        }

        [UnityTest]
        public IEnumerator ALevelIsHeard()
        {
            yield return StartWith(new SaveData { Level = 4, RunningLevel = 4, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99 });
            Assert.IsTrue(Music.isPlaying);
            TapCell(GoodMove());
            Assert.IsTrue(Voices.Any(voice => voice.isPlaying));
        }

        [UnityTest]
        public IEnumerator TheSwitchesSilenceTheGame()
        {
            yield return StartWith(new SaveData { Level = 4, RunningLevel = 4, Helpers = new[] { 3, 3, 3 }, LessonsSeen = 99, Sound = false, Music = false });
            while (Ui.Win != Open)
            {
                Assert.IsFalse(Music.isPlaying);
                Assert.IsFalse(Voices.Any(voice => voice.isPlaying));
                if (CanPlay) TapCell(GoodMove());
                yield return Frame();
            }

            yield return Tap("Second");
            yield return Until(() => !Ui.IsWiping, "home");
            yield return Tap("Settings");
            yield return Tap("Music");
            Assert.IsTrue(Music.isPlaying);
            yield return Tap("Sound");
            yield return Tap("Close");
            Assert.IsTrue(Voices.Any(voice => voice.isPlaying));
        }
    }
}
