using System;
using System.Collections.Generic;

namespace Game.Core
{
    public sealed partial class Fight
    {
        /// <summary>A longer chain wakes <see cref="EnemyEffect.DamageAfterLongChain"/>.</summary>
        public const int LongChain = 5;
        private const int k_StrongHit = 4;

        private readonly List<EnemyCard> m_EnemyDeck = new List<EnemyCard>();
        private readonly int[] m_Locks;
        private readonly Card[] m_Keys; // by the column they open
        private int m_Known;
        private int m_SkippedTurns;

        public int Armor { get; private set; }

        /// <summary>The card the enemy waits for, or null.</summary>
        public EnemyCard ChargingCard { get; private set; }

        /// <summary>Draws until <see cref="ChargingCard"/> takes effect.</summary>
        public int ChargeTurns { get; private set; }

        public int NextHitBonus { get; private set; }

        /// <summary>Draws until skills are allowed again.</summary>
        public int SkillBan { get; private set; }

        /// <summary>The next card of the enemy that does no damage has no effect.</summary>
        public bool IsGuarded { get; private set; }

        /// <summary>So many of the enemy's next cards the player has seen.</summary>
        public int KnownCount => m_Known;

        /// <summary>Draws until the lock opens by itself. Until then no card leaves the column, everything else still reaches it.</summary>
        public int LockedFor(int column) => m_Locks[column];

        /// <summary>The front card that opens the locked column when it is taken or destroyed.</summary>
        public Card KeyOf(int column) => m_Keys[column];

        public EnemyCard KnownCard(int index) => index < m_Known ? m_EnemyDeck[index] : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>The whole deck is played before it is shuffled again.</summary>
        internal EnemyCard NextEnemyCard()
        {
            FillEnemyDeck(1);
            if (HasLock)
                PutLocksBack();
            EnemyCard next = m_EnemyDeck[0];
            m_EnemyDeck.RemoveAt(0);
            m_Known = Math.Max(0, m_Known - 1);
            return next;
        }

        /// <summary>Two locks with two keys would be hard to read, so a second lock waits at a random place behind the next card and the known ones.</summary>
        private void PutLocksBack()
        {
            int locks = LocksOnTop();
            if (locks < 0)
            {
                FillEnemyDeck(m_EnemyDeck.Count + 1);
                locks = LocksOnTop();
            }
            for (; locks > 0; locks--)
            {
                EnemyCard card = m_EnemyDeck[0];
                m_EnemyDeck.RemoveAt(0);
                m_Known = Math.Max(0, m_Known - 1);
                int first = Math.Max(locks, m_Known);
                m_EnemyDeck.Insert(first + Run.Random.Next(m_EnemyDeck.Count - first + 1), card);
            }
        }

        /// <summary>-1 when there is no other card.</summary>
        private int LocksOnTop() => m_EnemyDeck.FindIndex(card => card.Effect != EnemyEffect.LockColumn);

        internal void GainArmor(int amount)
        {
            Armor += amount;
            Add(new FightEvent(FightEventKind.ArmorGained, amount: amount, before: Armor - amount, after: Armor));
        }

        /// <summary>Puts freshly shuffled decks under the cards that are left until there are enough.</summary>
        private void FillEnemyDeck(int needed)
        {
            while (m_EnemyDeck.Count < needed)
            {
                var deck = new List<EnemyCard>();
                foreach (EnemyCard card in Enemy.Deck)
                {
                    for (int i = 0; i < card.Copies; i++)
                        deck.Add(card);
                }
                Run.Random.Shuffle(deck);
                m_EnemyDeck.AddRange(deck);
            }
        }

        private void CountDownBansAndLocks()
        {
            if (SkillBan > 0)
            {
                SkillBan--;
                Add(new FightEvent(SkillBan > 0 ? FightEventKind.BanTicked : FightEventKind.SkillsAllowed, after: SkillBan));
            }
            for (int i = 0; i < m_Locks.Length; i++)
            {
                if (m_Locks[i] == 0)
                    continue;
                m_Locks[i]--;
                if (m_Locks[i] == 0)
                    Unlock(i);
                else
                    Add(new FightEvent(FightEventKind.LockTicked, i, after: m_Locks[i]));
            }
        }

        private void PlayEnemyTurn()
        {
            if (m_SkippedTurns > 0)
            {
                m_SkippedTurns--;
                Add(new FightEvent(FightEventKind.EnemySkipped));
                return;
            }
            EnemyCard card = ChargingCard;
            if (card != null)
            {
                ChargeTurns--;
                Add(new FightEvent(ChargeTurns > 0 ? FightEventKind.ChargeTicked : FightEventKind.ChargeReleased, amount: NextHitBonus, before: ChargeTurns + 1, after: ChargeTurns, enemyCard: card));
                if (ChargeTurns > 0)
                    return;
                ChargingCard = null;
                TakeEffect(card);
                return;
            }
            card = NextEnemyCard();
            Add(new FightEvent(FightEventKind.EnemyPlayed, amount: NextHitBonus, after: m_Known, enemyCard: card));
            int wait = WaitOf(card);
            if (wait == 0)
            {
                TakeEffect(card);
                return;
            }
            ChargingCard = card;
            ChargeTurns = wait;
            Add(new FightEvent(FightEventKind.ChargeStarted, amount: NextHitBonus, after: wait, enemyCard: card));
        }

        /// <summary>A strong hit is never a surprise, also when a bonus made it strong.</summary>
        private int WaitOf(EnemyCard card) =>
            card.Damage > 0 && card.Damage + NextHitBonus >= k_StrongHit ? Math.Max(1, card.Wait) : card.Wait;

