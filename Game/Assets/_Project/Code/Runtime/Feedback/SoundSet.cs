using UnityEngine;

namespace Game.Runtime
{
    public enum Sound
    {
        Draw,
        Enemy,
        Hit,
        Shield,
        Ring,
        Poison,
        Electricity,
        Lock,
        Gold,
        Button,
        No,
        Win,
        Lose
    }

    /// <summary>Every sound of the game. Filled by the menu Game/Collect Sounds.</summary>
    public sealed class SoundSet : ScriptableObject
    {
        public const int TakeCount = 10;

        [Tooltip("By the length of the chain, each a step higher")]
        [SerializeField] private AudioClip[] m_Takes;
        [Tooltip("In the order of Sound")]
        [SerializeField] private AudioClip[] m_Clips;

        public AudioClip Get(Sound sound) => m_Clips[(int)sound];

        /// <summary>A card is taken.</summary>
        /// <param name="chain">From 1. The note stays the same after the highest one.</param>
        public AudioClip Take(int chain) => m_Takes[Mathf.Clamp(chain, 1, TakeCount) - 1];
    }
}
