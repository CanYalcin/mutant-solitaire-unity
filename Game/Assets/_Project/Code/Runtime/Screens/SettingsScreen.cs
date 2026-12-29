using System;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Large symbols with a small word under each.</summary>
    internal sealed class SettingsScreen : MenuScreen
    {
        private static readonly Language[] s_Languages = { Language.English, Language.Turkish };

        private readonly TextMeshPro m_Title;
        private readonly ButtonView[] m_Languages = new ButtonView[s_Languages.Length];
        private readonly SpriteRenderer m_Picked;
        private readonly ButtonView[] m_Symbols;
        private readonly TextMeshPro[] m_Words;
        private readonly ButtonView m_Done;

        public SettingsScreen(Painter painter, Action<Language> speak, Action licences, Action credits, Action done) : base(painter)
        {
            m_Title = Title(Texts.Settings);
            for (int i = 0; i < m_Languages.Length; i++)
            {
                Language language = s_Languages[i];
                m_Languages[i] = Add(new ButtonView(painter, language.ToString(), ButtonView.Plain, 19, Texts.OwnName(language), () => speak(language)));
            }
            m_Picked = painter.Box("Picked", painter.Art.Picked, Order.Mark);
            m_Symbols = new[]
            {
                Add(new ButtonView(painter, "Licences", ButtonView.Plain, 0, "", licences, painter.Art.Licences)),
                Add(new ButtonView(painter, "Credits", ButtonView.Plain, 0, "", credits, painter.Art.Credits))
            };
            m_Words = new[] { painter.Text("Licences Word", 15, Order.Text), painter.Text("Credits Word", 15, Order.Text) };
            m_Words[0].text = Texts.Licences;
            m_Words[1].text = Texts.Credits;
            m_Done = Add(new ButtonView(painter, "Done", ButtonView.Main, 24, Texts.Done, done));
        }

        protected override void Draw()
        {
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            for (int i = 0; i < m_Languages.Length; i++)
                m_Languages[i].Place(Place(.7f, 18 + i * 164, 100, 150, 56));
            Rect picked = m_Languages[Array.IndexOf(s_Languages, Texts.Language)].Area;
            m_Picked.size = picked.size + new Vector2(8, 8);
            m_Picked.transform.localPosition = picked.center;
            for (int i = 0; i < m_Symbols.Length; i++)
            {
                m_Symbols[i].Place(Place(.5f, 74 + i * 108, 250, 94, 94));
                m_Words[i].transform.localPosition = Place(.5f, 74 + i * 108, 346, 94, 22).center;
            }
            m_Done.Place(Place(0, 75, 566, 200, 66));
        }
    }
}
