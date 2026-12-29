using System;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A box with a word, a picture or both.</summary>
    internal sealed class ButtonView : Tappable
    {
        public static readonly Color Main = new Color32(0xff, 0xb1, 0x3d, 0xff);
        public static readonly Color Good = new Color32(0x59, 0xc0, 0x8d, 0xff);
        public static readonly Color Plain = Color.white;
        public static readonly Color Quiet = new Color32(0xcf, 0xc3, 0xea, 0xff);
        public static readonly Color Off = new Color32(0xa9, 0xa2, 0xb4, 0xff);

        private static readonly Color s_OffPicture = new Color(1, 1, 1, .45f);

        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer m_Picture;
        private readonly TextMeshPro m_Text;

        public ButtonView(Painter painter, string name, Color color, float textSize, string text, Action tapped, Sprite picture = null, int order = Order.Panel)
            : base(painter, name, tapped)
        {
            m_Box = painter.Box("Box", painter.Art.Bubble, order, Root);
            m_Box.color = color;
            m_Picture = painter.Picture("Picture", picture, order + Order.Icon - Order.Panel, Root);
            m_Text = painter.Text("Text", textSize, Order.Text, Root);
            m_Text.text = text;
        }

        public Color Color { set => m_Box.color = value; }

        /// <summary>For something that can be switched on and off.</summary>
        public bool IsOn
        {
            set
            {
                m_Box.color = value ? Plain : Off;
                m_Picture.color = value ? Color.white : s_OffPicture;
            }
        }

        public string Text { set => m_Text.text = value; }

        public void Place(Rect area)
        {
            m_Box.size = area.size;
            Put(area);
        }

        /// <param name="place">From the middle of the button.</param>
        /// <param name="size">1 is as large as it was drawn.</param>
        /// <param name="turn">In degrees.</param>
        public ButtonView PictureAt(Vector2 place, float size = 1, float turn = 0)
        {
            m_Picture.transform.localPosition = place;
            m_Picture.transform.localRotation = Quaternion.Euler(0, 0, turn);
            m_Picture.transform.localScale = Vector3.one * size;
            return this;
        }

        /// <param name="place">From the middle of the button.</param>
        public ButtonView TextAt(Vector2 place)
        {
            m_Text.transform.localPosition = place;
            return this;
        }
    }
}
