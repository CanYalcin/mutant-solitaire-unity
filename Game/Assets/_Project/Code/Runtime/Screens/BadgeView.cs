using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A small tilted label on the corner of something.</summary>
    internal sealed class BadgeView
    {
        private const float k_Side = 7;
        private static readonly Color s_Color = new Color32(0xe4, 0x52, 0x5e, 0xff);

        private readonly SpriteRenderer m_Label;

        public BadgeView(Painter painter, string name, string words)
        {
            m_Label = painter.Box(name, painter.Art.Tag, Order.Mark);
            m_Label.color = s_Color;
            TextMeshPro text = painter.Text("Text", 13, Order.Text, m_Label.transform);
            text.color = Color.white;
            text.text = words;
            m_Label.size = new Vector2(text.GetPreferredValues(words).x + 2 * k_Side, 23);
            m_Label.transform.localRotation = Quaternion.Euler(0, 0, -7);
        }

        public void Show(bool isShown, Vector2 place)
        {
            m_Label.gameObject.SetActive(isShown);
            m_Label.transform.localPosition = place;
        }
    }
}
