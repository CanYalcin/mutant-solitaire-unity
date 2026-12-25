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
    internal sealed class FightScreen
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

        private readonly TableView m_Table;
        private readonly EnemyView m_Enemy;
        private readonly PlayerView m_Player;
        private readonly HintView m_Hint;
        private readonly StepPlayer m_Steps;
        private readonly SpriteRenderer m_ResultPanel;
        private readonly TextMeshPro m_Result;
        private ShownFight m_Shown;
        private TableLayout m_Layout;
        private float m_StageHeight;
        private SkillId? m_Aimed;
        private int m_Held = -1; // the skill slot under the finger
        private float m_HeldTime;
        private float m_ResultAge;
        private float m_Age; // of the fight
        private Spot m_LastSpot;
        private int m_LastIndex;
        private float m_SinceTap;
        private int m_NewColumn = -1; // its front card has just come to the front
        private Spot m_WaitingSpot; // of a tap that came while something was still being shown
        private int m_WaitingIndex;
        private Card m_WaitingCard;
        private int m_WaitingRank;

        public FightScreen(Painter painter)
        {
            m_Table = new TableView(painter);
            m_Enemy = new EnemyView(painter);
            m_Player = new PlayerView(painter);
            m_Hint = new HintView(painter);
            m_Steps = new StepPlayer(Start, Land, Draw);
            m_ResultPanel = painter.Picture("Result", painter.Art.Bubble, Order.Hint);
            m_ResultPanel.drawMode = SpriteDrawMode.Sliced;
            m_ResultPanel.size = new Vector2(250, 96);
            m_Result = painter.Text("Result Text", 27, Order.HintText, m_ResultPanel.transform);
            m_Result.lineSpacing = -30;
        }

        public Fight Fight { get; private set; }

        /// <summary>The player has seen the result and wants to go on.</summary>
        public bool IsDone { get; private set; }

        /// <summary>The last command is still being shown.</summary>
        public bool IsBusy => m_Steps.IsBusy;

        /// <summary>The skill that waits for a column.</summary>
        internal SkillId? Aimed => m_Aimed;

        internal ShownFight Shown => m_Shown;
        internal HintView Hint => m_Hint;
        internal TableView Table => m_Table;
        internal EnemyView Enemy => m_Enemy;
        internal TableLayout Layout => m_Layout;

        public void Begin(Fight fight)
        {
            if (fight.Run != Fight?.Run)
                m_Steps.Forget();
            Fight = fight;
            IsDone = false;
            m_Aimed = null;
            m_Age = m_SinceTap = 0;
            m_LastSpot = Spot.Nothing;
            m_NewColumn = -1;
            LetGo();
            m_Layout = new TableLayout(m_StageHeight, fight.ColumnCount);
            Refresh();
        }

        /// <summary>The stage has another size.</summary>
        public void Resize(float stageHeight)
        {
            m_StageHeight = stageHeight;
            if (Fight == null)
                return;
            LetGo();
            m_Layout = new TableLayout(stageHeight, Fight.ColumnCount);
            Draw();
        }

        /// <summary>After a change of the fight that no command has made.</summary>
        public void Refresh()
        {
            m_Steps.Clear();
            m_WaitingSpot = Spot.Nothing;
            m_ResultAge = 0;
            m_Shown = new ShownFight(Fight);
            Draw();
        }

        /// <summary>Shows what the last command did. Taking and swapping cards never makes anybody wait.</summary>
        public void Play()
        {
            if (Fight.Events[0].Kind != FightEventKind.CardTaken && Fight.Events[0].Kind != FightEventKind.SpareSwapped)
            {
                m_Steps.Play(Fight.Events);
                return;
            }
            for (int i = 0; i < Fight.Events.Count; i++)
                m_Shown.Apply(Fight.Events[i]);
            Draw();
        }

        private void Start(FightEvent happened, float lead) => m_Enemy.Hear(happened, m_Layout);

        private void Land(FightEvent happened)
        {
            m_Shown.Apply(happened);
            Draw();
        }

        internal void Draw()
        {
            m_Table.Show(m_Shown, m_Layout, m_Aimed);
            m_Enemy.Show(m_Shown, m_Layout);
            m_Player.Show(m_Shown, m_Layout, m_Aimed, !IsBusy);
            bool isOver = m_ResultAge >= EndTime;
            if (isOver && !m_ResultPanel.enabled)
                m_Result.text = $"{Texts.Outcome(Fight.Run)}\n{Texts.GoOn}";
            m_ResultPanel.enabled = m_Result.enabled = isOver;
            m_ResultPanel.transform.localPosition = new Vector2(0, m_Layout.Element.yMax + 60);
        }

        public void Tick(float seconds)
        {
            float shownSeconds = seconds * m_Steps.Speed;
            m_Steps.Tick(shownSeconds);
            m_Table.Tick(shownSeconds);
            m_Player.Tick(shownSeconds);
            m_Age += seconds;
            m_SinceTap += seconds;
            if (!IsBusy)
                Continue(seconds);
            if (m_Held < 0)
                return;
            bool wasTap = m_HeldTime < HoldTime;
            m_HeldTime += seconds;
            if (wasTap && m_HeldTime >= HoldTime)
                m_Hint.Show(Fight, m_Layout, m_Held);
        }

        public void Press(Vector2 point)
        {
            LetGo();
            if (m_Age < DoubleTapTime)
                return; // the tap that closed the last result
            (Spot spot, int index) = Find(point);
            bool isDoubleTap = m_SinceTap < DoubleTapTime && spot == m_LastSpot && index == m_LastIndex;
            // quick taps on cards are normal play, but nobody can want a card that was closed or covered a moment ago
            if (isDoubleTap && spot != Spot.Nothing && (spot != Spot.Column || index == m_NewColumn))
                return;
            m_Steps.Hurry();
            if (Fight.Outcome != Outcome.None)
            {
                IsDone = m_ResultAge >= EndTime + ResultTime;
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
                m_WaitingCard = spot == Spot.Column ? m_Shown.Column(index)[^1] : null;
                m_WaitingRank = m_WaitingCard is { IsOpen: true } ? m_WaitingCard.Rank : 0; // nobody can want a closed card
                return;
            }
            if (spot == Spot.Skill)
                Use(index);
            else if (m_Aimed.HasValue)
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
                    Draw();
                return;
            }
            Spot spot = m_WaitingSpot;
            m_WaitingSpot = Spot.Nothing;
            if (spot == Spot.Nothing)
                return;
            if (spot == Spot.Column)
            {
                // nobody can want a card that was not there yet when the finger came down
                IReadOnlyList<Card> cards = m_Shown.Column(m_WaitingIndex);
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
            int column = m_Table.ColumnAt(point, m_Layout);
            if (column >= 0)
                return (Spot.Column, column);
            if (TableLayout.Touch(m_Layout.Deck).Contains(point))
                return (Spot.Deck, -1);
            if (TableLayout.Touch(m_Layout.Element).Contains(point))
                return (Spot.Element, -1);
            bool isSpare = Fight.Spare != null && TableLayout.Touch(m_Layout.Spare).Contains(point);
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
                Play();
            }
            else if (spot == Spot.Column)
            {
                m_Table.Shake(column);
            }
            else if (spot == Spot.Spare)
            {
                m_Table.Shake(m_Shown.Spare);
            }
        }

        private int SkillAt(Vector2 point)
        {
            for (int i = 0; i < Fight.Run.Skills.Count; i++)
            {
                if (m_Layout.Skill(i).Contains(point))
                    return i;
            }
            return -1;
        }

        private void Use(int slot)
        {
            SkillId id = Fight.Run.Skills[slot];
            bool wasAimed = m_Aimed == id;
            m_Aimed = null;
            if (!wasAimed)
            {
                if (!Fight.CanCast(id))
                    m_Player.ShakeSkill(slot);
                else if (Skills.Get(id).NeedsTarget)
                    m_Aimed = id;
                else if (Fight.Cast(id))
                    Play();
            }
            Draw();
        }

        /// <summary>A tap beside the cards takes the skill back.</summary>
        private void Aim(int column)
        {
            if (column >= 0 && !Fight.CanTarget(m_Aimed.Value, column))
            {
                m_Table.Shake(column);
                return;
            }
            if (column >= 0)
            {
                Fight.Cast(m_Aimed.Value, column);
                Play();
                m_NewColumn = column;
            }
            m_Aimed = null;
            Draw();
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
