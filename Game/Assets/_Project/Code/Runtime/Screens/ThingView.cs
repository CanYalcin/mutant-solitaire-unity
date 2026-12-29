using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A place for a skill or an item. Only a full one can be tapped.</summary>
    internal sealed class ThingView : Tappable
    {
        private const float k_ItemHeight = 52;
        private const float k_FrameWidth = 4;
        private static readonly Color s_TooExpensive = new Color(.62f, .62f, .62f);

        private readonly ArtSet m_Art;
        private readonly SkillPicture m_Skill;
        private readonly SpriteRenderer m_Item;
        private readonly SpriteRenderer m_Frame;

        public ThingView(Painter painter, string name, bool isSkill, Action tapped) : base(painter, name, tapped)
        {
            m_Art = painter.Art;
            if (isSkill)
                m_Skill = new SkillPicture(painter, Root);
            else
                m_Item = painter.Picture("Item", null, Order.Panel, Root);
            m_Frame = painter.Box("Frame", m_Art.Picked, Order.Mark, Root);
        }

        public Thing? Thing { get; private set; }
        public override bool CanTap => base.CanTap && Thing.HasValue;

        /// <summary>The frame says: this one is meant.</summary>
        public bool IsMarked => m_Frame.enabled;

        /// <param name="thing">Nothing for an empty slot.</param>
        /// <param name="below">What belongs to it under the picture and can be tapped too.</param>
        public void Show(Thing? thing, Rect area, bool isMarked, bool isTooExpensive = false, float below = 0)
        {
            IsShown = true;
            Thing = thing;
            float height = m_Skill != null ? SkillPicture.Height : k_ItemHeight;
            Put(area, area.height / height);
            Area = Rect.MinMaxRect(area.xMin, area.yMin - below, area.xMax, area.yMax);
            m_Frame.enabled = isMarked;
            m_Frame.size = new Vector2(k_ItemHeight + 2 * k_FrameWidth, height + 2 * k_FrameWidth);
            Color color = isTooExpensive ? s_TooExpensive : Color.white;
            if (m_Skill == null)
            {
                m_Item.sprite = thing.HasValue ? m_Art.Item(thing.Value.Item) : m_Art.ItemEmpty;
                m_Item.color = color;
            }
            else if (thing.HasValue)
            {
                m_Skill.Show(thing.Value.Skill, color);
            }
            else
            {
                m_Skill.ShowEmpty();
            }
        }
    }
}
