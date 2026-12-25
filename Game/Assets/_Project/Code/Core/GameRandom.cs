using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// SplitMix32. The same seed gives the same numbers on every device, which System.Random does not promise.
    /// </summary>
    public sealed class GameRandom
    {
        private uint m_State;

        public GameRandom(uint seed) => m_State = seed;

        /// <summary>A number from 0 to <paramref name="max"/> - 1.</summary>
        public int Next(int max)
        {
            m_State += 0x9E3779B9;
            uint z = m_State;
            z = (z ^ (z >> 16)) * 0x85EBCA6B;
            z = (z ^ (z >> 13)) * 0xC2B2AE35;
            z ^= z >> 16;
            return (int)((ulong)z * (uint)max >> 32);
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = Next(i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }
        }
    }
}
