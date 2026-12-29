using System;
using UnityEngine;

namespace Game.Runtime
{
    internal enum Buzz
    {
        /// <summary>Hardly there.</summary>
        Tick,

        /// <summary>Something happened to the player. It stays rare, so that it means something.</summary>
        Knock
    }

    /// <summary>What the player hears and feels, if the settings allow it.</summary>
    internal sealed class Feedback
    {
        private readonly Progress m_Progress;
        private readonly SoundSet m_Sounds;
        private readonly Action<AudioClip> m_Play;
        private readonly Action<Buzz> m_Vibrate;

        public Feedback(Progress progress, SoundSet sounds, Action<AudioClip> play, Action<Buzz> vibrate)
        {
            m_Progress = progress;
            m_Sounds = sounds;
            m_Play = play;
            m_Vibrate = vibrate;
        }

        public void Play(Sound sound) => Play(m_Sounds.Get(sound));

        /// <summary>A card is taken.</summary>
        /// <param name="chain">With this card.</param>
        public void PlayTake(int chain) => Play(m_Sounds.Take(chain));

        public void Vibrate(Buzz buzz)
        {
            if (m_Progress.HasVibration)
                m_Vibrate(buzz);
        }

        private void Play(AudioClip clip)
        {
            if (m_Progress.HasSound)
                m_Play(clip);
        }
    }
}
