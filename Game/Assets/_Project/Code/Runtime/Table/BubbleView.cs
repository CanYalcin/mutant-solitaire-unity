using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A speech bubble with a title and a text that stands on its tail over a button. It is as high as its words need.</summary>
    internal sealed class BubbleView
    {
        private const float k_Margin = 13;
        private const float k_Top = 7;
        private const float k_MinHeight = 58;

        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer m_Tail;
        private readonly TextMeshPro m_Title;
        private readonly TextMeshPro m_Text;
        private readonly float m_Width;

        public BubbleView(Painter painter, string name, float width)
        {
            Transform root = painter.Group(name);
            m_Width = width;
            m_Box = painter.Picture("Box", painter.Art.Bubble, Order.Hint, root);
            m_Box.drawMode = SpriteDrawMode.Sliced;
            m_Tail = painter.Picture("Tail", painter.Art.BubbleTail, Order.Hint + 1, root);
            m_Tail.transform.localRotation = Quaternion.Euler(0, 0, 90);
            m_Title = painter.Lines("Title", 17, Order.HintText, root, TextAlignmentOptions.TopLeft, isBold: true);
            m_Text = painter.Lines("Text", 14.5f, Order.HintText, root, TextAlignmentOptions.TopLeft, isBold: false);
            Hide();
        }

        public bool IsVisible => m_Box.enabled;
        public string Title => m_Title.text;

        /// <summary>The place it takes.</summary>
        public Rect Area { get; private set; }

        /// <param name="corner">The lower left corner.</param>
        /// <param name="tail">Where the tail points to along the lower edge.</param>
        public void Show(Vector2 corner, float tail, string title, string text)
        {
            float inner = m_Width - 2 * k_Margin;
            float titleHeight = Painter.Fill(m_Title, title, inner);
            float textHeight = Painter.Fill(m_Text, text, inner);
            Area = new Rect(corner, new Vector2(m_Width, Mathf.Max(k_MinHeight, titleHeight + textHeight + 2 * k_Top)));
            m_Box.size = Area.size;
            m_Box.transform.localPosition = Area.center;
            // the words hang from the middle of their upper edge
            var middle = new Vector2(Area.center.x, Area.yMax - k_Top);
            m_Title.transform.localPosition = middle;
            m_Text.transform.localPosition = middle - new Vector2(0, titleHeight);
            m_Tail.transform.localPosition = new Vector2(tail, corner.y - 5);
            SetVisible(true);
        }

        public void Hide() => SetVisible(false);

        private void SetVisible(bool isVisible)
        {
            m_Box.enabled = m_Tail.enabled = isVisible;
            m_Title.enabled = m_Text.enabled = isVisible;
        }
    }
}
