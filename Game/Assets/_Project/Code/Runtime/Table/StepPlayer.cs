using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Runtime
{
    /// <summary>
    /// Plays the events of a turn, a skill or the element one after another. Each one starts with something on its way
    /// (its lead), then it lands and changes what is shown, then there is a moment to see it (its tail).
    /// </summary>
    internal sealed class StepPlayer
    {
        private const float k_HurryFactor = 6;

        /// <summary>To read the card of the enemy. Twice as long for a card that is new to the player.</summary>
        private const float k_ReadTime = .35f;

        private const float k_BurstTime = .9f; // for many equal steps in a row

        private readonly Action<FightEvent, float> m_Start;
        private readonly Action<FightEvent> m_Land;
        private readonly Action m_End;
        private readonly List<FightEvent> m_Steps = new List<FightEvent>(64);
        private readonly HashSet<EnemyCard> m_Read = new HashSet<EnemyCard>();
        private int m_Index;
        private float m_Time;
        private float m_Lead;
        private float m_Tail;
        private bool m_IsStarted;
        private bool m_IsLanded;
        private bool m_IsHurried;

        /// <param name="start">Gets the event and its lead.</param>
        /// <param name="end">After the last step.</param>
        public StepPlayer(Action<FightEvent, float> start, Action<FightEvent> land, Action end)
        {
            m_Start = start;
            m_Land = land;
            m_End = end;
        }

        public bool IsBusy => m_Steps.Count > 0;

        /// <summary>How much faster everything moves while the player already wants to go on.</summary>
        public float Speed => m_IsHurried ? k_HurryFactor : 1;

        public void Play(IReadOnlyList<FightEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
                m_Steps.Add(events[i]);
            Tick(0);
        }

        public void Hurry() => m_IsHurried = IsBusy;

        public void Clear()
        {
            m_Steps.Clear();
            m_Index = 0;
            m_Time = 0;
            m_IsStarted = m_IsLanded = m_IsHurried = false;
        }

        /// <summary>A new run is played by somebody who may not know the cards.</summary>
        public void Forget() => m_Read.Clear();

        public void Tick(float seconds)
        {
            m_Time += seconds;
            while (IsBusy)
            {
                FightEvent step = m_Steps[m_Index];
                if (!m_IsStarted)
                {
                    m_IsStarted = true;
                    (m_Lead, m_Tail) = TimesOf(step);
                    m_Start(step, m_Lead);
                }
                if (!m_IsLanded && m_Time >= m_Lead)
                {
                    m_IsLanded = true;
                    m_Land(step);
                }
                if (m_Time < m_Lead + m_Tail)
                    return;
                m_Time -= m_Lead + m_Tail;
                m_IsStarted = m_IsLanded = false;
                m_Index++;
                if (m_Index < m_Steps.Count)
                    continue;
                Clear();
                m_End();
            }
            m_Time = 0;
        }

        private (float lead, float tail) TimesOf(in FightEvent step)
        {
            switch (step.Kind)
            {
                case FightEventKind.CardDrawn:
                    return (0, .12f);
                case FightEventKind.EnemyPlayed:
                    return (0, m_Read.Add(step.EnemyCard) ? 2 * k_ReadTime : k_ReadTime);
                case FightEventKind.ChargeReleased:
                    return (0, k_ReadTime);
                case FightEventKind.EnemySkipped:
                case FightEventKind.ChargeTicked:
                    return (0, .3f);
                case FightEventKind.ChargeStarted:
                case FightEventKind.NextHitStronger:
                case FightEventKind.NothingHappened:
                case FightEventKind.GuardUsed:
                case FightEventKind.GuardGained:
                    return (0, .2f);
                case FightEventKind.Blocked:
                    return (.2f, .05f);
                case FightEventKind.Hurt:
                    // what the shield lets through goes on from there
                    return (m_Index > 0 && m_Steps[m_Index - 1].Kind == FightEventKind.Blocked ? .08f : .2f, .15f);
                case FightEventKind.GoldTaken:
                case FightEventKind.EnergyTaken:
                    return (0, .35f);
                case FightEventKind.SkillsBanned:
                    return (0, .3f);
                case FightEventKind.ColumnLocked:
                    return (0, .18f);
                case FightEventKind.KeyPlaced:
                    return (.2f, .05f);
                case FightEventKind.CardAdded:
                    return (0, Math.Min(.1f, k_BurstTime / 2 / Count(step.Kind)));
                case FightEventKind.CardChanged when !IsAimed():
                    return (0, .05f);
                case FightEventKind.CardChanged:
                case FightEventKind.CardDestroyed:
                    float time = Math.Min(.25f, k_BurstTime / Count(step.Kind));
                    return (time * .75f, time * .25f);
                case FightEventKind.SkillUsed:
                    return (0, .15f);
                case FightEventKind.ElementUsed:
                    return (0, .1f);
                case FightEventKind.Healed:
                case FightEventKind.ArmorGained:
                case FightEventKind.NextFitsAnything:
                case FightEventKind.FutureShown:
                case FightEventKind.ChargeDelayed:
                case FightEventKind.CardMovedBack:
                    return (.2f, .1f);
                default:
                    return (0, 0);
            }
        }

        /// <summary>Whether something flies to each changed card. Otherwise all front cards change in a row.</summary>
        private bool IsAimed() =>
            m_Steps[0].Kind == FightEventKind.ElementUsed || m_Steps[0].Kind == FightEventKind.SkillUsed && m_Steps[0].Id != (int)SkillId.ShuffleAndHope;

        private int Count(FightEventKind kind)
        {
            int count = 0;
            foreach (FightEvent step in m_Steps)
            {
                if (step.Kind == kind)
                    count++;
            }
            return count;
        }
    }
}
