using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A speech bubble with a title and a text. It is as high as its words need.</summary>
    internal sealed class BubbleView
    {
        private const float k_Margin = 13;
        private const float k_Top = 7;
        private const float k_MinHeight = 58;
        private const float k_PopTime = .16f;

        private readonly Transform m_Root;
        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer m_Tail;
        private readonly TextMeshPro m_Title;
        private readonly TextMeshPro m_Text;
        private readonly float m_Width;
        private readonly bool m_IsHint;
        private float m_Pop;

        /// <param name="isHint">Stands on its tail over a button instead of hanging beside the enemy.</param>
        public BubbleView(Painter painter, string name, float width, bool isHint)
        {
            int order = isHint ? Order.Hint : Order.Panel;
            int textOrder = isHint ? Order.HintText : Order.Text;
            Transform root = m_Root = painter.Group(name);
            m_Width = width;
            m_IsHint = isHint;
            m_Box = painter.Picture("Box", painter.Art.Bubble, order, root);
            m_Box.drawMode = SpriteDrawMode.Sliced;
            m_Tail = painter.Picture("Tail", painter.Art.BubbleTail, order + 1, root);
            m_Title = painter.Text("Title", 17, textOrder, root);
            m_Text = painter.Text("Text", 14.5f, textOrder, root, isBold: false);
            foreach (TextMeshPro text in new[] { m_Title, m_Text })
            {
                text.alignment = TextAlignmentOptions.TopLeft;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.rectTransform.pivot = new Vector2(0, 1);
            }
            // the font has much air between its lines
            m_Title.lineSpacing = -60;
            m_Text.lineSpacing = -25;
            // the first long text costs a late frame, better now than in the first turn of the enemy
            string longest = string.Concat(System.Linq.Enumerable.Repeat("88 ", 40));
            Show(Vector2.zero, 0, longest, longest);
            m_Title.ForceMeshUpdate();
            m_Text.ForceMeshUpdate();
            Hide();
        }

        public bool IsVisible => m_Box.enabled;
        public string Text => m_Text.text;
        public string Title => m_Title.text;

        /// <summary>The place it takes.</summary>
        public Rect Area { get; private set; }

        /// <param name="corner">The upper left corner, for a hint the lower left one.</param>
        /// <param name="tail">Where the tail points to: along the side for the enemy, along the lower edge for a hint.</param>
        /// <param name="room">Stays free under the text.</param>
        public void Show(Vector2 corner, float tail, string title, string text, float room = 0)
        {
            float inner = m_Width - 2 * k_Margin;
            float titleHeight = Fill(m_Title, title, inner);
            float textHeight = Fill(m_Text, text, inner);
            float height = Mathf.Max(k_MinHeight, titleHeight + textHeight + 2 * k_Top + room);
            float top = m_IsHint ? corner.y + height : corner.y;
            Area = new Rect(corner.x, top - height, m_Width, height);
            m_Box.size = Area.size;
            m_Box.transform.localPosition = Area.center;
            m_Title.transform.localPosition = new Vector2(corner.x + k_Margin, top - k_Top);
            m_Text.transform.localPosition = new Vector2(corner.x + k_Margin, top - k_Top - titleHeight);
            m_Tail.transform.localPosition = m_IsHint ? new Vector2(tail, Area.yMin - 5) : new Vector2(Area.xMin - 5, tail);
            m_Tail.transform.localRotation = Quaternion.Euler(0, 0, m_IsHint ? 90 : 0);
            SetVisible(true);
        }

        public void Hide() => SetVisible(false);

        /// <summary>Comes out of its tail.</summary>
        public void Pop() => m_Pop = k_PopTime;

        public void Tick(float seconds)
        {
            if (m_Pop <= 0)
                return;
            m_Pop -= seconds;
            float left = Mathf.Max(0, m_Pop / k_PopTime);
            float size = 1 - .35f * left * left + .05f * Mathf.Sin(Mathf.PI * left);
            m_Root.localScale = new Vector3(size, size, 1);
            m_Root.localPosition = m_Tail.transform.localPosition * (1 - size);
        }

        private static float Fill(TextMeshPro text, string words, float width)
        {
            text.text = words;
            float height = text.GetPreferredValues(words, width, 0).y;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return height;
        }

        private void SetVisible(bool isVisible)
        {
            m_Box.enabled = m_Tail.enabled = isVisible;
            m_Title.enabled = m_Text.enabled = isVisible;
        }
    }
}
