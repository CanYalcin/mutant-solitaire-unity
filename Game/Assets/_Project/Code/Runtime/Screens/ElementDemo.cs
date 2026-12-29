using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A small loop that shows what an element does: the ring fills, a tap, the effect.</summary>
    internal sealed class ElementDemo
    {
        private const float k_StepTime = .42f;
        private const int k_FirstPart = 4; // the hero is looked at first
        private const int k_Tap = k_FirstPart + Fight.CardsPerCharge + 1;
        private const int k_End = k_Tap + 5;
        private const int k_Restart = k_FirstPart - 1;
        private const float k_GoneTime = .25f;
        private const int k_Changing = 1; // the card that the element hits
        private const int k_NewRank = 9; // fits between its neighbours

        private static readonly int[] s_Ranks = { 8, 2, 10, 5 };
        private static readonly CardType[] s_Types = { CardType.Sword, CardType.Potion, CardType.Mask, CardType.Staff };

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer[] m_Cards = new SpriteRenderer[s_Ranks.Length];
        private readonly ElementRing m_Ring;
        private readonly TextMeshPro m_Text;
        private Element m_Element;
        private int m_Step;
        private float m_StepAge;
        private Pulse m_RingPulse;
        private Pulse m_CardPulse;

        public ElementDemo(Painter painter)
        {
            m_Art = painter.Art;
            m_Box = painter.Box("Element Demo", m_Art.Bubble, Order.Panel);
            for (int i = 0; i < m_Cards.Length; i++)
            {
                m_Cards[i] = painter.Picture("Card", null, Order.Card, m_Box.transform);
                m_Cards[i].transform.localPosition = new Vector2(-118 + i * 48, 24);
            }
            m_Ring = new ElementRing(painter, m_Box.transform);
            m_Ring.Transform.localPosition = new Vector2(102, 24);
            foreach (SpriteRenderer part in m_Ring.Transform.GetComponentsInChildren<SpriteRenderer>(true))
                part.sortingOrder += Order.Icon - Order.Panel; // it lies on the box
            m_Text = painter.Lines("Text", 13.5f, Order.Text, m_Box.transform, TextAlignmentOptions.Top, isBold: false);
            m_Text.enabled = true;
        }

        internal int FullParts { get; private set; }
        internal bool IsHit => m_Step >= k_Tap;

        /// <summary>Begins anew for another element.</summary>
        public void Show(Element element, Rect area)
        {
            m_Box.size = area.size;
            m_Box.transform.localPosition = area.center;
            m_Text.transform.localPosition = new Vector2(0, -12);
            if (element == m_Element)
                return;
            m_Element = element;
            Painter.Fill(m_Text, Texts.Effect(element), area.width - 20);
            Begin(0);
        }

        public void Tick(float seconds)
        {
            m_StepAge += seconds;
            m_RingPulse.Tick(seconds);
            m_CardPulse.Tick(seconds);
            if (m_StepAge >= k_StepTime)
                Begin(m_Step + 1 == k_End ? k_Restart : m_Step + 1);
            m_Ring.Transform.localScale = Vector3.one * (.9f * m_RingPulse.Scale);
            bool isGone = IsHit && m_Element == Element.Poison;
            float left = isGone ? m_Step > k_Tap ? 0 : Mathf.Max(0, 1 - m_StepAge / k_GoneTime) : 1;
            m_Cards[k_Changing].transform.localScale = Vector3.one * (left * m_CardPulse.Scale);
        }

        private void Begin(int step)
        {
            m_Step = step;
            m_StepAge = 0;
            FullParts = IsHit ? 0 : Mathf.Clamp(step - k_FirstPart + 1, 0, Fight.CardsPerCharge);
            m_Ring.Show(m_Element, FullParts == Fight.CardsPerCharge, FullParts);
            for (int i = 0; i < m_Cards.Length; i++)
                m_Cards[i].sprite = m_Art.Face(s_Types[i], i == k_Changing && IsHit && m_Element == Element.Electricity ? k_NewRank : s_Ranks[i]);
            if (step == k_Tap)
                m_RingPulse.Start();
            if (step == k_Tap && m_Element == Element.Electricity)
                m_CardPulse.Start();
        }
    }
}
