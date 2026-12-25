using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// What the player sees of a fight. The fight itself is already further: this copy only moves on with
    /// <see cref="Apply"/>, one event at a time, and knows nothing that has not happened on the screen yet.
    /// </summary>
    public sealed class ShownFight
    {
        private readonly List<Card>[] m_Columns;
        private readonly int[] m_Energy = new int[4];
        private readonly int[] m_Locks;
        private readonly Card[] m_Keys;
        private readonly List<EnemyCard> m_Known = new List<EnemyCard>();

        /// <summary>A copy of the fight as it is now.</summary>
        public ShownFight(Fight fight)
        {
            Fight = fight;
            m_Columns = new List<Card>[fight.ColumnCount];
            m_Locks = new int[fight.ColumnCount];
            m_Keys = new Card[fight.ColumnCount];
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                m_Columns[i] = new List<Card>(Fight.MaxColumnLength);
                foreach (Card card in fight.Column(i))
                    m_Columns[i].Add(Copy(card));
                m_Locks[i] = fight.LockedFor(i);
            }
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                if (fight.KeyOf(i) != null)
                    m_Keys[i] = Find(fight.KeyOf(i).Id);
            }
            for (int i = 0; i < m_Energy.Length; i++)
                m_Energy[i] = fight.Energy((CardType)i);
            LearnNextCards();
            Current = Copy(fight.Current);
            Spare = fight.Spare == null ? null : Copy(fight.Spare);
            SpareTurns = fight.SpareTurns;
            Outcome = fight.Outcome;
            Health = fight.Health;
            Armor = fight.Armor;
            Chain = fight.Chain;
            Charges = fight.Charges;
            NextFitsAnything = fight.NextFitsAnything;
            ChargingCard = fight.ChargingCard;
            ChargeTurns = fight.ChargeTurns;
            SkillBan = fight.SkillBan;
            IsGuarded = fight.IsGuarded;
            Gold = fight.Run.Gold;
        }

        /// <summary>The real one, for questions about what the player may do now.</summary>
        public Fight Fight { get; }

        public Run Run => Fight.Run;
        public EnemyDefinition Enemy => Fight.Enemy;
        public int ColumnCount => m_Columns.Length;
        public Outcome Outcome { get; private set; }
        public Card Current { get; private set; }
        public Card Spare { get; private set; }
        public int SpareTurns { get; private set; }
        public int Health { get; private set; }
        public int Armor { get; private set; }
        public int Gold { get; private set; }
        public int Chain { get; private set; }
        public int Charges { get; private set; }
        public bool NextFitsAnything { get; private set; }
        public EnemyCard ChargingCard { get; private set; }
        public int ChargeTurns { get; private set; }
        public int SkillBan { get; private set; }
        public bool IsGuarded { get; private set; }
        public int KnownCount => m_Known.Count;

        public IReadOnlyList<Card> Column(int column) => m_Columns[column];

        public int Energy(CardType type) => m_Energy[(int)type];

        public int LockedFor(int column) => m_Locks[column];

        public Card KeyOf(int column) => m_Keys[column];

        public bool IsOnBoard(Card card) => Find(card.Id) != null;

        public EnemyCard KnownCard(int index) => m_Known[index];

        public void Apply(in FightEvent happened)
        {
            switch (happened.Kind)
            {
                case FightEventKind.CardTaken:
                    Current = RemoveFront(happened.Column);
                    NextFitsAnything = false;
                    Chain++;
                    break;
                case FightEventKind.EnergyGained:
                case FightEventKind.EnergyTaken:
                case FightEventKind.SkillUsed:
                    m_Energy[(int)happened.Type] = happened.After;
                    break;
                case FightEventKind.ChargeGained:
                    Charges = happened.After;
                    break;
                case FightEventKind.ElementUsed:
                    Charges = 0;
                    break;
                case FightEventKind.ChainEnded:
                    Chain = 0;
                    NextFitsAnything = false;
                    break;
                case FightEventKind.NextFitsAnything:
                    NextFitsAnything = true;
                    break;
                case FightEventKind.CardDrawn:
                    Current = new Card(happened.Id, happened.After, happened.Type) { IsOpen = true };
                    break;
                case FightEventKind.SpareSwapped:
                    (Current, Spare) = (Spare, Current);
                    SpareTurns = Fight.SpareRecharge;
                    break;
                case FightEventKind.SpareTicked:
                case FightEventKind.SpareReady:
                    SpareTurns = happened.After;
                    break;
                case FightEventKind.CardOpened:
                    Find(happened.Column, happened.Id).IsOpen = true;
                    break;
                case FightEventKind.CardChanged:
                    Find(happened.Column, happened.Id).Rank = happened.After;
                    break;
                case FightEventKind.CardAdded:
                    m_Columns[happened.Column].Insert(0, new Card(happened.Id, happened.After, happened.Type));
                    break;
                case FightEventKind.CardDestroyed:
                    RemoveFront(happened.Column);
                    break;
                case FightEventKind.CardMovedBack:
                    Card moved = RemoveFront(happened.Column);
                    moved.IsOpen = false;
                    m_Columns[happened.Column].Insert(0, moved);
                    break;
                case FightEventKind.EnemyPlayed:
                    m_Known.RemoveRange(0, m_Known.Count - happened.After);
                    break;
                case FightEventKind.FutureShown:
                    LearnNextCards();
                    break;
                case FightEventKind.ChargeStarted:
                case FightEventKind.ChargeTicked:
                case FightEventKind.ChargeDelayed:
                    ChargingCard = happened.EnemyCard;
                    ChargeTurns = happened.After;
                    break;
                case FightEventKind.ChargeReleased:
                    ChargingCard = null;
                    ChargeTurns = 0;
                    break;
                case FightEventKind.Hurt:
                case FightEventKind.Healed:
                    Health = happened.After;
                    break;
                case FightEventKind.Blocked:
                case FightEventKind.ArmorGained:
                    Armor = happened.After;
                    break;
                case FightEventKind.GuardGained:
                    IsGuarded = true;
                    break;
                case FightEventKind.GuardUsed:
                    IsGuarded = false;
                    break;
                case FightEventKind.GoldTaken:
                    Gold = happened.After;
                    break;
                case FightEventKind.SkillsBanned:
                case FightEventKind.BanTicked:
                case FightEventKind.SkillsAllowed:
                    SkillBan = happened.After;
                    break;
                case FightEventKind.ColumnLocked:
                case FightEventKind.LockTicked:
                    m_Locks[happened.Column] = happened.After;
                    break;
                case FightEventKind.KeyPlaced:
                    m_Keys[happened.Amount] = Find(happened.Column, happened.Id);
                    break;
                case FightEventKind.ColumnUnlocked:
                    m_Locks[happened.Column] = 0;
                    m_Keys[happened.Column] = null;
                    break;
                case FightEventKind.FightWon:
                    Gold = happened.After;
                    Outcome = Outcome.Won;
                    break;
                case FightEventKind.FightLost:
                    Outcome = Outcome.Lost;
                    break;
            }
        }

        private static Card Copy(Card card) => new Card(card.Id, card.Rank, card.Type) { IsOpen = card.IsOpen };

        // the names are not in the event, but no command that changes them comes before this one is shown
        private void LearnNextCards()
        {
            m_Known.Clear();
            for (int i = 0; i < Fight.KnownCount; i++)
                m_Known.Add(Fight.KnownCard(i));
        }

        private Card RemoveFront(int column)
        {
            List<Card> cards = m_Columns[column];
            Card card = cards[^1];
            cards.RemoveAt(cards.Count - 1);
            return card;
        }

        private Card Find(int id)
        {
            for (int i = 0; i < m_Columns.Length; i++)
            {
                Card card = Find(i, id);
                if (card != null)
                    return card;
            }
            return null;
        }

        private Card Find(int column, int id)
        {
            foreach (Card card in m_Columns[column])
            {
                if (card.Id == id)
                    return card;
            }
            return null;
        }
    }
}
