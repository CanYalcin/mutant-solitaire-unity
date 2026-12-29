using System;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Asks before a run is lost for good. It lies over the settings, which stay in sight but dark.</summary>
    internal sealed class GiveUpScreen : MenuScreen
    {
        private static readonly Color s_Dark = new Color(0, 0, 0, .8f);

        private readonly SpriteRenderer m_Dark;
        private readonly Field m_Beside;
        private readonly Field m_Panel;
        private readonly BoxView m_Question;
        private readonly ButtonView m_KeepPlaying;
        private readonly ButtonView m_Yes;

        /// <param name="back">One step back, for a tap beside the question.</param>
        public GiveUpScreen(Painter painter, Feedback feedback, Action keepPlaying, Action giveUp, Action back) : base(painter, feedback)
        {
            m_Dark = painter.Picture("Dark", painter.Art.Background, Order.Background);
            m_Dark.color = s_Dark;
            m_Beside = Add(new Field(painter, "Beside", back));
            m_Panel = Add(new Field(painter, "Panel", () => { }) { Sound = null });
            m_Question = new BoxView(painter, "Question", 22, 16, isCentered: true);
            m_KeepPlaying = Add(new ButtonView(painter, "Keep Playing", ButtonView.Main, 22, Texts.KeepPlaying, keepPlaying, order: Order.Mark));
            m_Yes = Add(new ButtonView(painter, "Yes", ButtonView.Plain, 19, Texts.GiveUp, giveUp, order: Order.Mark));
        }

        protected override void Draw()
        {
            var stage = new Rect(-Stage.Width / 2, 0, Stage.Width, Height);
            m_Dark.transform.localPosition = stage.center;
            m_Dark.transform.localScale = Vector3.one * (2 * Height / m_Dark.sprite.bounds.size.x); // the screen can be larger than the stage
            m_Beside.Place(stage);
            // everything is above the button that led here, so a hasty second tap cannot give up
            Rect panel = Place(.5f, 30, 186, 290, 258);
            m_Panel.Place(panel);
            m_Question.Show(panel, Texts.GiveUpQuestion, Texts.GiveUpMeans, bottomSpace: 140);
            m_KeepPlaying.Place(Place(.5f, 60, 304, 230, 60));
            m_Yes.Place(Place(.5f, 60, 376, 230, 48));
        }

        /// <summary>A place that can be tapped without a picture of its own.</summary>
        private sealed class Field : Tappable
        {
            public Field(Painter painter, string name, Action tapped) : base(painter, name, tapped)
            {
            }

            public void Place(Rect area) => Put(area);
        }
    }
}
