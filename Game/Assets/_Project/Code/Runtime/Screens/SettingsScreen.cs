using System;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Large symbols with a small word under each.</summary>
    internal sealed class SettingsScreen : MenuScreen
    {
        private static readonly Language[] s_Languages = { Language.English, Language.Turkish };

        private readonly Progress m_Progress;
        private readonly TextMeshPro m_Title;
        private readonly ButtonView[] m_Languages = new ButtonView[s_Languages.Length];
        private readonly SpriteRenderer m_Picked;
        private readonly Symbol m_Sound;
        private readonly Symbol m_Vibration;
        private readonly Symbol m_Licences;
        private readonly Symbol m_Credits;
        private readonly ButtonView m_GiveUp;
        private readonly ButtonView m_Done;

        public SettingsScreen(Painter painter, Feedback feedback, Progress progress, Action<Language> speak, Action licences, Action credits, Action giveUp, Action done) : base(painter, feedback)
        {
            m_Progress = progress;
            m_Title = Title(Texts.Settings);
            for (int i = 0; i < m_Languages.Length; i++)
            {
                Language language = s_Languages[i];
                m_Languages[i] = Add(new ButtonView(painter, language.ToString(), ButtonView.Plain, 19, Texts.OwnName(language), () => speak(language)));
            }
            m_Picked = painter.Box("Picked", painter.Art.Picked, Order.Mark);
            m_Sound = new Symbol(this, "Sound", painter.Art.Sound, Texts.Sound, SwitchSound);
            m_Vibration = new Symbol(this, "Vibration", painter.Art.Vibration, Texts.Vibration, SwitchVibration);
            m_Licences = new Symbol(this, "Licences", painter.Art.Licences, Texts.Licences, licences);
            m_Credits = new Symbol(this, "Credits", painter.Art.Credits, Texts.Credits, credits);
            m_GiveUp = Add(new ButtonView(painter, "Give Up", ButtonView.Plain, 19, Texts.GiveUp, giveUp));
            m_Done = Add(new ButtonView(painter, "Done", ButtonView.Main, 24, Texts.Done, done));
        }

        /// <summary>There is something to give up.</summary>
        public bool IsInRun { get; set; }

        protected override void Draw()
        {
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            for (int i = 0; i < m_Languages.Length; i++)
                m_Languages[i].Place(Place(.7f, 18 + i * 164, 100, 150, 56));
            Rect picked = m_Languages[Array.IndexOf(s_Languages, Texts.Language)].Area;
            m_Picked.size = picked.size + new Vector2(8, 8);
            m_Picked.transform.localPosition = picked.center;
            m_Sound.Place(67, 200);
            m_Vibration.Place(189, 200);
            m_Sound.Button.IsOn = m_Progress.HasSound;
            m_Vibration.Button.IsOn = m_Progress.HasVibration;
            m_Licences.Place(67, 350);
            m_Credits.Place(189, 350);
            m_GiveUp.IsShown = IsInRun;
            m_GiveUp.Place(Place(0, 75, 494, 200, 48));
            m_Done.Place(Place(0, 75, 566, 200, 66));
        }

        private void SwitchSound()
        {
            m_Progress.HasSound = !m_Progress.HasSound;
            Draw();
        }

        private void SwitchVibration()
        {
            m_Progress.HasVibration = !m_Progress.HasVibration;
            Feedback.Vibrate(Buzz.Knock); // when it goes on, it shows what it is like
            Draw();
        }

        private sealed class Symbol
        {
            private readonly SettingsScreen m_Screen;
            private readonly TextMeshPro m_Word;

            public Symbol(SettingsScreen screen, string name, Sprite picture, string word, Action tapped)
            {
                m_Screen = screen;
                Button = screen.Add(new ButtonView(screen.Painter, name, ButtonView.Plain, 0, "", tapped, picture));
                m_Word = screen.Painter.Text(name + " Word", 15, Order.Text);
                m_Word.text = word;
            }

            public ButtonView Button { get; }

            public void Place(float x, float y)
            {
                Button.Place(m_Screen.Place(.5f, x, y, 94, 94));
                m_Word.transform.localPosition = m_Screen.Place(.5f, x, y + 96, 94, 22).center;
            }
        }
    }
}
