using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Something in a menu that does something when it is tapped.</summary>
    internal abstract class Tappable
    {
        private const float k_PressedSize = .93f;

        private Pulse m_Pulse;
        private float m_Size = 1;
        private bool m_IsPressed;

        /// <param name="tapped">Nothing for something that is only looked at.</param>
        protected Tappable(Painter painter, string name, Action tapped)
        {
            Root = painter.Group(name);
            Tapped = tapped;
        }

        public Action Tapped { get; }

        /// <summary>For the second of two quick taps, which does nothing without it.</summary>
        public Action DoubleTapped { get; set; }

        /// <summary>When it is tapped. Nothing for something that decides itself.</summary>
        public Sound? Sound { get; set; } = Runtime.Sound.Button;

        public Rect Area { get; protected set; }

        public virtual bool CanTap => IsShown && Tapped != null;

        public bool IsShown
        {
            get => Root.gameObject.activeSelf;
            set => Root.gameObject.SetActive(value);
        }

        public bool IsPressed
        {
            set
            {
                m_IsPressed = value;
                Scale();
            }
        }

        protected Transform Root { get; }

        /// <summary>Grows for a moment to be noticed.</summary>
        public void Hop() => m_Pulse.Start();

        public void Tick(float seconds)
        {
            if (!m_Pulse.IsRunning)
                return;
            m_Pulse.Tick(seconds);
            Scale();
        }

        protected void Put(Rect area, float size = 1)
        {
            Area = area;
            Root.localPosition = area.center;
            m_Size = size;
            Scale();
        }

        private void Scale() => Root.localScale = Vector3.one * (m_Size * m_Pulse.Scale * (m_IsPressed ? k_PressedSize : 1));
    }
}
