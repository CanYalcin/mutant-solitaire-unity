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
        private static readonly Color s_Off = new Color(.5f, .5f, .55f);
        private static readonly Color s_Guarded = new Color(.6f, 1, .7f);
        private static readonly Color s_Full = new Color32(0xff, 0xd3, 0x4d, 0xff); // more of it is lost

        private readonly SpriteRenderer m_Heart;
        private readonly NumberView m_Health;
        private readonly SpriteRenderer m_Shield;
        private readonly NumberView m_Armor;
        private readonly SpriteRenderer[] m_EnergyPills = new SpriteRenderer[k_Types];
        private readonly NumberView[] m_Energy = new NumberView[k_Types];
        private readonly Transform m_Element;
        private readonly ElementRing m_Ring;
        private readonly SpriteRenderer m_Badge;
        private readonly NumberView m_Charges;
        private readonly SkillSlot[] m_Skills = new SkillSlot[Run.SkillSlots];
        private readonly SpriteRenderer m_BanPanel;
        private readonly TextMeshPro m_Ban;
        private readonly SpriteRenderer m_AnyBadge;
        private readonly TextMeshPro m_Any;
        private readonly GoldView m_Gold;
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
            ArtSet art = painter.Art;
            Transform root = painter.Group("Player");
            m_Heart = painter.Picture("Heart", art.Heart, Order.Panel, root);
            m_Health = painter.Number("Health", 29, m_Heart.transform);
            m_Health.Text.color = Color.white;
            m_Health.Text.transform.localPosition = new Vector3(0, 2);
            m_Shield = painter.Picture("Shield", art.Shield, Order.Icon, m_Heart.transform);
            m_Shield.transform.localPosition = TableLayout.ShieldOnHeart;
            m_Armor = painter.Number("Armor", 19, m_Shield.transform);
            for (int i = 0; i < k_Types; i++)
            {
                m_EnergyPills[i] = painter.Picture("Energy", art.Pill, Order.Panel, root);
                m_EnergyPills[i].drawMode = SpriteDrawMode.Sliced;
                painter.Picture("Symbol", art.Symbol((CardType)i), Order.Icon, m_EnergyPills[i].transform).transform.localPosition = new Vector3(TableLayout.SymbolOnEnergy, 0);
                m_Energy[i] = painter.Number("Amount", 21, m_EnergyPills[i].transform);
                PlaceOnLine(m_Energy[i].Text, TextAlignmentOptions.BaselineRight, 1);
                TextMeshPro most = painter.Text("Most", 13, Order.Text, m_EnergyPills[i].transform);
                most.text = $"/{Fight.MaxEnergy}";
                PlaceOnLine(most, TextAlignmentOptions.BaselineLeft, 0);
            }

            m_Ring = new ElementRing(painter, root);
            m_Element = m_Ring.Transform;
            m_Badge = painter.Picture("Badge", art.Badge, Order.Mark, m_Element);
            m_Badge.transform.localPosition = new Vector3(22, 20);
            m_Charges = painter.Number("Charges", 17, m_Badge.transform);

            for (int i = 0; i < m_Skills.Length; i++)
                m_Skills[i] = new SkillSlot(painter, root);
            m_BanPanel = painter.Picture("Ban", art.Pill, Order.Mark, root);
            m_BanPanel.drawMode = SpriteDrawMode.Sliced;
            m_BanPanel.size = new Vector2(210, 32);
            m_Ban = painter.Text("Ban Text", 17, Order.HintText, m_BanPanel.transform);

            m_AnyBadge = painter.Picture("Any Card", art.Badge, Order.CardMark, root);
            m_AnyBadge.transform.localScale = Vector3.one * 1.4f;
            m_Any = painter.Text("Question Mark", 17, Order.Text, m_AnyBadge.transform);
            m_Any.text = "?";

            m_Gold = new GoldView(painter, root);
        }

        /// <param name="isSettled">Everything has been shown. Until then the skills do not tell what is coming.</param>
        public void Show(ShownFight fight, in TableLayout layout, SkillId? aimed, bool isSettled)
        {
            m_Fight = fight;
            m_Gold.Show(fight.Gold, layout.Gold);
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
            m_Ring.Show(fight.Run.Element, fight.Charges > 0, fight.Charges == Fight.MaxCharges ? Fight.CardsPerCharge : fight.Chain % Fight.CardsPerCharge);
            m_Badge.enabled = fight.Charges > 0;
            m_Charges.Show(fight.Charges, fight.Charges > 0);

            for (int i = 0; i < m_Skills.Length; i++)
            {
                if (i < fight.Run.Skills.Count)
                    m_Skills[i].Show(layout.Skill(i), fight.Run.Skills[i], isSettled ? fight.Fight.CanCast(fight.Run.Skills[i]) : m_Skills[i].IsReady, fight.Run.Skills[i] == aimed);
                else
                    m_Skills[i].ShowEmpty(layout.Skill(i));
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
        public void SlamBan() => m_BanSlam = MotionSetting.IsReduced ? 0 : k_SlamTime;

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

        /// <summary>The amount ends where its limit begins, so nothing moves when it gets a second digit.</summary>
        private static void PlaceOnLine(TextMeshPro text, TextAlignmentOptions alignment, float pivot)
        {
            text.alignment = alignment;
            text.rectTransform.pivot = new Vector2(pivot, .5f);
            text.transform.localPosition = new Vector3(16, -6.5f);
        }

        private void ShowEnergy()
        {
            for (int i = 0; i < k_Types; i++)
            {
                int energy = Mathf.Max(0, m_Fight.Energy((CardType)i) - m_Flights.EnergyOnItsWay((CardType)i));
                m_Energy[i].Show(energy);
                m_EnergyPills[i].color = energy == Fight.MaxEnergy ? s_Full : Color.white;
            }
        }

        private sealed class SkillSlot
        {
            private readonly SkillPicture m_Picture;
            private Vector2 m_Place;
            private float m_Size;
            private float m_Shake;
            private Pulse m_Pulse;

            public SkillSlot(Painter painter, Transform parent) => m_Picture = new SkillPicture(painter, parent);

            public bool IsReady { get; private set; }

            public void Show(Rect area, SkillId id, bool canCast, bool isAimed)
            {
                IsReady = canCast;
                Put(area, isAimed);
                m_Picture.Show(id, canCast ? Color.white : s_Off);
            }

            public void ShowEmpty(Rect area)
            {
                Put(area, false);
                m_Picture.ShowEmpty();
            }

            public void Shake() => m_Shake = CardView.ShakeTime;

            public void Hop() => m_Pulse.Start();

            public void Tick(float seconds)
            {
                if (m_Shake <= 0 && !m_Pulse.IsRunning)
                    return;
                m_Shake -= seconds;
                m_Pulse.Tick(seconds);
                m_Picture.Transform.localScale = Vector3.one * (m_Size * m_Pulse.Scale);
                m_Picture.Transform.localPosition = m_Place + new Vector2(CardView.ShakeOffset(m_Shake), 0);
            }

            /// <summary>The skill that waits for its target stands out of the row.</summary>
            private void Put(Rect area, bool isAimed)
            {
                m_Place = area.center + new Vector2(0, isAimed ? 7 : 0);
                m_Picture.Transform.localPosition = m_Place;
                m_Size = area.height / SkillPicture.Height;
                m_Picture.Transform.localScale = Vector3.one * (m_Size * m_Pulse.Scale);
            }
        }
    }
}
