using System;
using System.Collections.Generic;

namespace Game.Core
{
    // The element button, skills and what they are made of.
    public sealed partial class Fight
    {
        // by the number of charges
        private static readonly int[] s_PoisonHits = { 1, 3, 6 };
        private static readonly int[] s_ElectricCards = { 1, 3, 5 };

        /// <summary>The element is no skill: it costs no energy and a skill ban does not stop it.</summary>
        public bool CanUseElement =>
            Outcome == Outcome.None && Charges > 0;

        /// <summary>How many cards the element destroys or changes with so many charges.</summary>
        public static int ElementCards(Element element, int charges) => (element == Element.Poison ? s_PoisonHits : s_ElectricCards)[charges - 1];

        /// <summary>Spends all charges at once. More charges do more.</summary>
        public bool UseElement()
        {
            m_Events.Clear();
            if (!CanUseElement)
                return false;
            int charges = Charges;
            Charges = 0;
            Add(new FightEvent(FightEventKind.ElementUsed, amount: charges, before: charges));
            int cards = ElementCards(Run.Element, charges);
            if (Run.Element == Element.Poison)
                DestroyRandom(cards);
            else
                MakeCardsFollow(cards);
            return true;
        }

        /// <summary>False also when the skill would do nothing.</summary>
        public bool CanCast(SkillId id)
        {
            SkillDefinition skill = Skills.Get(id);
            if (Outcome != Outcome.None || SkillBan > 0 || !Run.Wears(id) || Energy(skill.Type) < skill.Cost)
                return false;
            if (!skill.NeedsTarget)
                return skill.IsUseful == null || skill.IsUseful(this);
            for (int i = 0; i < m_Columns.Length; i++)
            {
                if (CanTarget(id, i))
                    return true;
            }
            return false;
        }

        public bool CanTarget(SkillId id, int column) => HasCard(column) && (m_Locks[column] == 0 || Skills.Get(id).ReachesLocked) && m_Columns[column].Count >= Skills.Get(id).TargetCards;

        public bool Cast(SkillId id, int column = -1)
        {
            m_Events.Clear();
            SkillDefinition skill = Skills.Get(id);
            if (!CanCast(id) || skill.NeedsTarget && !CanTarget(id, column))
                return false;
            m_Energy[(int)skill.Type] -= skill.Cost;
            Add(new FightEvent(FightEventKind.SkillUsed, column, (int)id, skill.Type, skill.Cost, Energy(skill.Type) + skill.Cost, Energy(skill.Type)));
            skill.Effect(this, Run.AmountOf(id), column);
            return true;
        }

        /// <summary>Does nothing without a card there or with a lock on it, so that an effect can be larger than the board.</summary>
        internal void Destroy(int column)
        {
            if (!HasCard(column) || m_Locks[column] > 0)
                return;
            List<Card> cards = m_Columns[column];
            Card card = cards[^1];
            cards.RemoveAt(cards.Count - 1);
            Add(new FightEvent(FightEventKind.CardDestroyed, column, card.Id, card.Type, after: card.Rank));
            OpenFront(column);
            UseKey(card);
            CheckWin();
        }

        internal void DestroyRandom(int times)
        {
            for (int k = 0; k < times && Outcome == Outcome.None; k++)
            {
                PickUnlocked();
                Destroy(m_Picks[Run.Random.Next(m_Picks.Count)]);
            }
        }

        /// <summary>
        /// Each changed card is one away from the one before it, starting at the current card. Cards that only fit the
        /// current card would be useless after the first of them is taken.
        /// </summary>
        internal void MakeCardsFollow(int count)
        {
            PickUnlocked();
            Run.Random.Shuffle(m_Picks);
            int rank = Current.Rank;
            for (int i = 0; i < count && i < m_Picks.Count; i++)
            {
                rank = Ranks.Near(rank, Run.Random);
                ChangeRank(m_Picks[i], m_Columns[m_Picks[i]][^1], rank);
            }
        }

        /// <summary>The same for the first cards of one column, which are opened.</summary>
        internal void MakeColumnFollow(int column, int count)
        {
            List<Card> cards = m_Columns[column];
            int rank = Current.Rank;
            for (int i = 1; i <= count && i <= cards.Count; i++)
            {
                rank = Ranks.Near(rank, Run.Random);
                Open(column, cards[^i]);
                ChangeRank(column, cards[^i], rank);
            }
        }

        /// <summary>The longest that is not locked.</summary>
        internal int LongestColumn()
        {
            PickUnlocked();
            int longest = m_Picks[0];
            foreach (int column in m_Picks)
            {
                if (m_Columns[column].Count > m_Columns[longest].Count)
                    longest = column;
            }
            return longest;
        }

        internal void MoveToBack(int column)
        {
            List<Card> cards = m_Columns[column];
            Card card = cards[^1];
            cards.RemoveAt(cards.Count - 1);
            cards.Insert(0, card);
            card.IsOpen = false;
            Add(new FightEvent(FightEventKind.CardMovedBack, column, card.Id, card.Type, after: card.Rank));
            OpenFront(column);
            for (int i = 0; i < m_Keys.Length; i++)
            {
                if (m_Keys[i] == card)
                    PlaceKey(i, column);
            }
        }

        internal bool HasClosedSecondCard()
        {
            foreach (List<Card> cards in m_Columns)
            {
                if (cards.Count > 1 && !cards[^2].IsOpen)
                    return true;
            }
            return false;
        }

        internal void OpenSecondCards()
        {
            for (int i = 0; i < m_Columns.Length; i++)
            {
                if (m_Columns[i].Count > 1)
                    Open(i, m_Columns[i][^2]);
            }
        }

        internal void Heal(int amount)
        {
            int before = Health;
            Health = Math.Min(MaxHealth, Health + amount);
            if (Health > before)
                Add(new FightEvent(FightEventKind.Healed, amount: Health - before, before: before, after: Health));
        }

        internal void LetNextFit()
        {
            NextFitsAnything = true;
            Add(new FightEvent(FightEventKind.NextFitsAnything));
        }

        internal void DelayCharge(int turns)
        {
            if (ChargingCard == null || Outcome != Outcome.None)
                return;
            ChargeTurns += turns;
            Add(new FightEvent(FightEventKind.ChargeDelayed, amount: turns, before: ChargeTurns - turns, after: ChargeTurns, enemyCard: ChargingCard));
        }

        internal void ShowFuture(int cards)
        {
            FillEnemyDeck(cards);
            m_Known = cards;
            Add(new FightEvent(FightEventKind.FutureShown, amount: cards));
        }

        internal void Guard()
        {
            IsGuarded = true;
            Add(new FightEvent(FightEventKind.GuardGained));
        }

        /// <summary>A new card of the class deck without ending the chain.</summary>
        internal void ReplaceCurrent(bool mustFit)
        {
            Current = NextOfClassDeck();
            Current.IsOpen = true;
            PickUnlocked();
            if (mustFit)
                Current.Rank = Ranks.Near(m_Columns[m_Picks[Run.Random.Next(m_Picks.Count)]][^1].Rank, Run.Random);
            Add(new FightEvent(FightEventKind.CardDrawn, id: Current.Id, type: Current.Type, after: Current.Rank));
            KeepSwap();
        }
    }
}
