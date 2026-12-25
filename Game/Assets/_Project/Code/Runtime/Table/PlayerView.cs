using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Health, energy, the element button and the skills.</summary>
    internal sealed class PlayerView
    {
        private const int k_Types = 4;
        private const float k_SlamTime = .14f;
        private static readonly Color s_RingEmpty = new Color32(0x6d, 0x61, 0x80, 0xff);
        private static readonly Color s_RingFull = new Color32(0xff, 0xd3, 0x4d, 0xff);
        private static readonly Color s_Off = new Color(.5f, .5f, .55f);
        private static readonly Color s_Guarded = new Color(.6f, 1, .7f);

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Heart;
        private readonly NumberView m_Health;
        private readonly SpriteRenderer m_Shield;
        private readonly NumberView m_Armor;
        private readonly SpriteRenderer[] m_EnergyPills = new SpriteRenderer[k_Types];
        private readonly NumberView[] m_Energy = new NumberView[k_Types];
        private readonly Transform m_Element;
        private readonly SpriteRenderer m_ElementPicture;
        private readonly SpriteRenderer[] m_Quarters = new SpriteRenderer[Fight.CardsPerCharge];
        private readonly SpriteRenderer m_Badge;
        private readonly NumberView m_Charges;
        private readonly SkillSlot[] m_Skills = new SkillSlot[Run.SkillSlots];
        private readonly SpriteRenderer m_BanPanel;
        private readonly TextMeshPro m_Ban;
        private readonly SpriteRenderer m_AnyBadge;
        private readonly TextMeshPro m_Any;
        private readonly SpriteRenderer m_GoldPanel;
        private readonly NumberView m_Gold;
        private readonly Flights m_Flights;
        private ShownFight m_Fight;
        private Vector2 m_HeartPlace;
        private float m_HeartShake;
        private Pulse m_HeartPulse;
        private Pulse m_ShieldPulse;
        private Pulse m_ElementPulse;
        private int m_BanTurns;
        private float m_BanSlam;

        /// <param name="flights">Energy that still flies does not count yet.</param>
        public PlayerView(Painter painter, Flights flights)
        {
            m_Flights = flights;
            m_Art = painter.Art;
            Transform root = painter.Group("Player");
            m_Heart = painter.Picture("Heart", m_Art.Heart, Order.Panel, root);
            m_Health = painter.Number("Health", 29, m_Heart.transform);
            m_Health.Text.color = Color.white;
            m_Health.Text.transform.localPosition = new Vector3(0, 2);
            m_Shield = painter.Picture("Shield", m_Art.Shield, Order.Icon, m_Heart.transform);
            m_Shield.transform.localPosition = TableLayout.ShieldOnHeart;
            m_Armor = painter.Number("Armor", 19, m_Shield.transform);
            for (int i = 0; i < k_Types; i++)
            {
                m_EnergyPills[i] = painter.Picture("Energy", m_Art.Pill, Order.Panel, root);
                m_EnergyPills[i].drawMode = SpriteDrawMode.Sliced;
                painter.Picture("Symbol", m_Art.Symbol((CardType)i), Order.Icon, m_EnergyPills[i].transform).transform.localPosition = new Vector3(-15, 0);
                m_Energy[i] = painter.Number("Amount", 21, m_EnergyPills[i].transform);
                m_Energy[i].Text.transform.localPosition = new Vector3(13, 0);
            }

            m_Element = painter.Picture("Element", m_Art.ElementRing, Order.Panel, root).transform;
            m_ElementPicture = painter.Picture("Picture", null, Order.Icon, m_Element);
            for (int i = 0; i < m_Quarters.Length; i++)
            {
                m_Quarters[i] = painter.Picture("Quarter", m_Art.ElementQuarter, Order.Icon, m_Element);
                m_Quarters[i].transform.localRotation = Quaternion.Euler(0, 0, -90 * i);
                m_Quarters[i].transform.localPosition = m_Quarters[i].transform.localRotation * new Vector3(16, 16);
            }
            m_Badge = painter.Picture("Badge", m_Art.Badge, Order.Mark, m_Element);
            m_Badge.transform.localPosition = new Vector3(22, 20);
            m_Charges = painter.Number("Charges", 17, m_Badge.transform);

            for (int i = 0; i < m_Skills.Length; i++)
                m_Skills[i] = new SkillSlot(painter, root);
            m_BanPanel = painter.Picture("Ban", m_Art.Pill, Order.Mark, root);
            m_BanPanel.drawMode = SpriteDrawMode.Sliced;
            m_BanPanel.size = new Vector2(210, 32);
            m_Ban = painter.Text("Ban Text", 17, Order.HintText, m_BanPanel.transform);

            m_AnyBadge = painter.Picture("Any Card", m_Art.Badge, Order.CardMark, root);
            m_AnyBadge.transform.localScale = Vector3.one * 1.4f;
            m_Any = painter.Text("Question Mark", 17, Order.Text, m_AnyBadge.transform);
            m_Any.text = "?";

            m_GoldPanel = painter.Picture("Gold", m_Art.Pill, Order.Panel, root);
            m_GoldPanel.drawMode = SpriteDrawMode.Sliced;
            painter.Picture("Coin", m_Art.Coin, Order.Icon, m_GoldPanel.transform).transform.localPosition = TableLayout.CoinOnGold;
            m_Gold = painter.Number("Amount", 17, m_GoldPanel.transform);
            m_Gold.Text.transform.localPosition = new Vector3(10, 0);
        }

        /// <param name="isSettled">Everything has been shown. Until then the skills do not tell what is coming.</param>
        public void Show(ShownFight fight, in TableLayout layout, SkillId? aimed, bool isSettled)
        {
            m_Fight = fight;
            m_GoldPanel.size = layout.Gold.size;
            m_GoldPanel.transform.localPosition = layout.Gold.center;
            m_Gold.Show(fight.Gold);
            m_HeartPlace = layout.Heart.center;
            m_Heart.transform.localPosition = m_HeartPlace;
            m_Health.Show(fight.Health);
            m_Shield.enabled = fight.Armor > 0 || fight.IsGuarded;
            m_Shield.color = fight.IsGuarded ? s_Guarded : Color.white;
            m_Armor.Show(fight.Armor, fight.Armor > 0);
            for (int i = 0; i < k_Types; i++)
            {
                Rect area = layout.Energy(i);
                m_EnergyPills[i].size = area.size;
                m_EnergyPills[i].transform.localPosition = area.center;
            }
            ShowEnergy();

            m_Element.localPosition = layout.Element.center;
            m_ElementPicture.sprite = m_Art.Element(fight.Run.Element, fight.Charges > 0);
            bool isFull = fight.Charges == Fight.MaxCharges;
            for (int i = 0; i < m_Quarters.Length; i++)
                m_Quarters[i].color = isFull || i < fight.Chain % Fight.CardsPerCharge ? s_RingFull : s_RingEmpty;
            m_Badge.enabled = fight.Charges > 0;
            m_Charges.Show(fight.Charges, fight.Charges > 0);

            for (int i = 0; i < m_Skills.Length; i++)
            {
                if (i < fight.Run.Skills.Count)
                    m_Skills[i].Show(m_Art, layout.Skill(i), fight.Run.Skills[i], isSettled ? fight.Fight.CanCast(fight.Run.Skills[i]) : m_Skills[i].IsReady, fight.Run.Skills[i] == aimed);
                else
                    m_Skills[i].ShowEmpty(m_Art, layout.Skill(i));
            }
            m_BanPanel.enabled = m_Ban.enabled = fight.SkillBan > 0;
            m_BanPanel.transform.localPosition = new Vector2(0, layout.Skill(0).center.y);
            if (fight.SkillBan != m_BanTurns)
            {
                m_BanTurns = fight.SkillBan;
                m_Ban.text = Texts.SkillBan(m_BanTurns);
            }
            m_AnyBadge.enabled = m_Any.enabled = fight.NextFitsAnything;
            m_AnyBadge.transform.localPosition = layout.Current.max - new Vector2(4, 4);
        }

        /// <summary>It has got another charge or gives them away.</summary>
        public void HopElement() => m_ElementPulse.Start();

        public void HitHeart()
        {
            m_HeartShake = CardView.ShakeTime;
            m_HeartPulse.Start();
        }

        public void HopHeart() => m_HeartPulse.Start();

        public void HopSkill(int slot) => m_Skills[slot].Hop();

        public void HopShield() => m_ShieldPulse.Start();

        /// <summary>The ban comes down on the skills like a stamp.</summary>
        public void SlamBan() => m_BanSlam = k_SlamTime;

        public void ShakeSkill(int slot) => m_Skills[slot].Shake();

        public void Tick(float seconds)
        {
            foreach (SkillSlot slot in m_Skills)
                slot.Tick(seconds);
            m_HeartShake -= seconds;
            m_HeartPulse.Tick(seconds);
            m_Heart.transform.localPosition = m_HeartPlace + new Vector2(2 * CardView.ShakeOffset(m_HeartShake), 0);
            m_Heart.transform.localScale = Vector3.one * m_HeartPulse.Scale;
            m_ShieldPulse.Tick(seconds);
            m_Shield.transform.localScale = Vector3.one * m_ShieldPulse.Scale;
            m_BanSlam = Mathf.Max(0, m_BanSlam - seconds);
            m_BanPanel.transform.localScale = Vector3.one * (1 + .8f * m_BanSlam / k_SlamTime);
            m_ElementPulse.Tick(seconds);
            m_Element.localScale = Vector3.one * m_ElementPulse.Scale;
            ShowEnergy();
        }

        private void ShowEnergy()
        {
            for (int i = 0; i < k_Types; i++)
                m_Energy[i].Show(Mathf.Max(0, m_Fight.Energy((CardType)i) - m_Flights.EnergyOnItsWay((CardType)i)));
        }

        private sealed class SkillSlot
        {
            private readonly SpriteRenderer m_Frame;
            private readonly SpriteRenderer m_Icon;
            private readonly SpriteRenderer m_Symbol;
            private readonly NumberView m_Cost;
            private Vector2 m_Place;
            private float m_Size;
            private float m_Shake;
            private Pulse m_Pulse;

            public SkillSlot(Painter painter, Transform parent)
            {
                m_Frame = painter.Picture("Skill", null, Order.Panel, parent);
                m_Icon = painter.Picture("Icon", null, Order.Icon, m_Frame.transform);
                m_Icon.transform.localPosition = new Vector3(0, 12);
                m_Icon.transform.localScale = Vector3.one * (33 / 36f);
                m_Symbol = painter.Picture("Symbol", null, Order.Icon, m_Frame.transform);
                m_Symbol.transform.localPosition = new Vector3(10, -20.5f);
                m_Symbol.transform.localScale = Vector3.one * .75f;
                m_Cost = painter.Number("Cost", 16.5f, m_Frame.transform);
                m_Cost.Text.transform.localPosition = new Vector3(-8, -20.5f);
            }

            public bool IsReady { get; private set; }

            public void Show(ArtSet art, Rect area, SkillId id, bool canCast, bool isAimed)
            {
                IsReady = canCast;
                SkillDefinition skill = Skills.Get(id);
                Put(area, isAimed);
                m_Frame.sprite = art.SkillFrame(skill.Type);
                m_Icon.sprite = art.Skill(id);
                m_Symbol.sprite = art.WhiteSymbol(skill.Type);
                m_Cost.Show(skill.Cost);
                Color color = canCast ? Color.white : s_Off;
                m_Frame.color = m_Icon.color = m_Symbol.color = m_Cost.Text.color = color;
                m_Icon.enabled = m_Symbol.enabled = true;
            }

            public void ShowEmpty(ArtSet art, Rect area)
            {
                Put(area, false);
                m_Frame.sprite = art.SkillEmpty;
                m_Frame.color = Color.white;
                m_Icon.enabled = m_Symbol.enabled = m_Cost.Text.enabled = false;
            }

            public void Shake() => m_Shake = CardView.ShakeTime;

            public void Hop() => m_Pulse.Start();

            public void Tick(float seconds)
            {
                if (m_Shake <= 0 && !m_Pulse.IsRunning)
                    return;
                m_Shake -= seconds;
                m_Pulse.Tick(seconds);
                m_Frame.transform.localScale = Vector3.one * (m_Size * m_Pulse.Scale);
                m_Frame.transform.localPosition = m_Place + new Vector2(CardView.ShakeOffset(m_Shake), 0);
            }

            /// <summary>The skill that waits for its target stands out of the row.</summary>
            private void Put(Rect area, bool isAimed)
            {
                m_Place = area.center + new Vector2(0, isAimed ? 7 : 0);
                m_Frame.transform.localPosition = m_Place;
                m_Size = area.height / 68;
                m_Frame.transform.localScale = Vector3.one * (m_Size * m_Pulse.Scale);
            }
        }
    }
}
