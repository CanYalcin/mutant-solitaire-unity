using System;
using System.Collections.Generic;
using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.Runtime
{
    /// <summary>
    /// One fight on the screen: turns taps into commands and shows the result. Cards are hit where they belong, not
    /// where they are drawn, so nobody has to wait for a moving card.
    /// </summary>
    internal sealed class FightScreen : IScreen
    {
        private enum Spot
        {
            Nothing,
            Skill,
            Column,
            Deck,
            Element,
            Spare
        }

        /// <summary>A finger that stays longer on a skill wants to read it.</summary>
        public const float HoldTime = .26f;

        /// <summary>The second tap of a double tap comes sooner than this and does nothing.</summary>
        public const float DoubleTapTime = .3f;

        /// <summary>Taps of the fight must not close its result by accident.</summary>
        public const float ResultTime = .6f;

        /// <summary>The end of the fight can be seen for a moment before the result covers it.</summary>
        public const float EndTime = .5f;

        /// <summary>The same before the end of a run, which has its own screen.</summary>
        public const float RunEndTime = 1;

        /// <summary>Who taps faster is not told about the skills. The bubble would hide the energy.</summary>
        public const float TipPause = 1.5f;

        private readonly GameObject m_Root;
        private readonly Director m_Director;
        private readonly Feedback m_Feedback;
        private readonly Progress m_Progress;
        private readonly HintView m_Hint;
        private readonly TipView m_TipView;
        private readonly GearView m_Gear;
        private readonly SpriteRenderer m_ResultPanel;
        private readonly TextMeshPro m_Result;
        private float m_StageHeight;
        private int m_Held = -1; // the skill slot under the finger
        private float m_HeldTime;
        private float m_ResultAge;
        private float m_Age; // since the fight began or came back from the settings
        private Spot m_LastSpot;
        private int m_LastIndex;
        private float m_SinceTap;
        private int m_NewColumn = -1; // its front card has just come to the front
        private bool m_IsEnemysTurn; // until all of it has been shown
        private Spot m_WaitingSpot; // of a tap that came while something was still being shown
        private int m_WaitingIndex;
        private Card m_WaitingCard;
        private int m_WaitingRank;
        private bool m_IsFirstFight;
        private int m_WrongColumn = -1; // its card did not fit, and nothing has happened since
        private int m_LastRead; // the skill slot
        private int m_TipPlace; // the column or skill slot of the shown tip

        public FightScreen(Painter painter, Feedback feedback, Progress progress, Action settings)
        {
            m_Root = painter.Root;
            m_Feedback = feedback;
            m_Progress = progress;
            m_Director = new Director(painter, feedback);
            m_Hint = new HintView(painter);
            m_TipView = new TipView(painter);
            m_Gear = new GearView(painter, settings);
            m_ResultPanel = painter.Picture("Result", painter.Art.Bubble, Order.Hint);
            m_ResultPanel.drawMode = SpriteDrawMode.Sliced;
            m_ResultPanel.size = new Vector2(250, 96);
            m_Result = painter.Text("Result Text", 27, Order.HintText, m_ResultPanel.transform);
            m_Result.lineSpacing = -30;
            m_Result.text = $"{Texts.Won}\n{Texts.GoOn}";
        }

        public bool IsShown
        {
            get => m_Root.activeSelf;
            set
            {
                m_Root.SetActive(value);
                m_Age = 0;
            }
        }

        public Fight Fight { get; private set; }

        /// <summary>The run is over, or the player has seen the result and wants to go on.</summary>
        public bool IsDone { get; private set; }

        /// <summary>The last command is still being shown.</summary>
        public bool IsBusy => m_Director.IsBusy;

        private bool IsRunOver => Fight.Run.IsLost || Fight.Run.IsWon;

        internal HintView Hint => m_Hint;
        internal TipView TipView => m_TipView;
        internal Director Director => m_Director;
        internal TableLayout Layout => m_Director.Layout;

        /// <param name="isFirst">The first fight of the first run.</param>
        public void Begin(Fight fight, bool isFirst = false)
        {
            Fight = fight;
            m_IsFirstFight = isFirst;
            IsDone = false;
            m_Director.Aimed = null;
            m_Age = m_SinceTap = 0;
            m_LastSpot = Spot.Nothing;
            m_NewColumn = m_WrongColumn = -1;
            m_LastRead = 0;
            m_TipView.Hide();
            LetGo();
            Place();
            Refresh();
        }

        /// <summary>The stage has another size.</summary>
        public void Resize(float stageHeight)
        {
            m_StageHeight = stageHeight;
            if (Fight == null)
                return;
            LetGo();
            m_TipView.Hide();
            Place();
            m_Director.Draw();
            ShowResult();
        }

        private void Place()
        {
            m_Director.Layout = new TableLayout(m_StageHeight, Fight.ColumnCount, Mathf.Min(Fight.Run.Skills.Count, Run.SkillSlots));
            m_Gear.Place(Layout);
        }

        /// <summary>After a change of the fight that no command has made.</summary>
        public void Refresh()
        {
            m_WaitingSpot = Spot.Nothing;
            m_IsEnemysTurn = false;
            m_ResultAge = 0;
            m_Director.Begin(Fight);
            ShowResult();
        }

        /// <summary>Shows what the last command did.</summary>
        public void Play()
        {
            m_WrongColumn = -1;
            m_Director.Play();
        }

        private void ShowResult()
        {
            bool isOver = m_ResultAge >= EndTime && !IsRunOver;
            m_ResultPanel.enabled = m_Result.enabled = isOver;
            m_ResultPanel.transform.localPosition = new Vector2(0, Layout.Element.yMax + 60);
        }

        public void Tick(float seconds)
        {
            m_Director.Tick(seconds);
            m_Age += seconds;
            m_SinceTap += seconds;
            if (!IsBusy)
            {
                m_IsEnemysTurn = false;
                Continue(seconds);
            }
            ShowTip();
            if (m_Held < 0)
                return;
            bool wasTap = m_HeldTime < HoldTime;
            m_HeldTime += seconds;
            if (!wasTap || m_HeldTime < HoldTime)
                return;
            m_Hint.Show(Fight, Layout, m_Held);
            m_Progress.Learn(Tip.ReadSkill);
            m_LastRead = m_Held;
        }

        private void ShowTip()
        {
            (Tip? tip, int place) = FindTip();
            if (tip == m_TipView.Shown && place == m_TipPlace)
                return;
            m_TipPlace = place;
            if (tip == null)
                m_TipView.Hide();
            else if (tip == Tip.OneHigherOrLower)
                m_TipView.Show(tip.Value, m_Director.Table.Under(place), isUnder: true);
            else
                m_TipView.Show(tip.Value, tip == Tip.Draw ? Top(Layout.Deck) : Top(Layout.Skill(place)), isUnder: false);
        }

        private static Vector2 Top(Rect area) => new Vector2(area.center.x, area.yMax);

        /// <summary>Only one at a time, and what helps the player to go on comes first.</summary>
        private (Tip?, int) FindTip()
        {
            if (IsBusy || Fight.Outcome != Outcome.None || m_Director.Aimed.HasValue || m_Held >= 0)
                return (null, -1);
            if (!m_Progress.Knows(Tip.Draw) && !CanTakeAny())
                return (Tip.Draw, -1);
            if (m_WrongColumn >= 0)
                return (Tip.OneHigherOrLower, m_WrongColumn);
            bool canRead = m_Progress.Knows(Tip.ReadSkill);
            if (m_SinceTap < TipPause || canRead && m_Progress.Knows(Tip.UseSkill))
                return (null, -1);
            int count = Fight.Run.Skills.Count;
            for (int i = 0; i < count; i++)
            {
                int slot = (m_LastRead + i) % count; // the one that was read is the one to try
                if (Fight.CanCast(Fight.Run.Skills[slot]))
                    return (canRead ? Tip.UseSkill : Tip.ReadSkill, slot);
            }
            return (null, -1);
        }

        /// <summary>Also after changing the current card for the spare one.</summary>
        private bool CanTakeAny()
        {
            bool canSwap = Fight.Spare != null && Fight.SpareTurns == 0;
            for (int i = 0; i < Fight.ColumnCount; i++)
            {
                if (Fight.CanTake(i) || canSwap && Fight.Column(i).Count > 0 && Fight.LockedFor(i) == 0 && Ranks.Fits(Fight.Column(i)[^1].Rank, Fight.Spare.Rank))
                    return true;
            }
            return false;
        }

        public void Press(Vector2 point)
        {
            LetGo();
            if (m_Age < DoubleTapTime)
                return; // the tap that closed the last result or the settings
            if (TableLayout.Touch(Layout.Settings).Contains(point))
            {
                m_Feedback.Play(Sound.Button);
                m_Gear.Tapped();
                return;
            }
            if (m_IsEnemysTurn)
                return; // it is short, and a tap that still counts after it would mostly be a mistake
            (Spot spot, int index) = Find(point);
            bool isDoubleTap = m_SinceTap < DoubleTapTime && spot == m_LastSpot && index == m_LastIndex;
            // quick taps on cards are normal play, but nobody can want a card that was closed or covered a moment ago
            if (isDoubleTap && spot != Spot.Nothing && (spot != Spot.Column || index == m_NewColumn))
                return;
            m_Director.Hurry();
            if (Fight.Outcome != Outcome.None)
            {
                if (!IsDone && m_ResultAge >= EndTime + ResultTime && !IsRunOver)
                {
                    IsDone = true;
                    m_Feedback.Play(Sound.Button);
                }
                return;
            }
            m_LastSpot = spot;
            m_LastIndex = index;
            m_SinceTap = 0;
            m_NewColumn = -1;
            if (spot == Spot.Skill)
            {
                m_Held = index;
                m_HeldTime = 0;
            }
            else
            {
                Carry(spot, index);
            }
        }

        /// <summary>Leaving a skill with the finger takes the tap back.</summary>
        public void Move(Vector2 point)
        {
            if (m_Held >= 0 && SkillAt(point) != m_Held)
                LetGo();
        }

        public void Release(Vector2 point)
        {
            Move(point);
            int slot = m_Held;
            bool isTap = m_HeldTime < HoldTime;
            LetGo();
            if (slot >= 0 && isTap)
                Carry(Spot.Skill, slot);
        }

        /// <summary>Carries out a tap, or keeps it until everything has been shown. A later tap takes its place.</summary>
        private void Carry(Spot spot, int index)
        {
            if (IsBusy)
            {
                if (spot == Spot.Column && m_WaitingSpot == Spot.Skill && Skills.Get(Fight.Run.Skills[m_WaitingIndex]).NeedsTarget)
                    return; // it was meant as the target, taking the card instead would be wrong
                m_WaitingSpot = spot;
                m_WaitingIndex = index;
                m_WaitingCard = spot == Spot.Column ? m_Director.Shown.Column(index)[^1] : null;
                m_WaitingRank = m_WaitingCard is { IsOpen: true } ? m_WaitingCard.Rank : 0; // nobody can want a closed card
                return;
            }
            if (spot == Spot.Skill)
                Use(index);
            else if (m_Director.Aimed.HasValue)
                Aim(index);
            else
                Act(spot, index);
        }

        /// <summary>Once everything has been shown.</summary>
        private void Continue(float seconds)
        {
            if (Fight.Outcome != Outcome.None)
            {
                bool wasOver = m_ResultAge >= EndTime;
                m_ResultAge += seconds;
                if (!wasOver && m_ResultAge >= EndTime)
                    ShowResult();
                IsDone |= IsRunOver && m_ResultAge >= RunEndTime;
                return;
            }
            Spot spot = m_WaitingSpot;
            m_WaitingSpot = Spot.Nothing;
            if (spot == Spot.Nothing)
                return;
            if (spot == Spot.Column)
            {
                // nobody can want a card that was not there yet when the finger came down
                IReadOnlyList<Card> cards = m_Director.Shown.Column(m_WaitingIndex);
                if (cards.Count == 0 || cards[^1] != m_WaitingCard || m_WaitingCard.Rank != m_WaitingRank)
                    return;
            }
            Carry(spot, m_WaitingIndex);
        }

        private void LetGo()
        {
            m_Held = -1;
            m_Hint.Hide();
        }

        /// <summary>What lies under this point. The index is the skill slot or the column, -1 for everything else.</summary>
        private (Spot, int) Find(Vector2 point)
        {
            int slot = SkillAt(point);
            if (slot >= 0)
                return (Spot.Skill, slot);
            int column = m_Director.Table.ColumnAt(point, Layout);
            if (column >= 0)
                return (Spot.Column, column);
            if (TableLayout.Touch(Layout.Deck).Contains(point))
                return (Spot.Deck, -1);
            if (TableLayout.Touch(Layout.Element).Contains(point))
                return (Spot.Element, -1);
            bool isSpare = Fight.Spare != null && TableLayout.Touch(Layout.Spare).Contains(point);
            return (isSpare ? Spot.Spare : Spot.Nothing, -1);
        }

        private void Act(Spot spot, int column)
        {
            bool isDone = spot switch
            {
                Spot.Column => Fight.Take(column),
                Spot.Deck => Fight.Draw(),
                Spot.Element => Fight.UseElement(),
                Spot.Spare => Fight.SwapSpare(),
                _ => false
            };
            if (isDone)
            {
                if (spot == Spot.Column && HasOpened(column))
                    m_NewColumn = column;
                m_IsEnemysTurn = spot == Spot.Deck;
                if (spot == Spot.Deck && m_TipView.Shown == Tip.Draw || spot == Spot.Column && m_TipView.Shown == Tip.OneHigherOrLower)
                    m_Progress.Learn(m_TipView.Shown.Value);
                Play();
            }
            else if (spot == Spot.Column)
            {
                m_Director.Table.Shake(column);
                m_Feedback.Play(Sound.No);
                if (m_IsFirstFight && !m_Progress.Knows(Tip.OneHigherOrLower) && m_Director.Shown.LockedFor(column) == 0)
                    m_WrongColumn = column;
            }
            else if (spot == Spot.Spare)
            {
                m_Director.Table.Shake(m_Director.Shown.Spare);
                m_Feedback.Play(Sound.No);
            }
            else if (spot == Spot.Element)
            {
                m_Feedback.Play(Sound.No);
            }
        }

        private int SkillAt(Vector2 point)
        {
            for (int i = 0; i < Fight.Run.Skills.Count; i++)
            {
                if (Layout.Skill(i).Contains(point))
                    return i;
            }
            return -1;
        }

        private void Use(int slot)
        {
            SkillId id = Fight.Run.Skills[slot];
            bool wasAimed = m_Director.Aimed == id;
            m_Director.Aimed = null;
            if (wasAimed)
            {
                m_Feedback.Play(Sound.Button);
            }
            else if (!Fight.CanCast(id))
            {
                m_Director.Player.ShakeSkill(slot);
                m_Feedback.Play(Sound.No);
            }
            else if (Skills.Get(id).NeedsTarget)
            {
                m_Director.Aimed = id;
                m_Feedback.Play(Sound.Button);
            }
            else if (Fight.Cast(id))
            {
                m_Progress.Learn(Tip.UseSkill);
                Play();
            }
            m_Director.Draw();
        }

        /// <summary>A tap beside the cards takes the skill back.</summary>
        private void Aim(int column)
        {
            if (column >= 0 && !Fight.CanTarget(m_Director.Aimed.Value, column))
            {
                m_Director.Table.Shake(column);
                m_Feedback.Play(Sound.No);
                return;
            }
            if (column >= 0)
            {
                Fight.Cast(m_Director.Aimed.Value, column);
                m_Progress.Learn(Tip.UseSkill);
                Play();
                m_NewColumn = column;
            }
            else
            {
                m_Feedback.Play(Sound.Button);
            }
            m_Director.Aimed = null;
            m_Director.Draw();
        }

        /// <summary>Whether the last command has turned a card of this column over.</summary>
        private bool HasOpened(int column)
        {
            for (int i = 0; i < Fight.Events.Count; i++)
            {
                if (Fight.Events[i].Kind == FightEventKind.CardOpened && Fight.Events[i].Column == column)
                    return true;
            }
            return false;
        }
    }
}
