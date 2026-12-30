using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// The cards of a fight. It does not explain what happened: every card has one correct place and glides there.
    /// </summary>
    internal sealed class TableView
    {
        private const float k_LockOffset = -11; // both lie on the symbol, under the number
        private const float k_KeyOffset = -13.5f;
        private const float k_TouchMargin = 12;
        private const float k_TapeTime = .16f;
        private const float k_SwapBow = 26;

        private readonly Painter m_Painter;
        private readonly Transform m_Root;
        private readonly List<CardView> m_Views = new List<CardView>(64);
        private readonly Stack<CardView> m_Free = new Stack<CardView>(64);
        private readonly Rect[] m_Areas = new Rect[Fight.MaxColumns];
        private readonly CardView[] m_Fronts = new CardView[Fight.MaxColumns];
        private readonly CardView[] m_KeyCards = new CardView[Fight.MaxColumns];
        private readonly SpriteRenderer[] m_Locks = new SpriteRenderer[Fight.MaxColumns];
        private readonly float[] m_LockAges = new float[Fight.MaxColumns];
        private readonly NumberView[] m_LockTurns = new NumberView[Fight.MaxColumns];
        private readonly SpriteRenderer[] m_Keys = new SpriteRenderer[Fight.MaxColumns];
        private readonly SpriteRenderer[] m_Targets = new SpriteRenderer[Fight.MaxColumns];
        private readonly SpriteRenderer[] m_Deck = new SpriteRenderer[2];
        private readonly SpriteRenderer m_SpareClock;
        private readonly NumberView m_SpareTurns;
        private ShownFight m_Fight;

        public TableView(Painter painter)
        {
            m_Painter = painter;
            m_Root = painter.Group("Cards");
            for (int i = 0; i < Fight.MaxColumns; i++)
            {
                m_Locks[i] = painter.Picture("Lock", painter.Art.Lock, Order.CardMark, m_Root);
                m_LockTurns[i] = painter.Number("Lock Turns", 12.7f, m_Locks[i].transform);
                m_Keys[i] = painter.Picture("Key", painter.Art.Key, Order.CardMark, m_Root);
                m_Targets[i] = painter.Picture("Target", painter.Art.Target, Order.CardMark, m_Root);
            }
            for (int i = 0; i < m_Deck.Length; i++)
                m_Deck[i] = painter.Picture("Deck", null, Order.Card + i, m_Root);
            m_SpareClock = painter.Picture("Spare Clock", painter.Art.Clock, Order.CardMark, m_Root);
            m_SpareTurns = painter.Number("Turns", 24, m_SpareClock.transform);
            m_SpareTurns.Text.transform.localPosition = new Vector3(11, 0);
        }

        internal IReadOnlyList<CardView> Views => m_Views;

        /// <summary>How destroyed cards end.</summary>
        public bool IsMelting { get; set; }

        /// <param name="aimed">The skill that waits for a column.</param>
        public void Show(ShownFight fight, in TableLayout layout, SkillId? aimed)
        {
            bool isNew = fight != m_Fight;
            m_Fight = fight;
            if (isNew)
            {
                for (int i = m_Views.Count - 1; i >= 0; i--)
                    Remove(i);
            }
            // whatever nobody claims below has left the fight
            foreach (CardView view in m_Views)
            {
                if (view.Leaving <= 0)
                    view.Leaving = -1;
            }
            for (int i = 0; i < Fight.MaxColumns; i++)
            {
                m_Fronts[i] = null;
                if (i < fight.ColumnCount)
                    ShowColumn(i, layout, isNew);
                bool isLocked = m_Fronts[i] != null && fight.LockedFor(i) > 0;
                if (!isLocked || isNew)
                    m_LockAges[i] = isNew ? k_TapeTime : 0;
                m_Locks[i].enabled = isLocked;
                m_LockTurns[i].Show(isLocked ? fight.LockedFor(i) : 0, isLocked);
                m_Targets[i].enabled = aimed.HasValue && i < fight.ColumnCount && fight.Fight.CanTarget(aimed.Value, i);
            }
            Rect deck = layout.Deck;
            ShowInHand(fight.Current, layout.Current, Order.Hand, isNew ? layout.Current : deck, k_SwapBow);
            if (fight.Spare != null)
                ShowInHand(fight.Spare, layout.Spare, Order.Hand, layout.Spare, -k_SwapBow);
            m_SpareTurns.Show(fight.SpareTurns, fight.SpareTurns > 0);
            m_SpareClock.enabled = fight.SpareTurns > 0;
            Vector2 clock = m_SpareClock.sprite.bounds.size;
            float clockSize = layout.Spare.width / clock.x; // as wide as its card
            m_SpareClock.transform.localScale = Vector3.one * clockSize;
            m_SpareClock.transform.localPosition = new Vector2(layout.Spare.center.x, layout.Current.yMin + clock.y * clockSize / 2);
            for (int i = 0; i < Fight.MaxColumns; i++)
            {
                Card key = i < fight.ColumnCount ? fight.KeyOf(i) : null;
                m_KeyCards[i] = key == null ? null : Find(key);
                m_Keys[i].enabled = key != null;
            }
            for (int i = 0; i < m_Deck.Length; i++)
            {
                m_Deck[i].sprite = m_Painter.Art.HeroBack(fight.Run.Hero);
                m_Deck[i].transform.localPosition = deck.center + (i == 0 ? new Vector2(3, -4) : Vector2.zero);
                m_Deck[i].transform.localScale = Vector3.one * (deck.width / TableLayout.CardWidth);
            }
            for (int i = m_Views.Count - 1; i >= 0; i--)
            {
                CardView view = m_Views[i];
                if (view.Leaving == 0)
                    continue;
                if (view.Leaving < 0 && view.IsInHand)
                    view.Leaving = CardView.GlideTime;
                else if (view.Leaving < 0)
                    view.Die(IsMelting);
                view.Show(view.Sprite, Order.OldHand);
            }
            PlaceMarks();
        }

        /// <summary>The column under this point, also a little below its front card. -1 without one or when it is empty.</summary>
        public int ColumnAt(Vector2 point, in TableLayout layout)
        {
            int column = layout.ColumnAt(point);
            if (column < 0 || m_Fronts[column] == null)
                return -1;
            float bottom = Mathf.Max(m_Areas[column].yMin - k_TouchMargin, layout.Element.yMax);
            return point.y < m_Areas[column].yMax + k_TouchMargin && point.y > bottom ? column : -1;
        }

        /// <summary>The middle of the upper edge of the front card, once it lies still. Without a card where it would be.</summary>
        public Vector2 TopOfFront(int column) => new Vector2(m_Areas[column].center.x, m_Areas[column].yMin + TableLayout.CardHeight);

        /// <summary>Under this column and low enough to leave the ones beside it free.</summary>
        public Vector2 Under(int column)
        {
            float bottom = m_Areas[column].yMin;
            for (int i = Mathf.Max(0, column - 2); i <= Mathf.Min(column + 2, m_Fight.ColumnCount - 1); i++)
                bottom = m_Fronts[i] == null ? bottom : Mathf.Min(bottom, m_Areas[i].yMin);
            return new Vector2(m_Areas[column].center.x, bottom);
        }

        /// <summary>Where the front card is right now.</summary>
        public Vector2 Front(int column) => m_Fronts[column].Position;

        public Vector2 PlaceOf(int cardId)
        {
            foreach (CardView view in m_Views)
            {
                if (view.Card.Id == cardId)
                    return view.Position;
            }
            return Vector2.zero;
        }

        public Vector2 LockPlace(int column) => Front(column) + new Vector2(0, k_LockOffset);

        public Vector2 KeyPlace(int column) => Front(column) + new Vector2(0, k_KeyOffset);

        public void Shake(int column) => m_Fronts[column].Shake();

        public void Shake(Card card) => Find(card).Shake();

        public void Tick(float seconds)
        {
            for (int i = m_Views.Count - 1; i >= 0; i--)
            {
                CardView view = m_Views[i];
                view.Tick(seconds);
                if (view.Leaving > 0 && (view.Leaving -= seconds) <= 0)
                    Remove(i);
            }
            for (int i = 0; i < Fight.MaxColumns; i++)
                m_LockAges[i] += seconds;
            PlaceMarks();
        }

        private void ShowColumn(int column, in TableLayout layout, bool isNew)
        {
            IReadOnlyList<Card> cards = m_Fight.Column(column);
            int open = 0;
            for (int i = 0; i < cards.Count - 1; i++)
            {
                if (cards[i].IsOpen)
                    open++;
            }
            int closed = Mathf.Max(0, cards.Count - 1 - open);
            m_Areas[column] = layout.Column(column, closed, open);
            int openBehind = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                Vector2 place = layout.Card(column, i - openBehind, openBehind, closed, open);
                CardView view = Claim(cards[i], isNew ? place : layout.Enemy.center, TableLayout.CardWidth);
                view.MoveTo(place, TableLayout.CardWidth);
                view.Show(cards[i].IsOpen ? Face(cards[i]) : m_Painter.Art.EnemyBack, Order.Card + i);
                view.IsInHand = false;
                m_Fronts[column] = view;
                if (cards[i].IsOpen)
                    openBehind++;
            }
        }

        /// <param name="bow">For a card that changes its place in the hand.</param>
        private void ShowInHand(Card card, Rect place, int order, Rect start, float bow)
        {
            bool isDrawn = start != place && Find(card) == null;
            CardView view = Claim(card, start.center, start.width);
            if (isDrawn)
                view.Show(m_Painter.Art.HeroBack(m_Fight.Run.Hero), order); // turns over on its way
            view.MoveTo(place.center, place.width, view.IsInHand ? bow : 0);
            view.Show(card == m_Fight.Current && m_Fight.NextFitsAnything ? m_Painter.Art.AnyFace(card.Type) : Face(card), order);
            view.IsInHand = true;
        }

        private Sprite Face(Card card) => m_Painter.Art.Face(card.Type, card.Rank);

        private CardView Find(Card card)
        {
            foreach (CardView view in m_Views)
            {
                if (view.Card == card)
                    return view;
            }
            return null;
        }

        /// <summary>The view of this card. A card that was not here before starts at <paramref name="start"/>.</summary>
        private CardView Claim(Card card, Vector2 start, float width)
        {
            CardView view = Find(card);
            if (view == null)
            {
                view = m_Free.Count > 0 ? m_Free.Pop() : new CardView(m_Painter.Picture("Card", null, 0, m_Root));
                view.Appear(card, start, width);
                m_Views.Add(view);
            }
            view.Leaving = 0;
            return view;
        }

        private void Remove(int index)
        {
            CardView view = m_Views[index];
            view.Hide();
            m_Free.Push(view);
            m_Views.RemoveAt(index);
        }

        /// <summary>Locks, keys and frames travel with their card.</summary>
        private void PlaceMarks()
        {
            for (int i = 0; i < Fight.MaxColumns; i++)
            {
                if (m_Fronts[i] != null)
                {
                    m_Locks[i].transform.localPosition = LockPlace(i);
                    m_Locks[i].transform.localScale = new Vector3(Mathf.Clamp01(m_LockAges[i] / k_TapeTime), 1, 1);
                    m_Targets[i].transform.localPosition = m_Fronts[i].Position;
                }
                if (m_KeyCards[i] != null)
                    m_Keys[i].transform.localPosition = m_KeyCards[i].Position + new Vector2(0, k_KeyOffset);
            }
        }
    }
}
