using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum HeroClass
    {
        Warrior,
        Rogue
    }

    public enum Element
    {
        None,
        Poison,
        Electricity
    }

    /// <summary>What stays from fight to fight: gold, skills and items.</summary>
    public sealed class Run
    {
        public const int SkillSlots = 6;
        public const int ItemSlots = 4;
        private const int k_StartGold = 5;

        private readonly List<SkillId> m_Skills = new List<SkillId>();
        private readonly List<SkillId> m_SkillBag = new List<SkillId>();
        private readonly List<ItemId> m_Items = new List<ItemId>();
        private readonly List<ItemId> m_ItemBag = new List<ItemId>();
        private Fight m_Fight;
        private Shop m_Shop;
        private bool m_IsGivenUp;

        public Run(HeroClass hero, Element element, uint seed)
        {
            if (element == Element.None)
                throw new ArgumentException("A hero needs an element.", nameof(element));
            Hero = hero;
            Element = element;
            Random = new GameRandom(seed);
            foreach (SkillDefinition skill in Core.Skills.All)
            {
                // the class skill takes the place of the basic skill of its type
                if (skill.Kind == SkillKind.Class && skill.Type == HeroType || skill.Kind == SkillKind.Basic && skill.Type != HeroType)
                    Wear(skill.Id);
            }
        }

        public HeroClass Hero { get; }
        public Element Element { get; }

        /// <summary>The cards of the class deck and the class skill have this type.</summary>
        public CardType HeroType => Hero == HeroClass.Warrior ? CardType.Sword : CardType.Mask;

        public int Gold { get; internal set; } = k_StartGold;

        /// <summary>The enemy that is fought or was fought last, from 0.</summary>
        public int FightIndex { get; internal set; }

        /// <summary>The enemy that <see cref="StartFight"/> brings.</summary>
        public int NextIndex => m_Fight == null ? FightIndex : FightIndex + 1;

        public bool IsFighting => m_Fight?.Outcome == Outcome.None && !m_IsGivenUp;
        public bool IsWon => m_Fight?.Outcome == Outcome.Won && FightIndex == Enemies.All.Count - 1;
        public bool IsLost => m_Fight?.Outcome == Outcome.Lost || m_IsGivenUp;

        /// <summary>Only these can be used in a fight.</summary>
        public IReadOnlyList<SkillId> Skills => m_Skills;

        /// <summary>Owned, but without a slot.</summary>
        public IReadOnlyList<SkillId> SkillBag => m_SkillBag;

        /// <summary>Only these work in a fight.</summary>
        public IReadOnlyList<ItemId> Items => m_Items;

        /// <summary>Owned, but without a slot.</summary>
        public IReadOnlyList<ItemId> ItemBag => m_ItemBag;

        internal GameRandom Random { get; }

        /// <summary>The number in the effect of a skill. It is higher when the hero has the element of the skill.</summary>
        public int AmountOf(SkillId id)
        {
            SkillDefinition skill = Core.Skills.Get(id);
            return skill.Element == Element ? skill.MatchedAmount : skill.Amount;
        }

        /// <summary>The first fight, or the next one after a win.</summary>
        public Fight StartFight()
        {
            if (IsFighting || IsWon || IsLost)
                throw new InvalidOperationException("The run is over or its fight is still going on.");
            FightIndex = NextIndex;
            m_Shop = null;
            return m_Fight = new Fight(this, Enemies.All[FightIndex]);
        }

        /// <summary>Loses the run, between two fights against the enemy that would have come next.</summary>
        public void GiveUp()
        {
            if (IsWon || IsLost)
                return;
            if (!IsFighting)
                FightIndex = NextIndex;
            m_IsGivenUp = true;
        }

        /// <summary>The same shop until the next fight, so leaving and coming back does not change what it offers.</summary>
        public Shop OpenShop() => m_Shop ??= new Shop(this);

        /// <summary>Moves a skill between the slots and the bag. Not during a fight and not into a full row.</summary>
        public bool Toggle(SkillId id) => Toggle(m_Skills, m_SkillBag, SkillSlots, id) && SortSkills();

        /// <summary>Moves an item between the slots and the bag. Not during a fight and not into a full row.</summary>
        public bool Toggle(ItemId id) => Toggle(m_Items, m_ItemBag, ItemSlots, id);

        /// <summary>Takes a skill from the bag for one that goes into the bag. Not during a fight.</summary>
        public bool Swap(SkillId worn, SkillId other) => Swap(m_Skills, m_SkillBag, worn, other) && SortSkills();

        /// <summary>Puts an item from the bag into the place of one that goes into the bag. Not during a fight.</summary>
        public bool Swap(ItemId worn, ItemId other) => Swap(m_Items, m_ItemBag, worn, other);

        internal bool Wears(SkillId id) => m_Skills.Contains(id);

        /// <summary>Does not look at the number of slots, <see cref="Add(SkillId)"/> does.</summary>
        internal void Wear(SkillId id)
        {
            m_Skills.Add(id);
            SortSkills();
        }

        internal bool Owns(SkillId id) => m_Skills.Contains(id) || m_SkillBag.Contains(id);

        internal bool Owns(ItemId id) => m_Items.Contains(id) || m_ItemBag.Contains(id);

        internal void Add(SkillId id)
        {
            (m_Skills.Count < SkillSlots ? m_Skills : m_SkillBag).Add(id);
            SortSkills();
        }

        internal void Add(ItemId id) => (m_Items.Count < ItemSlots ? m_Items : m_ItemBag).Add(id);

        private bool SortSkills()
        {
            m_Skills.Sort(ByTypeAndCost);
            m_SkillBag.Sort(ByTypeAndCost);
            return true;
        }

        /// <summary>By type like the energy above them, and the cheap ones first. So a skill is easy to find in every fight and between them.</summary>
        private static int ByTypeAndCost(SkillId left, SkillId right)
        {
            (SkillDefinition a, SkillDefinition b) = (Core.Skills.Get(left), Core.Skills.Get(right));
            return (a.Type, a.Cost, a.Id).CompareTo((b.Type, b.Cost, b.Id));
        }

        private bool Toggle<T>(List<T> slots, List<T> bag, int max, T id)
        {
            if (IsFighting)
                return false;
            if (slots.Remove(id))
            {
                bag.Add(id);
                return true;
            }
            if (slots.Count >= max || !bag.Remove(id))
                return false;
            slots.Add(id);
            return true;
        }

        private bool Swap<T>(List<T> slots, List<T> bag, T worn, T other)
        {
            int slot = slots.IndexOf(worn);
            int place = bag.IndexOf(other);
            if (IsFighting || slot < 0 || place < 0)
                return false;
            slots[slot] = other;
            bag[place] = worn;
            return true;
        }
    }
}
