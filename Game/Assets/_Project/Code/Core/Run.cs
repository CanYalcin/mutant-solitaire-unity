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

    /// <summary>What stays from fight to fight.</summary>
    public sealed class Run
    {
        private const int k_StartGold = 5;

        private readonly List<ItemId> m_Items = new List<ItemId>();

        public Run(HeroClass hero, Element element, uint seed)
        {
            Hero = hero;
            Element = element;
            Random = new GameRandom(seed);
        }

        public HeroClass Hero { get; }
        public Element Element { get; }

        /// <summary>The cards of the class deck and the class skill have this type.</summary>
        public CardType HeroType => Hero == HeroClass.Warrior ? CardType.Sword : CardType.Mask;

        public int Gold { get; internal set; } = k_StartGold;
        public IReadOnlyList<ItemId> Items => m_Items;
        internal GameRandom Random { get; }

        /// <summary>The number in the effect of a skill. It is higher when the hero has the element of the skill.</summary>
        public int AmountOf(SkillId id)
        {
            SkillDefinition skill = Skills.Get(id);
            return skill.Element == Element ? skill.MatchedAmount : skill.Amount;
        }

        internal void PutOn(ItemId item) => m_Items.Add(item);

        public Fight StartFight() =>
            new Fight(this, Enemies.All[0]);
    }
}
