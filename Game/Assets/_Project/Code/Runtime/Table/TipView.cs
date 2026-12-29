using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A small bubble that points at what can be done now. It never takes a tap.</summary>
    internal sealed class TipView
    {
        private const float k_Gap = 13; // the length of the tail
        private const float k_Edge = 8;
        private static readonly Vector2 s_Margin = new Vector2(13, 7);

        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer m_Tail;
        private readonly TextMeshPro m_Text;

        public TipView(Painter painter)
        {
            Transform root = painter.Group("Tip");
            m_Box = painter.Box("Bubble", painter.Art.Bubble, Order.Hint, root);
            m_Tail = painter.Picture("Tail", painter.Art.BubbleTail, Order.Hint + 1, root);
            m_Text = painter.Text("Words", 15, Order.HintText, root);
            m_Text.lineSpacing = -60; // the font has much air between its lines
            Hide();
        }

        /// <summary>What is shown, or nothing.</summary>
        public Tip? Shown { get; private set; }

        /// <summary>The place it takes.</summary>
        public Rect Area { get; private set; }

        /// <param name="target">The tail ends here.</param>
        /// <param name="isUnder">Or over it.</param>
        public void Show(Tip tip, Vector2 target, bool isUnder)
        {
            Shown = tip;
            m_Text.text = Texts.Say(tip);
            Vector2 size = m_Text.GetPreferredValues(m_Text.text) + 2 * s_Margin;
            float side = Stage.Width / 2 - k_Edge - size.x / 2;
            var center = new Vector2(Mathf.Clamp(target.x, -side, side), target.y + (isUnder ? -1 : 1) * (k_Gap + size.y / 2));
            Area = new Rect(center - size / 2, size);
            m_Box.size = size;
            m_Box.transform.localPosition = m_Text.transform.localPosition = center;
            m_Tail.transform.localPosition = new Vector2(target.x, isUnder ? Area.yMax + 5 : Area.yMin - 5);
            m_Tail.transform.localRotation = Quaternion.Euler(0, 0, isUnder ? -90 : 90);
            SetVisible(true);
        }

        public void Hide()
        {
            Shown = null;
            SetVisible(false);
        }

        private void SetVisible(bool isVisible) => m_Box.enabled = m_Tail.enabled = m_Text.enabled = isVisible;
    }
}
