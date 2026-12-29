using System;
using System.Collections.Generic;

namespace Game.Core
{
    public enum Outcome
    {
        None,
        Won,
        Lost
    }

    /// <summary>
    /// The rules of one fight. A command checks itself: it either changes the state at once and fills
    /// <see cref="Events"/>, or returns false and changes nothing.
    /// </summary>
    public sealed partial class Fight
    {
        public const int MaxHealth = 10;

        /// <summary>Of each type. Saving up for one big turn would make the hard moments easy.</summary>
        public const int MaxEnergy = 10;

        public const int MaxColumns = 7;
        public const int MaxColumnLength = 9;
        public const int CardsPerCharge = 4;
        public const int MaxCharges = 3;
        public const int SpareRecharge = 3;
        private const int k_WinGold = 10;

        private readonly List<Card>[] m_Columns;
        private readonly int[] m_Energy = new int[4];
        private readonly List<int> m_ClassDeck = new List<int>(Ranks.Count);
        private readonly List<int> m_Picks = new List<int>(MaxColumns);
        private readonly List<FightEvent> m_Events = new List<FightEvent>(64);
        private int m_NextId;
        private bool m_IsSwapOpen; // it can still be taken back

        internal Fight(Run run, EnemyDefinition enemy) : this(run, enemy, new List<Card>[enemy.Columns], null)
        {
        }

        /// <summary>With these cards on the board. Without them the enemy's cards are dealt.</summary>
        internal Fight(Run run, EnemyDefinition enemy, List<Card>[] columns, Card current)
        {
            Run = run;
            Enemy = enemy;
            m_Columns = columns;
            m_Locks = new int[columns.Length];
            m_Keys = new Card[columns.Length];
            if (current == null)
                Deal();
            Current = current ?? NextOfClassDeck();
            Current.IsOpen = true;
            foreach (List<Card> column in m_Columns)
            {
                if (column.Count > 0)
                    column[^1].IsOpen = true;
            }
            if (run.Hero == HeroClass.Rogue)
            {
                Spare = NextOfClassDeck();
                Spare.IsOpen = true;
            }
            foreach (ItemId item in run.Items)
                Use(item);
        }

        public Run Run { get; }
        public EnemyDefinition Enemy { get; }
        public Outcome Outcome { get; private set; }
        public int Health { get; private set; } = MaxHealth;

        public Card Current { get; private set; }

        /// <summary>The second card of the rogue, null for everybody else.</summary>
        public Card Spare { get; private set; }

        /// <summary>Draws until the spare card can be swapped again.</summary>
        public int SpareTurns { get; private set; }

        /// <summary>Cards taken since the last draw.</summary>
        public int Chain { get; private set; }

        /// <summary>The chain that the last draw ended.</summary>
        public int LastChain { get; private set; }

        public int BestChain { get; private set; }

        /// <summary>Stored charges of the element.</summary>
        public int Charges { get; private set; }

        /// <summary>The next card can be taken whatever its rank.</summary>
        public bool NextFitsAnything { get; private set; }

        public int ColumnCount => m_Columns.Length;

        public int CardsLeft
        {
            get
            {
                int count = 0;
                foreach (List<Card> column in m_Columns)
                    count += column.Count;
                return count;
            }
        }

        /// <summary>What the last command did, in order. The next command reuses the list.</summary>
        public IReadOnlyList<FightEvent> Events => m_Events;

        /// <summary>The front card is the last one.</summary>
        public IReadOnlyList<Card> Column(int column) => m_Columns[column];

        public int Energy(CardType type) => m_Energy[(int)type];

        public bool CanTake(int column) =>
            Outcome == Outcome.None && HasCard(column) && m_Locks[column] == 0 &&
            (NextFitsAnything || Ranks.Fits(m_Columns[column][^1].Rank, Current.Rank));

        public bool Take(int column)
        {
            m_Events.Clear();
            if (!CanTake(column))
                return false;
            List<Card> cards = m_Columns[column];
            Current = cards[^1];
            cards.RemoveAt(cards.Count - 1);
            NextFitsAnything = false;
            Chain++;
            if (Chain > BestChain)
                BestChain = Chain;
            Add(new FightEvent(FightEventKind.CardTaken, column, Current.Id, Current.Type, after: Current.Rank));
            KeepSwap();
            GainEnergy(Current.Type, 1);
            OpenFront(column);
            UseKey(Current);
            if (Chain % CardsPerCharge == 0 && Charges < MaxCharges)
            {
                Charges++;
                Add(new FightEvent(FightEventKind.ChargeGained, amount: 1, before: Charges - 1, after: Charges));
            }
            CheckWin();
            return true;
        }

