using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The last card of the enemy: its picture, its name and what it does. It is as high as its words need.</summary>
    internal sealed class OpenCardView
    {
        private const float k_Frame = 7; // from the edge to the picture
        private const float k_PictureHeight = 54;
        private const float k_TitleTop = k_Frame + k_PictureHeight + 4;
        private const float k_Side = 9;
        private const float k_Bottom = 8;
        private const float k_MinHeight = 130;
        private const float k_TurnTime = .25f;
        private const float k_Pop = .35f; // the card is large and close to the edge of the screen
        private const float k_ClockSize = .85f;
        private const float k_ClockDrop = 10; // under the lower edge
        private static readonly Color s_Behind = new Color32(0xe6, 0xdb, 0xf8, 0xff);

        private readonly Transform m_Front;
        private readonly SpriteRenderer m_Back;
        private readonly SpriteRenderer m_Box;
        private readonly SpriteRenderer m_Behind;
        private readonly SpriteRenderer m_Picture;
        private readonly SpriteRenderer m_Clock;
        private readonly NumberView m_ClockTurns;
        private readonly TextMeshPro m_Title;
        private readonly TextMeshPro m_Text;
        private Rect m_Deck;
        private float m_TurnLeft;
        private bool m_IsTurnedOver;
        private Pulse m_Pulse;
        private Pulse m_ClockPulse;

        public OpenCardView(Painter painter)
        {
            m_Front = painter.Group("EnemyCard");
            m_Back = painter.Picture("EnemyCardBack", painter.Art.ActionBack, Order.Mark);
            m_Box = painter.Picture("Box", painter.Art.Bubble, Order.Mark, m_Front);
            m_Behind = painter.Picture("Behind", painter.Art.Pill, Order.Mark + 1, m_Front);
            m_Behind.color = s_Behind;
            m_Box.drawMode = m_Behind.drawMode = SpriteDrawMode.Sliced;
            m_Picture = painter.Picture("Picture", null, Order.Mark + 2, m_Front);
            m_Clock = painter.Picture("Clock", painter.Art.Clock, Order.Mark + 3, m_Front);
            m_Clock.transform.localScale = Vector3.one * k_ClockSize;
            m_ClockTurns = painter.Number("Turns", 20, m_Clock.transform);
            m_ClockTurns.Text.transform.localPosition = new Vector3(11, 0);
            m_Title = painter.Lines("Title", 15, Order.Text, m_Front, TextAlignmentOptions.Top, isBold: true);
            m_Text = painter.Lines("Text", 13, Order.Text, m_Front, TextAlignmentOptions.Top, isBold: false);
            Hide();
        }

        public bool IsVisible => m_Box.enabled;
        public string Title => m_Title.text;
        public string Text => m_Text.text;
        public Vector2 ClockPlace => (Vector2)m_Front.localPosition + (Vector2)m_Clock.transform.localPosition;

        /// <summary>The place it takes when it lies still.</summary>
        public Rect Area { get; private set; }

        internal Transform Front => m_Front;
        internal SpriteRenderer Picture => m_Picture;

        public void Show(Sprite picture, string title, string text)
        {
            m_Picture.sprite = picture;
            float inner = TableLayout.EnemyCardWidth - 2 * k_Side;
            float titleHeight = Painter.Fill(m_Title, title, inner);
            float textHeight = Painter.Fill(m_Text, text, inner);
            float height = Mathf.Max(k_MinHeight, k_TitleTop + titleHeight + textHeight + k_Bottom);
            float top = height / 2;
            Area = new Rect(Area.x, Area.yMax - height, TableLayout.EnemyCardWidth, height);
            m_Box.size = Area.size;
            m_Behind.size = new Vector2(TableLayout.EnemyCardWidth - 2 * k_Frame, k_PictureHeight);
            m_Behind.transform.localPosition = m_Picture.transform.localPosition = new Vector2(0, top - k_Frame - k_PictureHeight / 2);
            m_Picture.transform.localScale = Vector3.one * (k_PictureHeight / picture.bounds.size.y);
            m_Title.transform.localPosition = new Vector2(0, top - k_TitleTop);
            m_Text.transform.localPosition = new Vector2(0, top - k_TitleTop - titleHeight);
            m_Clock.transform.localPosition = new Vector2(0, -top - k_ClockDrop);
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
            ShowClock(0, false);
            m_TurnLeft = 0;
            m_Back.enabled = false;
        }

        public void ShowClock(int turns, bool isWaiting)
        {
            m_Clock.enabled = isWaiting;
            m_ClockTurns.Show(turns, isWaiting);
        }

        public void Place(in TableLayout layout)
        {
            m_Deck = layout.Known(0);
            Area = new Rect(layout.EnemyCard.xMin, layout.EnemyCard.yMax - Area.height, TableLayout.EnemyCardWidth, Area.height);
            Move();
        }

        /// <summary>Comes from the deck.</summary>
        /// <param name="isKnown">It already lay there with its front up.</param>
        public void Turn(bool isKnown)
        {
            m_TurnLeft = k_TurnTime;
            m_IsTurnedOver = !isKnown;
            Move();
        }

        public void Pop() => m_Pulse.Start();

        public void PopClock() => m_ClockPulse.Start();

        public void Tick(float seconds)
        {
            m_TurnLeft = Mathf.Max(0, m_TurnLeft - seconds);
            m_Pulse.Tick(seconds);
            m_ClockPulse.Tick(seconds);
            m_Clock.transform.localScale = Vector3.one * (k_ClockSize * m_ClockPulse.Scale);
            Move();
        }

        private void Move()
        {
            float way = 1 - m_TurnLeft / k_TurnTime;
            float side = m_IsTurnedOver ? -Mathf.Cos(Mathf.PI * way) : 1; // -1 is its back, 1 its front
            way = Mathf.SmoothStep(0, 1, way);
            Vector2 place = Vector2.Lerp(m_Deck.center, Area.center, way);
            float width = Mathf.Lerp(m_Deck.width, Area.width, way);
            float size = width / Area.width * (1 + k_Pop * (m_Pulse.Scale - 1));
            m_Front.localPosition = place;
            m_Front.localScale = new Vector3(size * Mathf.Max(0, side), size, 1);
            m_Back.enabled = side < 0;
            float backSize = width / TableLayout.CardWidth;
            m_Back.transform.localPosition = place;
            m_Back.transform.localScale = new Vector3(backSize * Mathf.Max(0, -side), backSize, 1);
        }

        private void SetVisible(bool isVisible)
        {
            m_Box.enabled = m_Behind.enabled = m_Picture.enabled = isVisible;
            m_Title.enabled = m_Text.enabled = isVisible;
        }
    }
}
