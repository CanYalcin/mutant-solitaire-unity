using System;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>What the game remembers when it is closed.</summary>
    [Serializable]
    internal sealed class Progress
    {
        // the first start offers the easiest pair
        private const HeroClass k_FirstHero = HeroClass.Rogue;
        private const Element k_FirstElement = Element.Electricity;

        [SerializeField] private HeroClass m_Hero = k_FirstHero;
        [SerializeField] private Element m_Element = k_FirstElement;
        [SerializeField] private int[] m_LongestRuns = new int[0]; // by hero
        [SerializeField] private int m_KnownTips; // one bit for each
        [SerializeField] private Language m_Language;
        [SerializeField] private bool m_HasSound = true;
        [SerializeField] private bool m_HasVibration = true;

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

        public Language Language
        {
            get => m_Language;
            set => m_Language = value;
        }

        public bool HasSound
        {
            get => m_HasSound;
            set => m_HasSound = value;
        }

        public bool HasVibration
        {
            get => m_HasVibration;
            set => m_HasVibration = value;
        }

        /// <summary>Starts anew when nothing usable was saved.</summary>
        /// <param name="phone">The language of the first start.</param>
        public static Progress FromJson(string json, Language phone)
        {
            var progress = new Progress { m_Language = phone };
            try
            {
                JsonUtility.FromJsonOverwrite(json, progress); // what is missing stays as it is
            }
            catch (ArgumentException)
            {
                // damaged
            }
            if (!Enum.IsDefined(typeof(Language), progress.m_Language))
                progress.m_Language = phone;
            if (!Enum.IsDefined(typeof(HeroClass), progress.m_Hero))
                progress.m_Hero = k_FirstHero;
            if (!Enum.IsDefined(typeof(Element), progress.m_Element) || progress.m_Element == Element.None)
                progress.m_Element = k_FirstElement;
            int heroes = Enum.GetValues(typeof(HeroClass)).Length;
            progress.m_LongestRuns ??= new int[0];
            if (progress.m_LongestRuns.Length < heroes)
                Array.Resize(ref progress.m_LongestRuns, heroes);
            return progress;
        }

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>The number of the last fight, one more when that was won too, 0 before the first run.</summary>
        public int LongestRun(HeroClass hero) => m_LongestRuns[(int)hero];

        /// <summary>No hero has ever gone out.</summary>
        public bool IsNew => Array.TrueForAll(m_LongestRuns, run => run <= 0);

        /// <summary>It has been followed once and is never shown again.</summary>
        public bool Knows(Tip tip) => (m_KnownTips & 1 << (int)tip) != 0;

        public void Learn(Tip tip) => m_KnownTips |= 1 << (int)tip;

        /// <summary>Keeps how far this run has come, if none has come further.</summary>
        public void Reach(Run run) => m_LongestRuns[(int)run.Hero] = Mathf.Max(LongestRun(run.Hero), run.FightIndex + (run.IsWon ? 2 : 1));
    }
}
