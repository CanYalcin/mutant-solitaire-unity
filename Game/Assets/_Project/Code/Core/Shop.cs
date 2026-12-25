using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>One visit between two fights. It never offers what the run already owns.</summary>
    public sealed class Shop
    {
        public const int SkillPrice = 8;
        public const int ItemPrice = 6;
        public const int RerollPrice = 2;
        private const int k_ItemCount = 4;

        private readonly Run m_Run;
        private readonly List<SkillId> m_Skills = new List<SkillId>();
        private readonly List<ItemId> m_Items = new List<ItemId>();

        internal Shop(Run run)
        {
            m_Run = run;
            Stock();
        }

        /// <summary>One of every type that is not sold out.</summary>
        public IReadOnlyList<SkillId> Skills => m_Skills;

        public IReadOnlyList<ItemId> Items => m_Items;

        public bool Buy(SkillId id)
        {
            if (!CanPay(SkillPrice) || !m_Skills.Remove(id))
                return false;
            m_Run.Gold -= SkillPrice;
            m_Run.Add(id);
            return true;
        }

        public bool Buy(ItemId id)
        {
            if (!CanPay(ItemPrice) || !m_Items.Remove(id))
                return false;
            m_Run.Gold -= ItemPrice;
            m_Run.Add(id);
            return true;
        }

        /// <summary>Offers new things for gold. False also when nothing is left to offer.</summary>
        public bool Reroll()
        {
            if (!CanPay(RerollPrice))
                return false;
            Stock();
            if (m_Skills.Count + m_Items.Count == 0)
                return false;
            m_Run.Gold -= RerollPrice;
            return true;
        }

        private bool CanPay(int price) => m_Run.Gold >= price && !m_Run.IsFighting;

        private void Stock()
        {
            List<SkillDefinition> free = Core.Skills.All.Where(skill => skill.Kind != SkillKind.Class && !m_Run.Owns(skill.Id)).ToList();
            m_Run.Random.Shuffle(free);
            List<SkillDefinition> offer = free.GroupBy(skill => skill.Type).Select(type => type.First()).ToList();
            // the hero's element is always there while any skill of it is left
            SkillDefinition matching = free.Find(skill => skill.Element == m_Run.Element);
            if (matching != null && !offer.Exists(skill => skill.Element == m_Run.Element))
                offer[offer.FindIndex(skill => skill.Type == matching.Type)] = matching;
            m_Skills.Clear();
            m_Skills.AddRange(offer.OrderBy(skill => skill.Type).Select(skill => skill.Id));

            m_Items.Clear();
            m_Items.AddRange(((ItemId[])Enum.GetValues(typeof(ItemId))).Where(item => !m_Run.Owns(item)));
            m_Run.Random.Shuffle(m_Items);
            if (m_Items.Count > k_ItemCount)
                m_Items.RemoveRange(k_ItemCount, m_Items.Count - k_ItemCount);
        }
    }
}
