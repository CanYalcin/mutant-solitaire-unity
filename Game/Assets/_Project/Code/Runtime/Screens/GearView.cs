using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The way to the settings. It has no outline, so that it does not call the eye away from the game.</summary>
    internal sealed class GearView : Tappable
    {
        private readonly SpriteRenderer m_Panel;

        public GearView(Painter painter, Action tapped) : base(painter, "Settings", tapped)
        {
            m_Panel = painter.Box("Panel", painter.Art.Pill, Order.Panel, Root);
            painter.Picture("Gear", painter.Art.Gear, Order.Icon, Root);
        }

        public void Place(in TableLayout layout)
        {
            m_Panel.size = layout.Settings.size;
            Put(layout.Settings);
        }
    }
}
