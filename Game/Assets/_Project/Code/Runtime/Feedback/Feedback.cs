using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What the player hears, if the settings allow it.</summary>
    internal sealed class Feedback
    {
        private readonly Progress m_Progress;
        private readonly SoundSet m_Sounds;
        private readonly Action<AudioClip> m_Play;

        public Feedback(Progress progress, SoundSet sounds, Action<AudioClip> play)
        {
            m_Progress = progress;
            m_Sounds = sounds;
            m_Play = play;
        }

        public void Play(Sound sound) => Play(m_Sounds.Get(sound));

        /// <summary>A card is taken.</summary>
        /// <param name="chain">With this card.</param>
        public void PlayTake(int chain) => Play(m_Sounds.Take(chain));

        private void Play(AudioClip clip)
        {
            if (m_Progress.HasSound)
                m_Play(clip);
        }
    }
}
