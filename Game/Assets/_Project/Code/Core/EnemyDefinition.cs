using System.Collections.Generic;

namespace Game.Core
{
    public enum EnemyId
    {
        QueueJumper,
        SalesStaff,
        Landlord,
        TrafficOfficer,
        AngryCustomer
    }

    public enum EnemyEffect
    {
        Damage,

        /// <summary>Only when the chain that just ended had more than 5 cards.</summary>
        DamageAfterLongChain,

        /// <summary>Takes the amount in gold, or hurts when there is not enough.</summary>
        GoldOrDamage,

        TakeGold,
        BanSkills,
        AddCards,

        /// <summary>From the type with the most energy.</summary>
        TakeEnergy,

        NextHitStronger,
        LockColumn,
        NewNumbers
    }

    /// <summary>One action card of an enemy.</summary>
    public sealed class EnemyCard
    {
        public EnemyCard(string id, EnemyEffect effect, int amount = 0, int damage = 0, int wait = 0, int copies = 1)
        {
            Id = id;
            Effect = effect;
            Amount = amount;
            Damage = damage;
            Wait = wait;
            Copies = copies;
        }

        /// <summary>The name of its texts.</summary>
        public string Id { get; }

        public EnemyEffect Effect { get; }
        public int Amount { get; }
        public int Damage { get; }

        /// <summary>Turns of charging before it takes effect.</summary>
        public int Wait { get; }

        /// <summary>How often the card is in the deck.</summary>
        public int Copies { get; }
    }

    public sealed class EnemyDefinition
    {
        public EnemyDefinition(EnemyId id, int columns, int cards, params EnemyCard[] deck)
        {
            Id = id;
            Columns = columns;
            Cards = cards;
            Deck = deck;
        }

        public EnemyId Id { get; }
        public int Columns { get; }

        /// <summary>Solitaire cards on the board at the start.</summary>
        public int Cards { get; }

        public IReadOnlyList<EnemyCard> Deck { get; }
    }
}
