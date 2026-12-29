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
        private readonly ButtonView m_Fight;

        public NextEnemyScreen(Painter painter, Action fight) : base(painter)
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
            m_Fight = Add(new ButtonView(painter, "Fight", ButtonView.Main, 27, Texts.FightNow, fight));
        }

        public Run Run { get; set; }

        protected override void Draw()
        {
            EnemyId enemy = Enemies.All[Run.NextIndex].Id;
            m_Title.text = Texts.FightNumber(Run.NextIndex);
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            m_Gold.Show(Run.Gold, Place(1, 301, 10, 45, 28));
            Rect bar = Place(1, 12, 46, 230, 17);
            Fill(m_Bar, bar);
            Fill(m_Done, new Rect(bar.position, new Vector2(bar.width * Run.NextIndex / Enemies.All.Count, bar.height)));
            m_Enemy.sprite = Painter.Art.Enemy(enemy, 0);
            m_Enemy.transform.localScale = Vector3.one * (245 / m_Enemy.sprite.bounds.size.x);
            m_Enemy.transform.localPosition = Place(.6f, 175, 72, 0, 280).center;
            m_Box.Show(Place(.5f, 40, 356, 270, 68), Texts.Name(enemy), Texts.About(enemy));
            m_Fight.Place(Place(0, 50, 570, 250, 72));
        }

        private static void Fill(SpriteRenderer bar, Rect area)
        {
            bar.size = area.size / k_BarScale;
            bar.transform.localPosition = area.center;
        }
    }
}
