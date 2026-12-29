using System;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>The first screen: one hero at a time, by arrows or by swiping, and its element.</summary>
    internal sealed class HeroScreen : MenuScreen
    {
        private const float k_SwipeWay = 40;
        private const float k_EntryWay = 200;
        private const float k_EntrySpeed = 12;
        private const float k_EndPull = .3f; // there is nobody behind the last hero
        private const float k_Still = .5f;

        private static readonly Element[] s_Elements = { Element.Poison, Element.Electricity };
        private static readonly int s_HeroCount = Enum.GetValues(typeof(HeroClass)).Length;
        private static readonly Color s_Record = new Color32(0x6d, 0x4b, 0x9a, 0xff);

        private readonly Progress m_Progress;
        private readonly TextMeshPro m_Title;
        private readonly SpriteRenderer m_Hero;
        private readonly BoxView m_Box;
        private readonly TextMeshPro m_Record;
        private readonly ButtonView m_Previous;
        private readonly ButtonView m_Next;
        private readonly ButtonView[] m_Elements = new ButtonView[s_Elements.Length];
        private readonly SpriteRenderer m_Picked;
        private readonly ElementDemo m_Demo;
        private readonly ButtonView m_Go;
        private readonly ButtonView m_Settings;
        private float? m_SwipeStart;
        private float m_Offset; // of the hero from its place

        /// <param name="progress">Keeps the choice.</param>
        public HeroScreen(Painter painter, Feedback feedback, Progress progress, Action go, Action settings) : base(painter, feedback)
        {
            m_Progress = progress;
            m_Title = Title(Texts.WhoGoesOut);
            m_Hero = painter.Picture("Hero", null, Order.Enemy);
            m_Box = new BoxView(painter, "About", 20, 14, isCentered: true);
            m_Record = painter.Text("Longest Run", 14, Order.Text);
            m_Record.color = s_Record;
            m_Previous = Add(new ButtonView(painter, "Previous", ButtonView.Plain, 20, "", () => Turn(-1), painter.Art.Arrow).PictureAt(Vector2.zero, 1, 180));
            m_Next = Add(new ButtonView(painter, "Next", ButtonView.Plain, 20, "", () => Turn(1), painter.Art.Arrow));
            for (int i = 0; i < s_Elements.Length; i++)
            {
                Element element = s_Elements[i];
                m_Elements[i] = Add(new ButtonView(painter, element.ToString(), ButtonView.Plain, 16, Texts.Name(element), () => Choose(element), painter.Art.Element(element, true)));
                m_Elements[i].PictureAt(new Vector2(-54, 0), .8f).TextAt(new Vector2(14, 0));
            }
            m_Picked = painter.Box("Picked", painter.Art.Picked, Order.Mark);
            m_Demo = new ElementDemo(painter);
            m_Go = Add(new ButtonView(painter, "Go", ButtonView.Main, 26, Texts.GoOut, go));
            m_Settings = Add(new ButtonView(painter, "Settings", ButtonView.Plain, 0, "", settings, painter.Art.Gear));
        }

        internal ElementDemo Demo => m_Demo;
        internal Transform Hero => m_Hero.transform;

        protected override void Draw()
        {
            HeroClass hero = m_Progress.Hero;
            m_Title.transform.localPosition = Place(1, 187, 2, 0, 40).center;
            m_Hero.sprite = Painter.Art.Hero(hero);
            m_Hero.transform.localScale = Vector3.one * (195 / m_Hero.sprite.bounds.size.x);
            PutHero();
            m_Previous.Place(Place(.5f, 8, 136, 40, 58));
            m_Next.Place(Place(.5f, 302, 136, 40, 58));
            m_Previous.IsShown = hero > 0;
            m_Next.IsShown = (int)hero < s_HeroCount - 1;
            Rect box = Place(.5f, 24, 266, 302, 78);
            m_Box.Show(box, Texts.Name(hero), Texts.Rule(hero), bottomSpace: 21);
            m_Record.transform.localPosition = new Vector2(box.center.x, box.yMin + 18);
            m_Record.text = Texts.LongestRun(m_Progress.LongestRun(hero));
            for (int i = 0; i < m_Elements.Length; i++)
                m_Elements[i].Place(Place(.4f, 10 + i * 169, 354, 161, 46));
            Rect picked = m_Elements[Array.IndexOf(s_Elements, m_Progress.Element)].Area;
            m_Picked.size = picked.size + new Vector2(8, 8);
            m_Picked.transform.localPosition = picked.center;
            m_Demo.Show(m_Progress.Element, Place(.4f, 10, 412, 330, 124));
            m_Go.Place(Place(0, 85, 566, 180, 66));
            m_Settings.Place(Place(0, 277, 574, 50, 50));
        }

        public override void Tick(float seconds)
        {
            base.Tick(seconds);
            m_Demo.Tick(seconds);
            if (m_SwipeStart.HasValue || m_Offset == 0)
                return;
            m_Offset = MotionSetting.IsReduced || Mathf.Abs(m_Offset) < k_Still ? 0 : m_Offset * Mathf.Exp(-k_EntrySpeed * seconds);
            PutHero();
        }

        public override void Press(Vector2 point)
        {
            base.Press(point);
            m_SwipeStart = IsDeaf || point.y < m_Box.Transform.localPosition.y ? null : point.x;
        }

        public override void Move(Vector2 point)
        {
            base.Move(point);
            if (float.IsInfinity(point.x))
                m_SwipeStart = null; // the finger will not come back
            if (!m_SwipeStart.HasValue)
                return;
            float way = point.x - m_SwipeStart.Value;
            m_Offset = CanTurn(way < 0 ? 1 : -1) ? way : way * k_EndPull;
            PutHero();
        }

        public override void Release(Vector2 point)
        {
            Move(point);
            float? start = m_SwipeStart;
            m_SwipeStart = null;
            if (start.HasValue && Mathf.Abs(m_Offset) >= k_SwipeWay)
            {
                LetGo();
                int direction = point.x < start.Value ? 1 : -1;
                if (CanTurn(direction))
                    Feedback.Play(Sound.Button);
                Turn(direction);
                return;
            }
            base.Release(point);
        }

        private bool CanTurn(int direction) => (int)m_Progress.Hero + direction >= 0 && (int)m_Progress.Hero + direction < s_HeroCount;

        private void Turn(int direction)
        {
            if (!CanTurn(direction))
                return;
            m_Progress.Hero += direction;
            m_Offset = MotionSetting.IsReduced ? 0 : direction * k_EntryWay;
            Draw();
        }

        private void Choose(Element element)
        {
            m_Progress.Element = element;
            Draw();
        }

        private void PutHero() => m_Hero.transform.localPosition = Place(.5f, 175, 34, 0, 226).center + new Vector2(m_Offset, 0);
    }
}
