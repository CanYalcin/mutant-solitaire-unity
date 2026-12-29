using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A skill with its price in energy, or an empty slot for one. It is 52 x 68 large.</summary>
    internal sealed class SkillPicture
    {
        public const float Height = 68;

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Frame;
        private readonly SpriteRenderer m_Icon;
        private readonly SpriteRenderer m_Symbol;
        private readonly NumberView m_Cost;

        public SkillPicture(Painter painter, Transform parent)
        {
            m_Art = painter.Art;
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

        public Transform Transform => m_Frame.transform;

        public void Show(SkillId id, Color color)
        {
            SkillDefinition skill = Skills.Get(id);
            m_Frame.sprite = m_Art.SkillFrame(skill.Type);
            m_Icon.sprite = m_Art.Skill(id);
            m_Symbol.sprite = m_Art.WhiteSymbol(skill.Type);
            m_Cost.Show(skill.Cost);
            m_Frame.color = m_Icon.color = m_Symbol.color = m_Cost.Text.color = color;
            m_Icon.enabled = m_Symbol.enabled = true;
        }

        public void ShowEmpty()
        {
            m_Frame.sprite = m_Art.SkillEmpty;
            m_Frame.color = Color.white;
            m_Icon.enabled = m_Symbol.enabled = m_Cost.Text.enabled = false;
        }
    }
}
