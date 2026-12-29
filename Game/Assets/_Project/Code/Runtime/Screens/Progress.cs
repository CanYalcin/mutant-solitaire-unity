using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What the game remembers when it is closed.</summary>
    [Serializable]
    internal sealed class Progress
    {
        [SerializeField] private HeroClass m_Hero;
        [SerializeField] private Element m_Element = Element.Poison;
        [SerializeField] private int[] m_LongestRuns = new int[0]; // by hero

        /// <summary>The last choice.</summary>
        public HeroClass Hero
        {
            get => m_Hero;
            set => m_Hero = value;
        }

        /// <summary>The last choice.</summary>
        public Element Element
        {
            get => m_Element;
            set => m_Element = value;
        }

        /// <summary>Starts anew when nothing usable was saved.</summary>
        public static Progress FromJson(string json)
        {
            Progress progress = null;
            try
            {
                progress = JsonUtility.FromJson<Progress>(json);
            }
            catch (ArgumentException)
            {
                // damaged
            }
            progress ??= new Progress();
            if (!Enum.IsDefined(typeof(HeroClass), progress.m_Hero))
                progress.m_Hero = HeroClass.Warrior;
            if (!Enum.IsDefined(typeof(Element), progress.m_Element) || progress.m_Element == Element.None)
                progress.m_Element = Element.Poison;
            int heroes = Enum.GetValues(typeof(HeroClass)).Length;
            progress.m_LongestRuns ??= new int[0];
            if (progress.m_LongestRuns.Length < heroes)
                Array.Resize(ref progress.m_LongestRuns, heroes);
            return progress;
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>The number of the last fight, one more when that was won too, 0 before the first run.</summary>
        public int LongestRun(HeroClass hero) => m_LongestRuns[(int)hero];

        /// <summary>Keeps how far this run has come, if none has come further.</summary>
        public void Reach(Run run) => m_LongestRuns[(int)run.Hero] = Mathf.Max(LongestRun(run.Hero), run.FightIndex + (run.IsWon ? 2 : 1));
    }
}
