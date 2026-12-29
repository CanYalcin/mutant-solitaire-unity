using Game.Core;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The element button: its ring has one part for every card of a charge.</summary>
    internal sealed class ElementRing
    {
        private static readonly Color s_Empty = new Color32(0x6d, 0x61, 0x80, 0xff);
        private static readonly Color s_Full = new Color32(0xff, 0xd3, 0x4d, 0xff);

        private readonly ArtSet m_Art;
        private readonly SpriteRenderer m_Picture;
        private readonly SpriteRenderer[] m_Quarters = new SpriteRenderer[Fight.CardsPerCharge];

        public ElementRing(Painter painter, Transform parent = null)
        {
            m_Art = painter.Art;
            Transform = painter.Picture("Element", m_Art.ElementRing, Order.Panel, parent).transform;
            m_Picture = painter.Picture("Picture", null, Order.Icon, Transform);
            for (int i = 0; i < m_Quarters.Length; i++)
            {
                m_Quarters[i] = painter.Picture("Quarter", m_Art.ElementQuarter, Order.Icon, Transform);
                m_Quarters[i].transform.localRotation = Quaternion.Euler(0, 0, -90 * i);
                m_Quarters[i].transform.localPosition = m_Quarters[i].transform.localRotation * new Vector3(16, 16);
            }
        }

        public Transform Transform { get; }

        public void Show(Element element, bool isCharged, int fullParts)
        {
            m_Picture.sprite = m_Art.Element(element, isCharged);
            for (int i = 0; i < m_Quarters.Length; i++)
                m_Quarters[i].color = i < fullParts ? s_Full : s_Empty;
        }
    }
}
