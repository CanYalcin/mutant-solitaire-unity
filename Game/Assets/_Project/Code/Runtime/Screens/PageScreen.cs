using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    internal enum Page
    {
        Shop,
        Skills,
        Items
    }

    /// <summary>One of the places to get ready for the next fight. The bar at the bottom leads from one to the other and out.</summary>
    internal abstract class PageScreen : MenuScreen
    {
        public static readonly int PageCount = Enum.GetValues(typeof(Page)).Length;

        private readonly Page m_Page;
        private readonly TextMeshPro m_Title;
        private readonly GoldView m_Gold;
        private readonly ButtonView[] m_Tabs = new ButtonView[PageCount];
        private readonly ButtonView m_Done;

        protected PageScreen(Painter painter, Feedback feedback, Page page, Action<Page> open, Action done, Action settings) : base(painter, feedback, settings)
        {
            m_Page = page;
            m_Title = Title(Texts.Name(page));
            m_Gold = new GoldView(painter);
            for (int i = 0; i < m_Tabs.Length; i++)
                m_Tabs[i] = Add(CreateButton(painter, (Page)i, 12, open).TextAt(new Vector2(0, -16)).PictureAt(new Vector2(0, 9), .62f));
            m_Tabs[(int)page].Color = ButtonView.Plain;
            m_Done = Add(new ButtonView(painter, "Done", ButtonView.Main, 21, Texts.Done, done));
        }

        public Run Run { get; private set; }

        /// <summary>What the words are about.</summary>
        public Thing? Picked { get; protected set; }

        /// <summary>The way to a page looks the same everywhere.</summary>
        public static ButtonView CreateButton(Painter painter, Page page, float textSize, Action<Page> open)
        {
            Sprite picture = page switch
            {
                Page.Shop => painter.Art.ShopTab,
                Page.Skills => painter.Art.SkillsTab,
                _ => painter.Art.Item(ItemId.WornOutShoe)
            };
            return new ButtonView(painter, page.ToString(), ButtonView.Quiet, textSize, Texts.Name(page), () => open(page), picture);
        }

        /// <summary>Call this before the page is shown.</summary>
        public virtual void Enter(Run run, Thing? picked)
        {
            Run = run;
            Picked = picked;
        }

        protected override void Draw()
        {
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            m_Gold.Show(Run.Gold, Corner.Gold);
            for (int i = 0; i < m_Tabs.Length; i++)
                m_Tabs[i].Place(Bar(22 + i * 58, 55));
            m_Done.Place(Bar(234, 94)); // far from the tabs, so that the right hand does not leave by accident
        }

        protected TextMeshPro Label(string name, string words)
        {
            TextMeshPro label = Painter.Text(name, 14, Order.Text);
            label.text = words;
            return label;
        }
    }
}
