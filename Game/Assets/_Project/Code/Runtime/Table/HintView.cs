using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The bubble that comes out of a skill while the finger rests on it.</summary>
    internal sealed class HintView
    {
        public const float Width = 236;
        private const float k_Side = Stage.Width / 2 - 8 - Width;
        private const float k_Gap = 13;

        private readonly BubbleView m_Bubble;

        public HintView(Painter painter) => m_Bubble = new BubbleView(painter, "Hint", Width, isHint: true);

        internal BubbleView Bubble => m_Bubble;

        public void Show(Fight fight, in TableLayout layout, int slot)
        {
            Rect skill = layout.Skill(slot);
            SkillId id = fight.Run.Skills[slot];
            float left = Mathf.Clamp(skill.center.x - Width / 2, -Stage.Width / 2 + 8, k_Side);
            m_Bubble.Show(new Vector2(left, skill.yMax + k_Gap), skill.center.x, Texts.Name(id), Texts.Effect(id, fight.Run.AmountOf(id)));
        }

        public void Hide() => m_Bubble.Hide();
    }
}
