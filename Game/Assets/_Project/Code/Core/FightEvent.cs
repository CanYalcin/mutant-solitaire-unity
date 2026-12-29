namespace Game.Core
{
    public enum FightEventKind
    {
        CardTaken,
        EnergyGained,
        ChargeGained,
        ChainEnded,
        CardDrawn,
        CardOpened,
        CardChanged,
        CardAdded,
        CardDestroyed,
        CardMovedBack,
        NextFitsAnything,
        ElementUsed,
        SkillUsed,
        ItemUsed,
        SpareSwapped,
        SpareWaits,
        SpareTicked,
        SpareReady,
        EnemyPlayed,
        EnemySkipped,
        ChargeStarted,
        ChargeTicked,
        ChargeReleased,
        ChargeDelayed,
        NothingHappened,
        Blocked,
        Hurt,
        Healed,
        ArmorGained,
        GuardGained,
        GuardUsed,
        FutureShown,
        NextHitStronger,
        GoldTaken,
        EnergyTaken,
        SkillsBanned,
        BanTicked,
        SkillsAllowed,
        ColumnLocked,
        LockTicked,
        KeyPlaced,
        ColumnUnlocked,
        FightWon,
        FightLost
    }

    /// <summary>
    /// One thing that happened, with everything needed to show it: when it is shown, the fight is already further.
    /// </summary>
    public readonly struct FightEvent
    {
        public FightEvent(FightEventKind kind, int column = -1, int id = 0, CardType type = default, int amount = 0, int before = 0, int after = 0, EnemyCard enemyCard = null)
        {
            Kind = kind;
            Column = column;
            Id = id;
            Type = type;
            Amount = amount;
            Before = before;
            After = after;
            EnemyCard = enemyCard;
        }

        public FightEventKind Kind { get; }
        public int Column { get; }

        /// <summary>The id of the card, or the <see cref="SkillId"/> or <see cref="ItemId"/>.</summary>
        public int Id { get; }

        public CardType Type { get; }

        /// <summary>For a card of the enemy the bonus its hit has now, for a key the column it opens.</summary>
        public int Amount { get; }

        /// <summary>The old rank of a card, or the old total of health, armor, energy or gold.</summary>
        public int Before { get; }

        /// <summary>The new rank or total. For a played card of the enemy how many of the next ones the player still knows, for everything that waits the turns that are left.</summary>
        public int After { get; }
        public EnemyCard EnemyCard { get; }
    }
}
