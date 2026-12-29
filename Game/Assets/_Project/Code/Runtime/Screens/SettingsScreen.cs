using System;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Large symbols with a small word under each.</summary>
    internal sealed class SettingsScreen : MenuScreen
    {
        private readonly TextMeshPro m_Title;
        private readonly ButtonView[] m_Symbols;
        private readonly TextMeshPro[] m_Words;
        private readonly ButtonView m_Done;

        public SettingsScreen(Painter painter, Action licences, Action credits, Action done) : base(painter)
        {
            m_Title = Title(Texts.Settings);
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
            for (int i = 0; i < m_Symbols.Length; i++)
            {
                m_Symbols[i].Place(Place(.5f, 74 + i * 108, 250, 94, 94));
                m_Words[i].transform.localPosition = Place(.5f, 74 + i * 108, 346, 94, 22).center;
            }
            m_Done.Place(Place(0, 75, 566, 200, 66));
        }
    }
}
