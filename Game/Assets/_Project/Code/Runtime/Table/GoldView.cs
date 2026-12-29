using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The gold in the upper right corner.</summary>
    internal sealed class GoldView
    {
        private readonly SpriteRenderer m_Panel;
        private readonly NumberView m_Amount;

        public GoldView(Painter painter, Transform parent = null)
        {
            m_Panel = painter.Box("Gold", painter.Art.Pill, Order.Panel, parent);
            painter.Picture("Coin", painter.Art.Coin, Order.Icon, m_Panel.transform).transform.localPosition = TableLayout.CoinOnGold;
            m_Amount = painter.Number("Amount", 17, m_Panel.transform);
            m_Amount.Text.transform.localPosition = new Vector3(10, 0);
        }

        public void Show(int gold, Rect area)
        {
            m_Panel.size = area.size;
            m_Panel.transform.localPosition = area.center;
            m_Amount.Show(gold);
        }
    }
}