        private void TakeEffect(EnemyCard card)
        {
            if (IsGuarded && card.Damage == 0)
            {
                IsGuarded = false;
                Add(new FightEvent(FightEventKind.GuardUsed, enemyCard: card));
                return;
            }
            switch (card.Effect)
            {
                case EnemyEffect.Damage:
                    Hurt(card);
                    break;
                case EnemyEffect.DamageAfterLongChain when LastChain > LongChain:
                    Hurt(card);
                    break;
                case EnemyEffect.GoldOrDamage when Run.Gold < card.Amount:
                    Hurt(card);
                    break;
                case EnemyEffect.GoldOrDamage:
                case EnemyEffect.TakeGold when Run.Gold > 0:
                    TakeGold(card.Amount);
                    break;
                case EnemyEffect.BanSkills:
                    SkillBan = card.Amount;
                    Add(new FightEvent(FightEventKind.SkillsBanned, after: SkillBan));
                    break;
                case EnemyEffect.AddCards:
                    AddCards(card.Amount);
                    break;
                case EnemyEffect.TakeEnergy:
                    TakeEnergy(card.Amount);
                    break;
                case EnemyEffect.NextHitStronger:
                    NextHitBonus += card.Amount;
                    Add(new FightEvent(FightEventKind.NextHitStronger, amount: card.Amount, after: NextHitBonus));
                    break;
                case EnemyEffect.LockColumn:
                    LockColumn(card.Amount);
                    break;
                case EnemyEffect.NewNumbers:
                    ChangeAllNumbers();
                    break;
                default:
                    Add(new FightEvent(FightEventKind.NothingHappened));
                    break;
            }
        }

        private void Hurt(EnemyCard card)
        {
            int damage = card.Damage + NextHitBonus;
            NextHitBonus = 0;
            int blocked = Math.Min(Armor, damage);
            if (blocked > 0)
            {
                Armor -= blocked;
                Add(new FightEvent(FightEventKind.Blocked, amount: blocked, before: Armor + blocked, after: Armor));
            }
            damage -= blocked;
            if (damage == 0)
                return;
            int before = Health;
            Health = Math.Max(0, Health - damage);
            Add(new FightEvent(FightEventKind.Hurt, amount: damage, before: before, after: Health));
            if (Health == 0)
            {
                Outcome = Outcome.Lost;
                Add(new FightEvent(FightEventKind.FightLost));
            }
            else if (Run.Hero == HeroClass.Warrior)
            {
                GainEnergy(CardType.Sword, 1);
            }
        }

        private void TakeGold(int amount)
        {
            int before = Run.Gold;
            Run.Gold = Math.Max(0, before - amount);
            Add(new FightEvent(FightEventKind.GoldTaken, amount: before - Run.Gold, before: before, after: Run.Gold));
        }

        private void TakeEnergy(int amount)
        {
            int highest = 0;
            for (int i = 1; i < m_Energy.Length; i++)
            {
                if (m_Energy[i] > m_Energy[highest])
                    highest = i;
            }
            int before = m_Energy[highest];
            m_Energy[highest] = Math.Max(0, before - amount);
            Add(new FightEvent(FightEventKind.EnergyTaken, type: (CardType)highest, amount: before - m_Energy[highest], before: before, after: m_Energy[highest]));
        }

        private void AddCards(int amount)
        {
            for (int k = 0; k < amount; k++)
            {
                m_Picks.Clear();
                for (int i = 0; i < m_Columns.Length; i++)
                {
                    if (m_Columns[i].Count < MaxColumnLength)
                        m_Picks.Add(i);
                }
                if (m_Picks.Count == 0)
                {
                    if (k == 0)
                        Add(new FightEvent(FightEventKind.NothingHappened));
                    return;
                }
                int column = m_Picks[Run.Random.Next(m_Picks.Count)];
                Card card = RandomCard();
                m_Columns[column].Insert(0, card);
                Add(new FightEvent(FightEventKind.CardAdded, column, card.Id, card.Type, after: card.Rank));
                OpenFront(column);
            }
        }

        private bool HasLock => Array.Exists(m_Locks, draws => draws > 0);

        /// <summary>One lock at a time, and not without another column for the key. So there is always a column that is not locked.</summary>
        private void LockColumn(int draws)
        {
            PickUnlocked();
            if (HasLock || m_Picks.Count < 2)
            {
                Add(new FightEvent(FightEventKind.NothingHappened));
                return;
            }
            Run.Random.Shuffle(m_Picks);
            int column = m_Picks[0];
            m_Locks[column] = draws;
            Add(new FightEvent(FightEventKind.ColumnLocked, column, after: draws));
            PlaceKey(column, m_Picks[1]);
        }

        private void PlaceKey(int locked, int column)
        {
            Card card = m_Columns[column][^1];
            m_Keys[locked] = card;
            Add(new FightEvent(FightEventKind.KeyPlaced, column, card.Id, amount: locked));
        }

        private void Unlock(int column)
        {
            m_Locks[column] = 0;
            m_Keys[column] = null;
            Add(new FightEvent(FightEventKind.ColumnUnlocked, column));
        }

        /// <summary>For a card that has just left the board.</summary>
        private void UseKey(Card card)
        {
            for (int i = 0; i < m_Keys.Length; i++)
            {
                if (m_Keys[i] == card)
                    Unlock(i);
            }
        }

        internal void ChangeAllNumbers()
        {
            for (int i = 0; i < m_Columns.Length; i++)
            {
                if (HasCard(i))
                    ChangeRank(i, m_Columns[i][^1], Run.Random.Next(Ranks.Count));
            }
        }
    }
}
