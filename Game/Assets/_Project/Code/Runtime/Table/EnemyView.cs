using System.Text;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The enemy, what it says and what the player knows about its next cards.</summary>
    internal sealed class EnemyView
    {
        /// <summary>The hourglass hangs on the lower edge of the bubble, so the text ends above it.</summary>
        public const float ClockRoom = 14;

        private const float k_KnownSize = 12;
        private const float k_LeanTime = .3f;
        private const float k_LeanAngle = -9;
        private const float k_Swell = .04f; // while it charges
        private const float k_LastSwell = .065f; // on its last turn
        private const float k_SwellSpeed = .3f;
        private const float k_Tremble = 1.3f;
        private const float k_HopTime = .6f;
        private const float k_HopHeight = 12;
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
        private bool m_HasClockRoom;
        private Vector2 m_Feet;
        private float m_Height;
        private float m_Swollen;
        private float m_Lean;
        private float m_Trembling;
        private float m_Hop;
        private Pulse m_Puff;
        private Pulse m_ClockPulse;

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
            m_Known = painter.Text("Known Cards", k_KnownSize, Order.Text, root, isBold: false);
            m_Known.alignment = TextAlignmentOptions.Left;
            m_Known.lineSpacing = -30;
            m_Known.enableAutoSizing = true; // some names are long
            m_Known.fontSizeMax = k_KnownSize;
            m_Known.fontSizeMin = 8;
        }

        public Vector2 ClockPlace => m_Clock.transform.localPosition;
        internal BubbleView Bubble => m_Bubble;
        internal TextMeshPro Known => m_Known;

        public void Show(ShownFight fight, in TableLayout layout)
        {
            if (fight != m_Fight)
            {
                m_Fight = fight;
                m_KnownCount = 0;
                m_Swollen = m_Lean = m_Hop = 0;
                m_Bubble.Hide();
            }
            int mood = fight.Outcome switch
            {
                Outcome.Won => k_Cries,
                Outcome.Lost => k_Laughs,
                _ => 0
            };
            m_Picture.sprite = m_Art.Enemy(fight.Enemy.Id, mood);
            m_Feet = new Vector2(layout.Enemy.center.x, layout.Enemy.yMin);
            m_Height = layout.Enemy.height;
            Stand();
            bool isMoved = !Mathf.Approximately(layout.Bubble.yMax, m_BubbleTop);
            m_BubbleTop = layout.Bubble.yMax;
            if (isMoved && m_Bubble.IsVisible)
                Say(m_Bubble.Title, m_Bubble.Text, layout.Bubble, m_HasClockRoom);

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
        public void Hear(in FightEvent happened, in TableLayout layout)
        {
            switch (happened.Kind)
            {
                case FightEventKind.EnemyPlayed:
                case FightEventKind.ChargeReleased:
                    Say(happened, layout.Bubble, isWaiting: false);
                    m_Bubble.Pop();
                    m_Lean = k_LeanTime;
                    break;
                case FightEventKind.ChargeStarted:
                case FightEventKind.ChargeTicked:
                    Say(happened, layout.Bubble, isWaiting: true);
                    m_ClockPulse.Start();
                    break;
                case FightEventKind.NextHitStronger:
                    m_Puff.Start();
                    break;
                case FightEventKind.ChargeDelayed:
                    m_ClockPulse.Start();
                    break;
                case FightEventKind.FightLost:
                    m_Hop = k_HopTime;
                    break;
                case FightEventKind.EnemySkipped:
                    Say("…", Texts.Skips, layout.Bubble);
                    m_Bubble.Pop();
                    break;
                case FightEventKind.NothingHappened:
                case FightEventKind.GuardUsed:
                    Say(m_Bubble.Title, $"{m_Bubble.Text}. {Texts.NothingHappens}", layout.Bubble);
                    break;
            }
        }

        public void Tick(float seconds)
        {
            m_Bubble.Tick(seconds);
            m_ClockPulse.Tick(seconds);
            m_Clock.transform.localScale = Vector3.one * m_ClockPulse.Scale;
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

        private void Say(in FightEvent played, Rect area, bool isWaiting) => Say(Texts.Name(played.EnemyCard), Texts.Effect(played.EnemyCard, played.Amount), area, isWaiting);

        private void Say(string title, string text, Rect area, bool hasClockRoom = false)
        {
            m_HasClockRoom = hasClockRoom;
            m_Bubble.Show(new Vector2(area.xMin, area.yMax), area.yMax - 30, title, text, hasClockRoom ? ClockRoom : 0);
        }

        private void ShowKnown(ShownFight fight, Rect area)
        {
            var lines = new StringBuilder();
            for (int i = 0; i < fight.KnownCount; i++)
                lines.Append(i == 0 ? "" : "\n").Append(i + 1).Append(". ").Append(Texts.Name(fight.KnownCard(i)));
            m_Known.text = lines.ToString();
            m_Known.rectTransform.sizeDelta = new Vector2(area.width - 11, area.height);
            m_Known.transform.localPosition = area.center;
            m_KnownPanel.size = area.size;
            m_KnownPanel.transform.localPosition = area.center;
        }
    }
}
