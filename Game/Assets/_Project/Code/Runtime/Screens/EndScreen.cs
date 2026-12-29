using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The end of a run: the enemy has the last word, how far it went, and on to the next one.</summary>
    internal sealed class EndScreen : MenuScreen
    {
        private readonly TextMeshPro m_Title;
        private readonly BoxView m_Words;
        private readonly SpriteRenderer m_Tail;
        private readonly SpriteRenderer m_Enemy;
        private readonly BoxView m_HowFar;
        private readonly BadgeView m_Record;
        private readonly ButtonView m_Again;
        private readonly ButtonView m_Another;

        public EndScreen(Painter painter, Feedback feedback, Action again, Action another, Action settings) : base(painter, feedback, settings)
        {
            m_Title = Title("", 30, isCentered: true);
            m_Words = new BoxView(painter, "Last Word", 19, 14, isCentered: true);
            m_Tail = painter.Picture("Tail", painter.Art.BubbleTail, Order.Panel + 1);
            m_Tail.transform.localRotation = Quaternion.Euler(0, 0, 90);
            m_Enemy = painter.Picture("Enemy", null, Order.Enemy);
            m_HowFar = new BoxView(painter, "How Far", 18, 14, isCentered: true);
            m_Record = new BadgeView(painter, "Record", Texts.LongestRunEver);
            m_Again = Add(new ButtonView(painter, "Again", ButtonView.Main, 25, Texts.Again, again));
            m_Another = Add(new ButtonView(painter, "Another", ButtonView.Plain, 17, Texts.AnotherHero, another));
        }

        public Run Run { get; set; }

        /// <summary>No hero of this kind has ever come further.</summary>
        public bool IsRecord { get; set; }

        /// <summary>Taps of the lost fight must not begin the next one.</summary>
        protected override float DeafTime => FightScreen.ResultTime;

        protected override void Draw()
        {
            EnemyId enemy = Enemies.All[Run.FightIndex].Id;
            m_Title.text = Texts.End(Run);
            m_Title.transform.localPosition = Place(1, 175, 10, 0, 44).center;
            Rect words = Place(.8f, 70, 64, 210, 46);
            m_Words.Show(words, Texts.LastWord(enemy, Run.IsWon), "");
            m_Tail.transform.localPosition = new Vector2(-50, words.yMin - 5);
            m_Enemy.sprite = Painter.Art.Enemy(enemy, Run.IsWon ? EnemyView.Cries : EnemyView.Laughs);
            m_Enemy.transform.localScale = Vector3.one * (250 / m_Enemy.sprite.bounds.size.x);
            m_Enemy.transform.localPosition = Place(.7f, 175, 122, 0, 286).center;
            Rect howFar = Place(.5f, 65, 436, 220, 44);
            m_HowFar.Show(howFar, Texts.HowFar(Run), "");
            m_Record.Show(IsRecord, new Vector2(howFar.xMax - 34, howFar.yMax + 3));
            m_Again.Place(Place(0, 50, 520, 250, 62));
            m_Another.Place(Place(0, 50, 592, 250, 46));
        }
    }
}