        /// <summary>Takes a card of the class deck. It ends the chain and the enemy acts.</summary>
        public bool Draw()
        {
            m_Events.Clear();
            if (Outcome != Outcome.None)
                return false;
            Add(new FightEvent(FightEventKind.ChainEnded, amount: Chain));
            LastChain = Chain;
            Chain = 0;
            NextFitsAnything = false;
            KeepSwap();
            if (SpareTurns > 0)
            {
                SpareTurns--;
                Add(new FightEvent(SpareTurns > 0 ? FightEventKind.SpareTicked : FightEventKind.SpareReady, id: Spare.Id, after: SpareTurns));
            }
            CountDownBansAndLocks();
            Current = NextOfClassDeck();
            Current.IsOpen = true;
            Add(new FightEvent(FightEventKind.CardDrawn, id: Current.Id, type: Current.Type, after: Current.Rank));
            GainEnergy(Current.Type, 1);
            PlayEnemyTurn();
            return true;
        }

        /// <summary>A second swap takes the first one back, as long as the current card is still the same.</summary>
        public bool SwapSpare()
        {
            m_Events.Clear();
            if (Outcome != Outcome.None || Spare == null || SpareTurns > 0)
                return false;
            (Current, Spare) = (Spare, Current);
            m_IsSwapOpen = !m_IsSwapOpen;
            Add(new FightEvent(FightEventKind.SpareSwapped, id: Current.Id, type: Current.Type, after: Current.Rank));
            return true;
        }

        /// <summary>The swapped card was used or is gone.</summary>
        private void KeepSwap()
        {
            if (!m_IsSwapOpen)
                return;
            m_IsSwapOpen = false;
            SpareTurns = SpareRecharge;
            Add(new FightEvent(FightEventKind.SpareWaits, id: Spare.Id, after: SpareTurns));
        }

        private void Add(FightEvent happened) => m_Events.Add(happened);

        private bool HasCard(int column) => column >= 0 && column < m_Columns.Length && m_Columns[column].Count > 0;

        private void Deal()
        {
            for (int i = 0; i < m_Columns.Length; i++)
            {
                // the first columns take the cards that do not divide evenly
                int count = Enemy.Cards / m_Columns.Length + (i < Enemy.Cards % m_Columns.Length ? 1 : 0);
                m_Columns[i] = new List<Card>(count);
                for (int k = 0; k < count; k++)
                    m_Columns[i].Add(RandomCard());
            }
        }

        private Card RandomCard() => new Card(++m_NextId, Run.Random.Next(Ranks.Count), (CardType)Run.Random.Next(m_Energy.Length));

        private Card NextOfClassDeck()
        {
            if (m_ClassDeck.Count == 0)
            {
                for (int rank = 0; rank < Ranks.Count; rank++)
                    m_ClassDeck.Add(rank);
                Run.Random.Shuffle(m_ClassDeck);
            }
            int next = m_ClassDeck[^1];
            m_ClassDeck.RemoveAt(m_ClassDeck.Count - 1);
            return new Card(++m_NextId, next, Run.HeroType);
        }

        private void OpenFront(int column)
        {
            if (HasCard(column))
                Open(column, m_Columns[column][^1]);
        }

        private void Open(int column, Card card)
        {
            if (card.IsOpen)
                return;
            card.IsOpen = true;
            Add(new FightEvent(FightEventKind.CardOpened, column, card.Id, card.Type, after: card.Rank));
        }

        private void ChangeRank(int column, Card card, int rank)
        {
            int before = card.Rank;
            card.Rank = rank;
            Add(new FightEvent(FightEventKind.CardChanged, column, card.Id, card.Type, before: before, after: rank));
        }

        /// <summary>The columns with an open card that is not locked, in <see cref="m_Picks"/>.</summary>
        private void PickUnlocked()
        {
            m_Picks.Clear();
            for (int i = 0; i < m_Columns.Length; i++)
            {
                if (m_Columns[i].Count > 0 && m_Locks[i] == 0)
                    m_Picks.Add(i);
            }
        }

        internal void GainEnergy(CardType type, int amount)
        {
            int before = m_Energy[(int)type];
            amount = Math.Min(amount, MaxEnergy - before);
            if (amount == 0)
                return;
            m_Energy[(int)type] += amount;
            Add(new FightEvent(FightEventKind.EnergyGained, type: type, amount: amount, before: before, after: before + amount));
        }

        private void CheckWin()
        {
            if (Outcome != Outcome.None)
                return;
            foreach (List<Card> column in m_Columns)
            {
                if (column.Count > 0)
                    return;
            }
            Outcome = Outcome.Won;
            int before = Run.Gold;
            Run.Gold += k_WinGold + BestChain;
            Add(new FightEvent(FightEventKind.FightWon, amount: Run.Gold - before, before: before, after: Run.Gold));
        }
    }
}
