using System;
using System.Linq;
using Game.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    public class SoundTests
    {
        internal static SoundSet Sounds => AssetDatabase.LoadAssetAtPath<SoundSet>("Assets/_Project/Audio/SoundSet.asset");

        [Test]
        public void EverySoundIsItsOwn()
        {
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
                Assert.That(Sounds.Get(sound).name, Is.EqualTo(sound.ToString()));
        }

        [TestCase(1, "Take_0")]
        [TestCase(10, "Take_9")]
        [TestCase(40, "Take_9")]
        public void TheNoteOfATakenCardRisesWithTheChain(int chain, string name) => Assert.That(Sounds.Take(chain).name, Is.EqualTo(name));

        [Test]
        public void EveryNoteIsThere()
        {
            for (int i = 0; i < SoundSet.TakeCount; i++)
                Assert.That(Sounds.Take(i + 1).name, Is.EqualTo("Take_" + i));
        }

        /// <summary>A sound that has to be loaded first would come late.</summary>
        [Test]
        public void EverySoundWaitsInMemory()
        {
            string[] files = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Audio" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.That(files, Has.Length.EqualTo(SoundSet.TakeCount + Enum.GetValues(typeof(Sound)).Length));
            foreach (string file in files)
            {
                AudioImporterSampleSettings settings = ((AudioImporter)AssetImporter.GetAtPath(file)).defaultSampleSettings;
                Assert.That((settings.loadType, settings.preloadAudioData), Is.EqualTo((AudioClipLoadType.DecompressOnLoad, true)), file);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(file);
                Assert.That(clip.channels, Is.EqualTo(1), file);
                Assert.That(clip.length, Is.LessThan(2), file);
            }
        }

        /// <summary>A card is heard when it is touched, not a moment later.</summary>
        [Test]
        public void SoundsStartSoon() => Assert.That(AudioSettings.GetConfiguration().dspBufferSize, Is.LessThanOrEqualTo(512));

        /// <summary>Android has a fast way for sounds in the rate of the phone. On the test phone 42 ms instead of 130 ms.</summary>
        [Test]
        public void SoundsTakeTheFastWay()
        {
            using var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
            Assert.That(settings.FindProperty("m_SampleRate").intValue, Is.EqualTo(48000));
        }

        [Test]
        public void TheMusicOfThePlayerGoesOn() => Assert.That(PlayerSettings.muteOtherAudioSources, Is.False);
    }
}
