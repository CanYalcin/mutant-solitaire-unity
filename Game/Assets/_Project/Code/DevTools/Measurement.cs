using Game.Core;
using Game.Runtime;
using Unity.Profiling;
using UnityEngine;

namespace Game.DevTools
{
    /// <summary>
    /// Plays the last enemy by itself for ten seconds and watches the frames. The panel is closed meanwhile, because it
    /// costs time and memory itself.
    /// </summary>
    internal sealed class Measurement : MonoBehaviour
    {
        private const float k_Seconds = 10;
        private const float k_LongestStep = .1f; // loading must not eat the seconds before the start
        private const float k_Pause = .25f; // between two commands

        private ProfilerRecorder m_DrawCalls;
        private ProfilerRecorder m_Memory;
        private float m_Time;
        private float m_NextCommand;
        private float m_LongestFrame;
        private int m_Frames;
        private int m_LateFrames;
        private int m_Taken;
        private int m_TakenWithMemory;
        private bool m_HasTaken;
        private bool m_HasDrawn;
        private long m_MostDrawCalls;
        private long m_TakeMemory;
        private long m_DrawMemory;
        private long m_IdleMemory;

        public GameRoot Game { get; set; }
        public string Result { get; private set; } = "";

        private void OnEnable()
        {
            Game.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = Enemies.All.Count - 1 });
            Game.Fight.GainArmor(99);
            Game.Refresh();
            m_DrawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            m_Memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            m_Time = -3; // starting the app and a fight does not count
            m_NextCommand = 0;
            m_LongestFrame = m_Frames = m_LateFrames = m_Taken = m_TakenWithMemory = 0;
            m_HasTaken = m_HasDrawn = false;
            m_MostDrawCalls = m_TakeMemory = m_DrawMemory = m_IdleMemory = 0;
        }

        private void OnDisable()
        {
            m_DrawCalls.Dispose();
            m_Memory.Dispose();
        }

        private void Update()
        {
            m_Time += Mathf.Min(Time.unscaledDeltaTime, k_LongestStep);
            if (m_Time < 0)
                return;
            Count();
            if (m_Time >= k_Seconds)
                Finish();
            else if (m_Time >= m_NextCommand && !Game.IsBusy)
                Act();
        }

        private void Count()
        {
            m_Frames++;
            m_LongestFrame = Mathf.Max(m_LongestFrame, Time.unscaledDeltaTime);
            if (Time.unscaledDeltaTime > .025f)
                m_LateFrames++;
            m_MostDrawCalls = System.Math.Max(m_MostDrawCalls, m_DrawCalls.LastValue);
            // the value belongs to the last frame, as do the two flags
            long memory = m_Memory.LastValue;
            if (m_HasTaken)
            {
                m_TakeMemory = System.Math.Max(m_TakeMemory, memory);
                m_TakenWithMemory += memory > 0 ? 1 : 0;
            }
            else if (m_HasDrawn)
            {
                m_DrawMemory = System.Math.Max(m_DrawMemory, memory);
            }
            else
            {
                m_IdleMemory = System.Math.Max(m_IdleMemory, memory);
            }
            m_HasTaken = false;
            m_HasDrawn = Game.IsBusy; // its steps belong to it
        }

        private void Act()
        {
            m_NextCommand = m_Time + k_Pause;
            Fight fight = Game.Fight;
            for (int i = 0; i < fight.ColumnCount && !m_HasTaken; i++)
                m_HasTaken = fight.Take(i);
            if (m_HasTaken)
                m_Taken++;
            else
                m_HasDrawn = fight.UseElement() || fight.Draw();
            Game.ShowCommand();
        }

        private void Finish()
        {
            Result = $"{m_Frames / m_Time:0.0} fps, longest {m_LongestFrame * 1000:0.0} ms, {m_LateFrames} late, {m_MostDrawCalls} draw calls\n" +
                     $"memory: idle {m_IdleMemory} B, take {m_TakeMemory} B in {m_TakenWithMemory} of {m_Taken}, draw {m_DrawMemory} B";
            Debug.Log("Measured: " + Result);
            enabled = false;
        }
    }
}
