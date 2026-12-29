using System;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Something to read, page by page.</summary>
    internal sealed class TextScreen : MenuScreen
    {
        private const float k_Margin = 14;

        private readonly TextMeshPro m_Title;
        private readonly SpriteRenderer m_Box;
        private readonly TextMeshPro m_Text;
        private readonly ButtonView m_Previous;
        private readonly ButtonView m_Next;
        private readonly TextMeshPro m_Number;
        private readonly ButtonView m_Back;
        private int m_Page = 1;

        /// <param name="isCentered">For a few short lines.</param>
        public TextScreen(Painter painter, string title, string words, float size, bool isCentered, Action back) : base(painter)
        {
            m_Title = Title(title);
            m_Box = painter.Box("Paper", painter.Art.Bubble, Order.Panel);
            m_Text = painter.Text("Words", size, Order.Text, m_Box.transform, isBold: false);
            m_Text.textWrappingMode = TextWrappingModes.Normal;
            m_Text.overflowMode = TextOverflowModes.Page;
            m_Text.alignment = isCentered ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            m_Text.lineSpacing = -25; // the font has much air between its lines
            m_Text.text = words;
            m_Previous = Add(new ButtonView(painter, "Previous", ButtonView.Plain, 0, "", () => Turn(-1), painter.Art.Arrow).PictureAt(Vector2.zero, 1, 180));
            m_Next = Add(new ButtonView(painter, "Next", ButtonView.Plain, 0, "", () => Turn(1), painter.Art.Arrow));
            m_Number = painter.Text("Number", 15, Order.Text);
            m_Back = Add(new ButtonView(painter, "Back", ButtonView.Main, 21, Texts.Back, back));
        }

        internal TextMeshPro Text => m_Text;

        protected override void Draw()
        {
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            Rect box = Place(1, 8, 50, 334, 536 + Height - Stage.MinHeight);
            m_Box.size = box.size;
            m_Box.transform.localPosition = box.center;
            m_Text.rectTransform.sizeDelta = box.size - 2 * k_Margin * Vector2.one;
            m_Text.ForceMeshUpdate();
            int count = m_Text.textInfo.pageCount;
            m_Page = Mathf.Clamp(m_Page, 1, count);
            m_Text.pageToDisplay = m_Page;
            m_Previous.Place(Place(0, 8, 602, 52, 60));
            m_Next.Place(Place(0, 124, 602, 52, 60));
            m_Number.transform.localPosition = Place(0, 60, 602, 64, 60).center;
            m_Previous.IsShown = m_Page > 1;
            m_Next.IsShown = m_Page < count;
            m_Number.enabled = count > 1;
            m_Number.text = Texts.PageNumber(m_Page, count);
            m_Back.Place(Place(0, 238, 602, 104, 60));
        }

        private void Turn(int direction)
        {
            m_Page += direction;
            Draw();
        }
    }
}
