using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>One card on the table. It glides to its place and can be sent somewhere else at any moment.</summary>
    internal sealed class CardView
    {
        public const float GlideTime = .17f;
        public const float ShakeTime = .25f;
        private const float k_ShakeWidth = 4;
        private const float k_CalmShakeWidth = 1.5f;
        private const float k_FlipTime = .14f;
        private static readonly Color s_Poisoned = new Color32(0x8f, 0xe0, 0x5a, 0xff);

        private readonly SpriteRenderer m_Picture;
        private readonly Transform m_Transform;
        private Vector2 m_From;
        private Vector2 m_Position;
        private Vector2 m_Place;
        private float m_FromWidth;
        private float m_Width;
        private float m_PlaceWidth;
        private float m_Glide = GlideTime; // the time since it left
        private float m_Shake;
        private Sprite m_Sprite;
        private float m_Flip; // seconds until it lies flat again
        private float m_Bow;
        private float m_Dying; // seconds until it is gone
        private bool m_IsMelting;

        public CardView(SpriteRenderer picture)
        {
            m_Picture = picture;
            m_Transform = picture.transform;
        }

        public Card Card { get; private set; }

        /// <summary>Where it is now, while it still moves.</summary>
        public Vector2 Position => m_Transform.localPosition;

        /// <summary>Its face or back, also while it still turns over.</summary>
        public Sprite Sprite => m_Sprite;

        /// <summary>Is or was the card of the player.</summary>
        public bool IsInHand { get; set; }

        /// <summary>Seconds until it disappears, for a card that is no longer in the fight.</summary>
        public float Leaving { get; set; }

        public void Appear(Card card, Vector2 position, float width)
        {
            Card = card;
            IsInHand = false;
            Leaving = 0;
            m_Shake = m_Flip = m_Dying = 0;
            m_Picture.color = Color.white;
            m_Sprite = null;
            m_Glide = GlideTime;
            m_Place = m_Position = position;
            m_PlaceWidth = m_Width = width;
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
            m_Picture.sortingOrder = order;
            if (sprite == m_Sprite)
                return;
            if (m_Sprite == null)
                m_Picture.sprite = sprite;
            else
                m_Flip = k_FlipTime;
            m_Sprite = sprite;
        }

        /// <param name="bow">So far it leaves the straight way upwards.</param>
        public void MoveTo(Vector2 place, float width, float bow = 0)
        {
            if (place == m_Place && width == m_PlaceWidth)
                return;
            m_From = m_Position;
            m_FromWidth = m_Width;
            m_Glide = 0;
            m_Bow = bow;
            m_Place = place;
            m_PlaceWidth = width;
        }

        public void Shake() => m_Shake = ShakeTime;

        /// <summary>Destroyed: it pops or melts away.</summary>
        public void Die(bool isMelting)
        {
            m_Dying = Leaving = GlideTime;
            m_IsMelting = isMelting;
        }

        public void Tick(float seconds)
        {
            if (m_Glide >= GlideTime && m_Shake <= 0 && m_Flip <= 0 && m_Dying <= 0)
                return;
            m_Glide += seconds;
            m_Shake -= seconds;
            m_Flip -= seconds;
            m_Dying -= seconds;
            if (m_Flip < k_FlipTime / 2)
                m_Picture.sprite = m_Sprite;
            float left = 1 - Mathf.Clamp01(m_Glide / GlideTime);
            float way = 1 - left * left;
            m_Position = m_Glide >= GlideTime ? m_Place : Vector2.Lerp(m_From, m_Place, way) + new Vector2(0, m_Bow * Mathf.Sin(Mathf.PI * way));
            m_Width = m_Glide >= GlideTime ? m_PlaceWidth : Mathf.Lerp(m_FromWidth, m_PlaceWidth, way);
            Draw();
        }

        /// <summary>To the side, for something that has so many seconds of its shake left.</summary>
        public static float ShakeOffset(float left) => left > 0 ? Mathf.Sin(left * 50) * (MotionSetting.IsReduced ? k_CalmShakeWidth : k_ShakeWidth) * left / ShakeTime : 0;

        private void Draw()
        {
            m_Transform.localPosition = new Vector3(m_Position.x + ShakeOffset(m_Shake), m_Position.y);
            float size = m_Width / TableLayout.CardWidth;
            m_Transform.localScale = new Vector3(m_Flip > 0 ? size * Mathf.Abs(1 - 2 * m_Flip / k_FlipTime) : size, size, 1);
            if (m_Dying > 0)
                DrawDying(1 - m_Dying / GlideTime, size);
        }

        private void DrawDying(float part, float size)
        {
            if (m_IsMelting)
            {
                m_Transform.localScale = new Vector3(size * (1 + .25f * part), size * (1 - part), 1);
                m_Transform.localPosition += new Vector3(0, -size * TableLayout.CardHeight / 2 * part);
                m_Picture.color = Color.Lerp(Color.white, s_Poisoned, 3 * part);
            }
            else
            {
                m_Transform.localScale = Vector3.one * (size * (part < .4f ? 1 + .6f * part : 1.24f * (1 - part) / .6f));
                m_Picture.color = new Color(1, 1, 1, Mathf.Min(1, 2 * (1 - part)));
            }
        }
    }
}
