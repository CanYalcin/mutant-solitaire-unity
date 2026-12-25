using System.Text;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The enemy, what it says and what the player knows about its next cards.</summary>
    internal sealed class EnemyView
    {
        private const int k_Laughs = 1;
        private const int k_Cries = 2;

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Picture;
        private readonly BubbleView m_Bubble;
        private readonly SpriteRenderer m_Clock;
        private readonly NumberView m_ClockTurns;
        private readonly TextMeshPro m_Known;
        private readonly SpriteRenderer m_KnownPanel;
        private ShownFight m_Fight;
        private int m_KnownCount;
        private float m_BubbleTop;

        public EnemyView(Painter painter)
        {
            m_Art = painter.Art;
            Transform root = painter.Group("Enemy");
            m_Picture = painter.Picture("Picture", null, Order.Enemy, root);
            m_Bubble = new BubbleView(painter, "Bubble", new TableLayout(0, 1).Bubble.width, isHint: false);
            m_Clock = painter.Picture("Clock", painter.Art.Clock, Order.Icon, root);
            m_ClockTurns = painter.Number("Turns", 20, m_Clock.transform);
            m_ClockTurns.Text.transform.localPosition = new Vector3(11, 0);
            m_KnownPanel = painter.Picture("Known", painter.Art.Pill, Order.Panel, root);
            m_KnownPanel.drawMode = SpriteDrawMode.Sliced;
            m_Known = painter.Text("Known Cards", 12, Order.Text, root, isBold: false);
            m_Known.alignment = TextAlignmentOptions.Left;
            m_Known.lineSpacing = -30;
        }

        internal BubbleView Bubble => m_Bubble;
        internal TextMeshPro Known => m_Known;

        public void Show(ShownFight fight, in TableLayout layout)
        {
            if (fight != m_Fight)
            {
                m_Fight = fight;
                m_KnownCount = 0;
                m_Bubble.Hide();
            }
            int mood = fight.Outcome switch
            {
                Outcome.Won => k_Cries,
                Outcome.Lost => k_Laughs,
                _ => 0
            };
            m_Picture.sprite = m_Art.Enemy(fight.Enemy.Id, mood);
            m_Picture.transform.localPosition = layout.Enemy.center;
            m_Picture.transform.localScale = Vector3.one * (layout.Enemy.height / m_Picture.sprite.bounds.size.y);
            bool isMoved = !Mathf.Approximately(layout.Bubble.yMax, m_BubbleTop);
            m_BubbleTop = layout.Bubble.yMax;
            if (isMoved && m_Bubble.IsVisible)
                Say(m_Bubble.Title, m_Bubble.Text, layout.Bubble);
            Listen(fight.Fight, layout.Bubble);

            bool isCharging = fight.ChargingCard != null;
            m_Clock.enabled = isCharging;
            m_ClockTurns.Show(fight.ChargeTurns, isCharging);
            m_Clock.transform.localPosition = new Vector2(m_Bubble.Area.xMax - 36, m_Bubble.Area.yMin);
            m_Known.enabled = m_KnownPanel.enabled = fight.KnownCount > 0;
            if (isMoved || fight.KnownCount != m_KnownCount)
            {
                m_KnownCount = fight.KnownCount;
                ShowKnown(fight, layout.Known);
            }
        }

        /// <summary>The bubble keeps the last card of the enemy until the next one.</summary>
        private void Listen(Fight fight, Rect area)
        {
            EnemyCard card = null;
            int bonus = 0;
            bool isSkipped = false;
            bool isUseless = false;
            for (int i = 0; i < fight.Events.Count; i++)
            {
                FightEvent happened = fight.Events[i];
                switch (happened.Kind)
                {
                    case FightEventKind.EnemyPlayed:
                    case FightEventKind.ChargeStarted:
                    case FightEventKind.ChargeTicked:
                    case FightEventKind.ChargeReleased:
                        card = happened.EnemyCard;
                        bonus = happened.Amount;
                        break;
                    case FightEventKind.EnemySkipped:
                        isSkipped = true;
                        break;
                    case FightEventKind.NothingHappened:
                    case FightEventKind.GuardUsed:
                        isUseless = true;
                        break;
                }
            }
            if (card == null && !isSkipped)
                return;
            string title = isSkipped ? "…" : Texts.Name(card);
            string text = isSkipped ? Texts.Skips : isUseless ? $"{Texts.Effect(card, bonus)}. {Texts.NothingHappens}" : Texts.Effect(card, bonus);
            Say(title, text, area);
        }

        private void Say(string title, string text, Rect area) => m_Bubble.Show(new Vector2(area.xMin, area.yMax), area.yMax - 30, title, text);

        private void ShowKnown(ShownFight fight, Rect area)
        {
            var lines = new StringBuilder(Texts.Next);
            for (int i = 0; i < fight.KnownCount; i++)
                lines.Append(i == 0 ? ": " : "\n").Append(Texts.Name(fight.KnownCard(i)));
            m_Known.text = lines.ToString();
            m_Known.rectTransform.sizeDelta = new Vector2(area.width - 14, area.height);
            m_Known.transform.localPosition = area.center;
            m_KnownPanel.size = area.size;
            m_KnownPanel.transform.localPosition = area.center;
        }
    }
}
