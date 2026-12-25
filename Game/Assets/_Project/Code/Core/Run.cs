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
        internal GameRandom Random { get; }

        public Fight StartFight() =>
            new Fight(this, new EnemyDefinition(EnemyId.QueueCutter, 5, 20, new EnemyCard("QuickQuestion", EnemyEffect.Damage, damage: 1)));
    }
}
