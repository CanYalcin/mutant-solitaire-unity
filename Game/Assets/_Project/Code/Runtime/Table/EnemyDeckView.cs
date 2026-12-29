using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The deck of the enemy. The cards the player knows lie in front of the closed ones, the next one first, like in a column.</summary>
    internal sealed class EnemyDeckView
    {
        private const float k_MoveTime = .3f;
        private const float k_SymbolSize = .76f;
        private static readonly Color s_Waiting = new Color(.82f, .82f, .82f);

        private readonly ArtSet m_Art;
        private readonly Transform m_Root;
        private readonly SpriteRenderer[] m_Closed = new SpriteRenderer[TableLayout.ClosedCards];
        private readonly SpriteRenderer[] m_Known = new SpriteRenderer[TableLayout.KnownCards]; // their pictures
        private readonly SpriteRenderer[] m_Fronts = new SpriteRenderer[TableLayout.KnownCards];
        private ShownFight m_Fight;
        private int m_Count;
        private float m_Way; // that the cards still have to move up
        private float m_MoveLeft;

        public EnemyDeckView(Painter painter)
        {
            m_Art = painter.Art;
            m_Root = painter.Group("EnemyDeck");
            int order = Order.Panel;
            for (int i = m_Closed.Length - 1; i >= 0; i--)
                m_Closed[i] = painter.Picture("Closed", m_Art.ActionBack, order++, m_Root);
            for (int i = m_Known.Length - 1; i >= 0; i--)
            {
                m_Fronts[i] = painter.Picture("Front", m_Art.ActionFront, order++, m_Root);
                m_Known[i] = painter.Picture("Known", null, order++, m_Root);
                m_Fronts[i].color = m_Known[i].color = i == 0 ? Color.white : s_Waiting;
            }
        }

        internal IReadOnlyList<SpriteRenderer> Known => m_Known;

        public void Show(ShownFight fight, in TableLayout layout)
        {
            int count = fight.KnownCount;
            if (fight == m_Fight && count < m_Count)
            {
                m_Way = layout.Closed(m_Count, 0).y - layout.Closed(count, 0).y;
                m_MoveLeft = k_MoveTime;
            }
            else if (fight != m_Fight || count > m_Count)
                m_MoveLeft = 0;
            m_Fight = fight;
            m_Count = count;
            for (int i = 0; i < m_Closed.Length; i++)
                Put(m_Closed[i].transform, layout.Closed(count, i), 1);
            for (int i = 0; i < m_Known.Length; i++)
            {
                bool isKnown = i < count;
                m_Fronts[i].enabled = m_Known[i].enabled = isKnown;
                if (!isKnown)
                    continue;
                Rect place = layout.Known(i);
                m_Known[i].sprite = m_Art.Action(fight.KnownCard(i));
                Put(m_Fronts[i].transform, place, 1);
                Put(m_Known[i].transform, place, k_SymbolSize);
            }
            Move();
        }

        public void Tick(float seconds)
        {
            m_MoveLeft = Mathf.Max(0, m_MoveLeft - seconds);
            Move();
        }

        private void Move() => m_Root.localPosition = new Vector2(0, m_Way * Mathf.SmoothStep(0, 1, m_MoveLeft / k_MoveTime));

        private static void Put(Transform picture, Rect place, float size)
        {
            picture.localPosition = place.center;
            picture.localScale = Vector3.one * (place.width / TableLayout.CardWidth * size);
        }
    }
}
