using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The enemy with its deck and the card it has played last.</summary>
    internal sealed class EnemyView
    {
        /// <summary>A mood, see <see cref="ArtSet.Enemy"/>.</summary>
        public const int Laughs = 1;

        /// <summary>A mood, see <see cref="ArtSet.Enemy"/>.</summary>
        public const int Cries = 2;

        private const float k_LeanTime = .3f;
        private const float k_LeanAngle = -9;
        private const float k_Swell = .04f; // while it charges
        private const float k_LastSwell = .065f; // on its last turn
        private const float k_SwellSpeed = .3f;
        private const float k_Tremble = 1.3f;
        private const float k_HopTime = .6f;
        private const float k_HopHeight = 12;

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Picture;
        private readonly List<FightEvent> m_Heard = new List<FightEvent>(); // what the open card tells
        private ShownFight m_Fight;
        private Vector2 m_Feet;
        private float m_Height;
        private float m_Swollen;
        private float m_Lean;
        private float m_Trembling;
        private float m_Hop;
        private Pulse m_Puff;

        public EnemyView(Painter painter)
        {
            m_Art = painter.Art;
            Transform root = painter.Group("Enemy");
            m_Picture = painter.Picture("Picture", null, Order.Enemy, root);
            Deck = new EnemyDeckView(painter);
            Open = new OpenCardView(painter);
        }

        internal EnemyDeckView Deck { get; }
        internal OpenCardView Open { get; }

        public void Show(ShownFight fight, in TableLayout layout)
        {
            if (fight != m_Fight)
            {
                m_Fight = fight;
                m_Swollen = m_Lean = m_Hop = 0;
                m_Heard.Clear();
                Open.Hide();
            }
            int mood = fight.Outcome switch
            {
                Outcome.Won => Cries,
                Outcome.Lost => Laughs,
                _ => 0
            };
            m_Picture.sprite = m_Art.Enemy(fight.Enemy.Id, mood);
            m_Feet = new Vector2(layout.Enemy.center.x, layout.Enemy.yMin);
            m_Height = layout.Enemy.height;
            Stand();
            Deck.Show(fight, layout);
            Open.ShowClock(fight.ChargeTurns, fight.ChargingCard != null && Open.IsVisible);
            Open.Place(layout);
        }

        /// <summary>The last card of the enemy stays open until the next one.</summary>
        public void Hear(in FightEvent happened)
        {
            Tell(happened);
            switch (happened.Kind)
            {
                case FightEventKind.EnemyPlayed:
                    Open.Turn(IsKnown(happened.EnemyCard));
                    m_Lean = k_LeanTime;
                    break;
                case FightEventKind.ChargeReleased:
                    Open.Pop();
                    m_Lean = k_LeanTime;
                    break;
                case FightEventKind.NextHitStronger:
                    m_Puff.Start();
                    break;
                case FightEventKind.ChargeStarted:
                case FightEventKind.ChargeTicked:
                case FightEventKind.ChargeDelayed:
                    Open.PopClock();
                    break;
                case FightEventKind.FightLost:
                    m_Hop = k_HopTime;
                    break;
                case FightEventKind.EnemySkipped:
                    Open.Pop();
                    break;
            }
        }

        /// <summary>Lays the same card open as the view before, and what it had not shown yet of the last command.</summary>
        public void TakeOver(EnemyView before)
        {
            foreach (FightEvent happened in before.m_Heard)
                Tell(happened);
            foreach (FightEvent happened in m_Fight.Fight.Events)
                Tell(happened);
        }

        public void Tick(float seconds)
        {
            Deck.Tick(seconds);
            Open.Tick(seconds);
            m_Puff.Tick(seconds);
            m_Lean = Mathf.Max(0, m_Lean - seconds);
            int turns = m_Fight.ChargingCard == null ? 0 : m_Fight.ChargeTurns;
            m_Swollen = Mathf.MoveTowards(m_Swollen, turns == 0 ? 0 : turns == 1 ? k_LastSwell : k_Swell, k_SwellSpeed * seconds);
            m_Hop = Mathf.Max(0, m_Hop - seconds);
            m_Trembling = turns == 1 || m_Fight.Outcome == Outcome.Won ? m_Trembling + seconds : 0; // it sobs
            Stand();
        }

        /// <summary>It moves around its feet.</summary>
        private void Stand()
        {
            float size = (1 + m_Swollen) * m_Puff.Scale;
            Quaternion turn = Quaternion.Euler(0, 0, k_LeanAngle * Mathf.Sin(Mathf.PI * m_Lean / k_LeanTime));
            Transform picture = m_Picture.transform;
            picture.localPosition = m_Feet + new Vector2(k_Tremble * Mathf.Sin(m_Trembling * 55), k_HopHeight * Mathf.Abs(Mathf.Sin(2 * Mathf.PI * m_Hop / k_HopTime))) + (Vector2)(turn * new Vector3(0, m_Height / 2 * size));
            picture.localRotation = turn;
            picture.localScale = Vector3.one * (m_Height / m_Picture.sprite.bounds.size.y * size);
        }

        /// <summary>A second lock goes back into the deck, so the card that comes instead can be a new one.</summary>
        private bool IsKnown(EnemyCard card)
        {
            for (int i = 0; i < m_Fight.KnownCount; i++)
            {
                if (m_Fight.KnownCard(i) == card)
                    return true;
            }
            return false;
        }

        /// <summary>Changes the words of the open card.</summary>
        private void Tell(in FightEvent happened)
        {
            switch (happened.Kind)
            {
                case FightEventKind.EnemyPlayed:
                case FightEventKind.ChargeReleased:
                case FightEventKind.ChargeTicked:
                    m_Heard.Clear();
                    Open.Show(m_Art.Action(happened.EnemyCard), Texts.Name(happened.EnemyCard), Texts.Effect(happened.EnemyCard, happened.Amount));
                    break;
                case FightEventKind.EnemySkipped:
                    m_Heard.Clear();
                    Open.Show(m_Art.Item(ItemId.DoNotDisturbSign), "…", Texts.Skips); // nothing else makes it skip
                    break;
                case FightEventKind.NothingHappened:
                case FightEventKind.GuardUsed:
                    Open.Show(Open.Picture.sprite, Open.Title, $"{Open.Text}. {Texts.NothingHappens}");
                    break;
                default:
                    return;
            }
            m_Heard.Add(happened);
        }
    }
}
