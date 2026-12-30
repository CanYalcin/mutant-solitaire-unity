using System;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>A skill or an item. The menus treat both the same.</summary>
    internal readonly struct Thing : IEquatable<Thing>
    {
        private readonly int m_Id;

        public Thing(SkillId id)
        {
            IsSkill = true;
            m_Id = (int)id;
        }

        public Thing(ItemId id)
        {
            IsSkill = false;
            m_Id = (int)id;
        }

        public bool IsSkill { get; }
        public SkillId Skill => (SkillId)m_Id;
        public ItemId Item => (ItemId)m_Id;
        public int Price => IsSkill ? Shop.SkillPrice : Shop.ItemPrice;
        public string Name => IsSkill ? Texts.Name(Skill) : Texts.Name(Item);

        public static int SlotCount(bool isSkill) => isSkill ? Run.SkillSlots : Run.ItemSlots;

        /// <summary>What is in a slot of the run, or nothing.</summary>
        public static Thing? InSlot(Run run, bool isSkill, int slot) =>
            isSkill ? slot < run.Skills.Count ? new Thing(run.Skills[slot]) : null
            : slot < run.Items.Count ? new Thing(run.Items[slot]) : null;

        /// <summary>What lies at this place of the bag, or nothing.</summary>
        public static Thing? InBag(Run run, bool isSkill, int place) =>
            isSkill ? place < run.SkillBag.Count ? new Thing(run.SkillBag[place]) : null
            : place < run.ItemBag.Count ? new Thing(run.ItemBag[place]) : null;

        public static bool HasFreeSlot(Run run, bool isSkill) => (isSkill ? run.Skills.Count : run.Items.Count) < SlotCount(isSkill);

        public string Effect(Run run) => IsSkill ? Texts.Effect(Skill, run.AmountOf(Skill)) : Texts.Effect(Item);

        public bool Buy(Shop shop) => IsSkill ? shop.Buy(Skill) : shop.Buy(Item);

        public bool Toggle(Run run) => IsSkill ? run.Toggle(Skill) : run.Toggle(Item);

        /// <summary>Is worn instead of this one, which goes into the bag.</summary>
        public bool SwapFor(Thing other, Run run) => IsSkill == other.IsSkill && (IsSkill ? run.Swap(Skill, other.Skill) : run.Swap(Item, other.Item));

        public bool Equals(Thing other) => IsSkill == other.IsSkill && m_Id == other.m_Id;

        public override bool Equals(object other) => other is Thing thing && Equals(thing);

        public override int GetHashCode() => IsSkill ? m_Id : ~m_Id;
    }
}
