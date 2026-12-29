using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A box with a title and a text under it.</summary>
    internal sealed class BoxView
    {
        private const float k_Side = 11;
        private const float k_Top = 7;

        private readonly SpriteRenderer m_Box;
        private readonly TextMeshPro m_Title;
        private readonly TextMeshPro m_Text;
        private readonly bool m_IsCentered;

        /// <param name="isCentered">Or from the upper left corner on.</param>
        public BoxView(Painter painter, string name, float titleSize, float textSize, bool isCentered)
        {
            m_IsCentered = isCentered;
            m_Box = painter.Box(name, painter.Art.Bubble, Order.Panel);
            TextAlignmentOptions alignment = isCentered ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft;
            m_Title = painter.Lines("Title", titleSize, Order.Text, m_Box.transform, alignment, isBold: true);
            m_Text = painter.Lines("Text", textSize, Order.Text, m_Box.transform, alignment, isBold: false);
            m_Title.enabled = m_Text.enabled = true;
        }

        public Transform Transform => m_Box.transform;

        /// <param name="beside">The size of a button in the upper right corner. The words leave room for it.</param>
        /// <param name="bottomSpace">Kept free under the text.</param>
        public void Show(Rect area, string title, string text, Vector2 beside = default, float bottomSpace = 0)
        {
            m_Box.size = area.size;
            m_Box.transform.localPosition = area.center;
            float inner = area.width - 2 * k_Side;
            float titleHeight = Mathf.Max(beside.y, Painter.Fill(m_Title, title, inner - beside.x));
            float textHeight = text == "" ? 0 : Painter.Fill(m_Text, text, inner);
            m_Text.enabled = text != "";
            float room = area.height - titleHeight - textHeight - 2 * k_Top - bottomSpace;
            float top = area.height / 2 - k_Top - (m_IsCentered ? room / 2 : 0);
            m_Title.transform.localPosition = new Vector2(-beside.x / 2, top);
            m_Text.transform.localPosition = new Vector2(0, top - titleHeight);
        }
    }
}
