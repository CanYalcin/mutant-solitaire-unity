using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Between two fights: who comes next, and the ways to get ready.</summary>
    internal sealed class NextEnemyScreen : MenuScreen
    {
        private const float k_BarScale = .75f;
        private static readonly Color s_Empty = new Color(1, 1, 1, .75f);

        private readonly TextMeshPro m_Title;
        private readonly GoldView m_Gold;
        private readonly SpriteRenderer m_Bar;
        private readonly SpriteRenderer m_Done;
        private readonly SpriteRenderer m_Enemy;
        private readonly BoxView m_Box;
        private readonly ButtonView[] m_Pages = new ButtonView[PageScreen.PageCount];
        private readonly BadgeView m_New;
        private readonly ButtonView m_Fight;

        public NextEnemyScreen(Painter painter, Feedback feedback, Action<Page> open, Action fight, Action settings) : base(painter, feedback, settings)
        {
            m_Title = Title("");
            m_Gold = new GoldView(painter);
            m_Bar = painter.Box("Bar", painter.Art.Tag, Order.Panel);
            m_Bar.color = s_Empty;
            m_Done = painter.Box("Done", painter.Art.Tag, Order.Icon);
            m_Done.color = ButtonView.Good;
            m_Bar.transform.localScale = m_Done.transform.localScale = Vector3.one * k_BarScale;
            m_Enemy = painter.Picture("Enemy", null, Order.Enemy);
            m_Box = new BoxView(painter, "About", 22, 15, isCentered: true);
            for (int i = 0; i < m_Pages.Length; i++)
                m_Pages[i] = Add(PageScreen.CreateButton(painter, (Page)i, 18, open).TextAt(new Vector2(0, -31)).PictureAt(new Vector2(0, 12), 1.05f));
            m_New = new BadgeView(painter, "New", Texts.New);
            m_Fight = Add(new ButtonView(painter, "Fight", ButtonView.Main, 27, Texts.FightNow, fight));
        }

        public Run Run { get; set; }

        /// <summary>The shop has not been visited since the last fight.</summary>
        public bool IsShopNew { get; set; }

        protected override void Draw()
        {
            EnemyId enemy = Enemies.All[Run.NextIndex].Id;
            m_Title.text = Texts.FightNumber(Run.NextIndex);
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            m_Gold.Show(Run.Gold, Corner.Gold);
            Rect bar = Place(1, 12, 46, 230, 17);
            Fill(m_Bar, bar);
            Fill(m_Done, new Rect(bar.position, new Vector2(bar.width * Run.NextIndex / Enemies.All.Count, bar.height)));
            m_Enemy.sprite = Painter.Art.Enemy(enemy, 0);
            m_Enemy.transform.localScale = Vector3.one * (245 / m_Enemy.sprite.bounds.size.x);
            m_Enemy.transform.localPosition = Place(.6f, 175, 72, 0, 280).center;
            m_Box.Show(Place(.5f, 40, 356, 270, 68), Texts.Name(enemy), Texts.About(enemy));
            for (int i = 0; i < m_Pages.Length; i++)
                m_Pages[i].Place(Place(.3f, 12 + i * 112, 446, 102, 94));
            m_New.Show(IsShopNew, m_Pages[(int)Page.Shop].Area.max - new Vector2(16, 0));
            m_Fight.Place(Place(0, 50, 570, 250, 72));
        }

        private static void Fill(SpriteRenderer bar, Rect area)
        {
            bar.size = area.size / k_BarScale;
            bar.transform.localPosition = area.center;
        }
    }
}
