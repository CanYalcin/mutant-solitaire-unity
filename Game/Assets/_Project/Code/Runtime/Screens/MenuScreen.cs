using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>A screen with buttons. They act when the finger goes up, so leaving a button takes the tap back.</summary>
    internal abstract class MenuScreen : IScreen
    {
        private static readonly Color s_Title = new Color32(0xff, 0xfd, 0xf5, 0xff);

        private readonly List<Tappable> m_Tappables = new List<Tappable>();
        private readonly GearView m_Gear;
        private Tappable m_Pressed;
        private Tappable m_LastTapped;
        private float m_SinceTap;
        private bool m_IsSecondTap;
        private float m_Age;

        /// <param name="settings">Nothing for a screen without the way to the settings.</param>
        protected MenuScreen(Painter painter, Feedback feedback, Action settings = null)
        {
            Painter = painter;
            Feedback = feedback;
            if (settings != null)
                m_Gear = Add(new GearView(painter, settings));
            painter.Root.SetActive(false);
        }

        public bool IsShown
        {
            get => Painter.Root.activeSelf;
            set
            {
                Painter.Root.SetActive(value);
                LetGo();
                m_LastTapped = null;
                m_Age = 0;
                if (value)
                    Refresh();
            }
        }

        /// <summary>The second tap of the double tap that led here must not hit anything.</summary>
        protected virtual float DeafTime => FightScreen.DoubleTapTime;

        protected Painter Painter { get; }
        protected Feedback Feedback { get; }
        protected float Height { get; private set; } = Stage.MinHeight;

        /// <summary>For what lies in the upper right corner, where it also lies during a fight.</summary>
        protected TableLayout Corner => new TableLayout(Height, 1);

        protected bool IsDeaf => m_Age < DeafTime;

        public void Resize(float stageHeight)
        {
            Height = stageHeight;
            if (!IsShown)
                return;
            LetGo();
            Refresh();
        }

        public void Refresh()
        {
            m_Gear?.Place(Corner);
            Draw();
        }

        public virtual void Tick(float seconds)
        {
            m_Age += seconds;
            m_SinceTap += seconds;
            for (int i = 0; i < m_Tappables.Count; i++)
                m_Tappables[i].Tick(seconds);
        }

        public virtual void Press(Vector2 point)
        {
            LetGo();
            if (IsDeaf)
                return;
            Tappable pressed = Find(point);
            bool isQuick = pressed == m_LastTapped && m_SinceTap < FightScreen.DoubleTapTime;
            // the second tap would undo the first one where a button now does the opposite, and a third one is never meant
            if (pressed == null || isQuick && (m_IsSecondTap || pressed.DoubleTapped == null))
                return;
            m_IsSecondTap = isQuick;
            m_Pressed = pressed;
            m_Pressed.IsPressed = true;
        }

        public virtual void Move(Vector2 point)
        {
            if (m_Pressed != null && Find(point) != m_Pressed)
                LetGo();
        }

        public virtual void Release(Vector2 point)
        {
            Move(point);
            Tappable pressed = m_Pressed;
            LetGo();
            if (pressed == null)
                return;
            m_LastTapped = pressed;
            m_SinceTap = 0;
            if (m_IsSecondTap)
                pressed.DoubleTapped();
            else
                pressed.Tapped();
            if (pressed.Sound.HasValue)
                Feedback.Play(pressed.Sound.Value); // after it, so that the switch for the sound is heard when it goes on
        }

        /// <summary>Puts everything in its place with its words.</summary>
        protected abstract void Draw();

        /// <summary>What comes last lies on top.</summary>
        protected T Add<T>(T tappable) where T : Tappable
        {
            m_Tappables.Add(tappable);
            return tappable;
        }

        protected void LetGo()
        {
            if (m_Pressed != null)
                m_Pressed.IsPressed = false;
            m_Pressed = null;
        }

        /// <summary>The place on a stage of the least height, from its upper left corner.</summary>
        /// <param name="rise">How much of the additional height of a taller stage lies under it: 1 hangs from the top, 0 stands on the bottom.</param>
        protected Rect Place(float rise, float x, float y, float width, float height) =>
            new Rect(x - Stage.Width / 2, Stage.MinHeight - y - height + rise * (Height - Stage.MinHeight), width, height);

        /// <summary>The place of a button in the row at the bottom. The ball of the thumb touches the corners below and beside it.</summary>
        protected Rect Bar(float x, float width) => Place(0, x, 572, width, 60);

        protected TextMeshPro Title(string words, float size = 27, bool isCentered = false)
        {
            TextMeshPro title = Painter.Text("Title", size, Order.Text);
            title.fontSharedMaterial = Painter.Art.OutlinedFont;
            title.color = s_Title;
            title.text = words;
            title.rectTransform.sizeDelta = new Vector2(Stage.Width, 40);
            if (!isCentered)
                title.alignment = TextAlignmentOptions.Left;
            return title;
        }

        private Tappable Find(Vector2 point)
        {
            Tappable nearest = null;
            float distance = float.MaxValue;
            for (int i = m_Tappables.Count - 1; i >= 0; i--)
            {
                Tappable tappable = m_Tappables[i];
                if (!tappable.CanTap)
                    continue;
                if (tappable.Area.Contains(point))
                    return tappable;
                float away = Vector2.Distance(tappable.Area.center, point);
                if (away >= distance || !TableLayout.Touch(tappable.Area).Contains(point))
                    continue;
                nearest = tappable;
                distance = away;
            }
            return nearest;
        }
    }
}
