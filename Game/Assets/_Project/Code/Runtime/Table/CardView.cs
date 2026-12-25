using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One card on the table. It glides to its place and can be sent somewhere else at any moment.</summary>
    internal sealed class CardView
    {
        public const float GlideTime = .17f;
        private const float k_ShakeTime = .25f;
        private const float k_ShakeWidth = 4;

        private readonly SpriteRenderer m_Picture;
        private readonly Transform m_Transform;
        private Vector2 m_From;
        private Vector2 m_Position;
        private float m_FromWidth;
        private float m_Width;
        private float m_Glide = GlideTime; // the time since it left
        private float m_Shake;

        public CardView(SpriteRenderer picture)
        {
            m_Picture = picture;
            m_Transform = picture.transform;
        }

        public Card Card { get; private set; }
        public Vector2 Place { get; private set; }
        public float PlaceWidth { get; private set; }

        /// <summary>Where it is now, while it still moves.</summary>
        public Vector2 Position => m_Transform.localPosition;

        public Sprite Sprite => m_Picture.sprite;

        /// <summary>Is or was the card of the player.</summary>
        public bool IsInHand { get; set; }

        /// <summary>Seconds until it disappears, for a card that is no longer in the fight.</summary>
        public float Leaving { get; set; }

        public void Appear(Card card, Vector2 position, float width)
        {
            Card = card;
            IsInHand = false;
            Leaving = 0;
            m_Shake = 0;
            m_Glide = GlideTime;
            Place = m_Position = position;
            PlaceWidth = m_Width = width;
            Draw();
            m_Picture.enabled = true;
        }

        public void Hide()
        {
            Card = null;
            m_Picture.enabled = false;
        }

        public void Show(Sprite sprite, int order)
        {
            m_Picture.sprite = sprite;
            m_Picture.sortingOrder = order;
        }

        public void MoveTo(Vector2 place, float width)
        {
            if (place == Place && width == PlaceWidth)
                return;
            m_From = m_Position;
            m_FromWidth = m_Width;
            m_Glide = 0;
            Place = place;
            PlaceWidth = width;
        }

        public void Shake() => m_Shake = k_ShakeTime;

        public void Tick(float seconds)
        {
            if (m_Glide >= GlideTime && m_Shake <= 0)
                return;
            m_Glide += seconds;
            m_Shake -= seconds;
            float left = 1 - Mathf.Clamp01(m_Glide / GlideTime);
            float way = 1 - left * left;
            m_Position = m_Glide >= GlideTime ? Place : Vector2.Lerp(m_From, Place, way);
            m_Width = m_Glide >= GlideTime ? PlaceWidth : Mathf.Lerp(m_FromWidth, PlaceWidth, way);
            Draw();
        }

        private void Draw()
        {
            float shake = m_Shake > 0 ? Mathf.Sin(m_Shake * 50) * k_ShakeWidth * m_Shake / k_ShakeTime : 0;
            m_Transform.localPosition = new Vector3(m_Position.x + shake, m_Position.y);
            m_Transform.localScale = Vector3.one * (m_Width / TableLayout.CardWidth);
        }
    }
}
