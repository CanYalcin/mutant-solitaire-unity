using System;
using System.Text;
using Game.Core;
using Game.Runtime;
using Unity.Profiling;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.DevTools
{
    /// <summary>
    /// Plays by itself and watches the frames: the last enemy for ten seconds, or whole runs with everything around them
    /// for as many minutes as wanted. The panel is closed meanwhile, because it costs time and memory itself. For the same
    /// reason nothing is written before the end.
    /// </summary>
    internal sealed class Measurement : MonoBehaviour
    {
        private const float k_ShortSeconds = 10;
        private const float k_LongestStep = .1f; // loading must not eat the seconds before the start
        private const float k_Pause = .25f; // between two commands
        private const float k_LateFrame = .025f;
        private const float k_MenuTime = 20; // random taps can get lost in the settings

        private readonly Part[] m_Parts = new Part[5];
        private readonly Frame[] m_Late = new Frame[40]; // the first ones
        private ProfilerRecorder m_DrawCalls;
        private ProfilerRecorder m_Memory;
        private ProfilerRecorder m_UsedMemory;
        private ProfilerRecorder m_HeapMemory; // stays reserved after a peak
        private ProfilerRecorder m_AllMemory; // of the process
        private int[] m_FramesByMinute;
        private float m_Seconds;
        private float m_Time;
        private float m_NextCommand;
        private float m_MenuSince;
        private int m_LateFrames;
        private int m_Collections;
        private int m_Runs;
        private int m_Fights;
        private Fight m_LastFight;
        private long m_MemoryAtStart;
        private long m_HeapAtStart;
        private long m_AllAtStart;
        private long m_MostDrawCalls;
        private Frame m_MostDrawCallsFrame; // it can be on time
        private long m_DrawCallsBefore; // the frame with the most
        private long m_DrawCallsAfter; // 0 when two frames were counted as one
        private long m_LastDrawCalls;
        private bool m_IsAfterMost;
        private Kind m_LastFrame;

        /// <summary>What a frame was busy with.</summary>
        private enum Kind
        {
            Waiting,
            Taking,
            Showing,
            Ending, // of a fight, up to the next screen
            Menu // also making the next fight
        }

        public GameRoot Game { get; set; }
        public string Result { get; private set; } = "";

        /// <summary>Whole runs for this long. 0 is the short measurement.</summary>
        public int Minutes { get; set; }

        private void OnEnable()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            m_Seconds = Minutes > 0 ? Minutes * 60 : k_ShortSeconds;
            m_FramesByMinute = new int[Mathf.CeilToInt(m_Seconds / 60)];
            Array.Clear(m_Parts, 0, m_Parts.Length);
            m_LastFight = null;
            m_LateFrames = m_Runs = m_Fights = 0;
            m_MostDrawCalls = 0;
            m_NextCommand = 0;
            m_LastFrame = Kind.Waiting;
            m_DrawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            m_Memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            m_UsedMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
            m_HeapMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Reserved Memory");
            m_AllMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            StartRun();
            m_Time = -3; // starting the app and a fight does not count
        }

        private void OnDisable()
        {
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            m_DrawCalls.Dispose();
            m_Memory.Dispose();
            m_UsedMemory.Dispose();
            m_HeapMemory.Dispose();
            m_AllMemory.Dispose();
        }

        private void Update()
        {
            bool isStarted = m_Time >= 0;
            m_Time += Mathf.Min(Time.unscaledDeltaTime, k_LongestStep);
            if (m_Time < 0)
                return;
            if (!isStarted)
            {
                m_Collections = GC.CollectionCount(0);
                m_MemoryAtStart = m_UsedMemory.LastValue;
                m_HeapAtStart = m_HeapMemory.LastValue;
                m_AllAtStart = m_AllMemory.LastValue;
                return;
            }
            Count();
            if (m_Time >= m_Seconds)
                Finish();
            else
                Play();
        }

        /// <summary>The time and the memory belong to the last frame.</summary>
        private void Count()
        {
            float seconds = Time.unscaledDeltaTime;
            long memory = m_Memory.LastValue;
            m_FramesByMinute[Mathf.Min((int)(m_Time / 60), m_FramesByMinute.Length - 1)]++;
            m_Parts[(int)m_LastFrame].Add(seconds, memory);
            var frame = new Frame { Kind = m_LastFrame, Time = m_Time, Seconds = seconds, Memory = memory, Heap = m_HeapMemory.LastValue };
            long drawCalls = m_DrawCalls.LastValue;
            if (m_IsAfterMost)
                m_DrawCallsAfter = drawCalls;
            m_IsAfterMost = drawCalls > m_MostDrawCalls;
            if (m_IsAfterMost)
            {
                m_MostDrawCalls = drawCalls;
                m_DrawCallsBefore = m_LastDrawCalls;
                m_MostDrawCallsFrame = frame;
            }
            m_LastDrawCalls = drawCalls;
            if (seconds <= k_LateFrame)
                return;
            if (m_LateFrames < m_Late.Length)
                m_Late[m_LateFrames] = frame;
            m_LateFrames++;
        }

        private void Play()
        {
            if (!Game.IsFighting)
            {
                m_LastFrame = Game.IsAtTable ? Kind.Ending : Kind.Menu;
                if (m_Time < m_NextCommand)
                    return;
                m_NextCommand = m_Time + k_Pause;
                if (m_Time - m_MenuSince > k_MenuTime)
                    StartRun();
                else
                    Game.TapAnywhere(new Vector2(Random.value, Random.value));
                return;
            }
            m_MenuSince = m_Time;
            if (Game.Fight != m_LastFight)
            {
                m_LastFight = Game.Fight;
                m_Fights++;
                Game.TurnOnSoundAndVibration();
                m_Runs += Game.Fight.Run.FightIndex == 0 ? 1 : 0;
            }
            m_LastFrame = Game.IsBusy ? Kind.Showing : Kind.Waiting;
            if (m_Time < m_NextCommand || Game.IsBusy)
                return;
            m_NextCommand = m_Time + k_Pause;
            m_LastFrame = Act(Game.Fight);
            Game.ShowCommand();
        }

        private void StartRun()
        {
            m_MenuSince = m_Time;
            if (Minutes > 0)
            {
                Game.Play(new Run((HeroClass)Random.Range(0, 2), Random.value < .5f ? Element.Poison : Element.Electricity, (uint)Random.Range(0, int.MaxValue)));
                return;
            }
            Game.Play(new Run(HeroClass.Warrior, Element.Poison, 1) { FightIndex = Enemies.All.Count - 1 });
            Game.Fight.GainArmor(99);
            Game.Refresh();
        }

        /// <summary>One command, chosen without any memory of its own, because that would be counted too.</summary>
        private static Kind Act(Fight fight)
        {
            for (int i = 0; i < fight.ColumnCount; i++)
            {
                if (fight.Take(i))
                    return Kind.Taking;
            }
            if (fight.UseElement() || Cast(fight))
                return Kind.Showing;
            fight.Draw();
            return Kind.Showing;
        }

        private static bool Cast(Fight fight)
        {
            for (int i = 0; i < fight.Run.Skills.Count; i++)
            {
                SkillId id = fight.Run.Skills[i];
                if (!fight.CanCast(id))
                    continue;
                if (!Skills.Get(id).NeedsTarget)
                    return fight.Cast(id);
                for (int column = 0; column < fight.ColumnCount; column++)
                {
                    if (fight.CanTarget(id, column))
                        return fight.Cast(id, column);
                }
            }
            return false;
        }

        private void Finish()
        {
            int frames = 0;
            foreach (Part part in m_Parts)
                frames += part.Frames;
            var text = new StringBuilder();
            text.AppendLine(FormattableString.Invariant($"{frames / m_Time:0.0} fps, {m_LateFrames} of {frames} late, {m_MostDrawCalls} draw calls"));
            for (int i = 0; i < m_Parts.Length; i++)
                text.AppendLine($"{(Kind)i}: {m_Parts[i]}");
            string summary = text.ToString();
            Debug.Log("Measured: " + summary);
            Debug.Log(FormattableString.Invariant($"Measured: {m_Runs} runs, {m_Fights} fights, {GC.CollectionCount(0) - m_Collections} garbage collections, used memory {m_MemoryAtStart / 1024} KB at the start, {m_UsedMemory.LastValue / 1024} KB at the end"));
            Debug.Log(FormattableString.Invariant($"Measured: reserved for it {m_HeapAtStart / 1024} KB and {m_HeapMemory.LastValue / 1024} KB, whole process {m_AllAtStart / 1024} KB and {m_AllMemory.LastValue / 1024} KB"));
            Debug.Log($"Measured: {m_DrawCallsBefore}, {m_MostDrawCalls}, {m_DrawCallsAfter} draw calls in a row, {m_MostDrawCallsFrame}");
            Debug.Log("Measured: frames by minute " + string.Join(" ", m_FramesByMinute));
            for (int i = 0; i < Mathf.Min(m_LateFrames, m_Late.Length); i++)
                Debug.Log("Measured: late " + m_Late[i]);
            Result = summary;
            Debug.Log("Measured: end");
            enabled = false;
        }

        private struct Part
        {
            private float m_Longest;
            private int m_WithMemory;
            private long m_MostMemory;
            private long m_AllMemory;

            public int Frames { get; private set; }

            public void Add(float seconds, long memory)
            {
                Frames++;
                m_Longest = Mathf.Max(m_Longest, seconds);
                m_WithMemory += memory > 0 ? 1 : 0;
                m_MostMemory = Math.Max(m_MostMemory, memory);
                m_AllMemory += memory;
            }

            public override string ToString() => FormattableString.Invariant($"{Frames} frames, longest {m_Longest * 1000:0.0} ms, {m_WithMemory} with memory, most {m_MostMemory} B, all {m_AllMemory} B");
        }

        private struct Frame
        {
            public Kind Kind;
            public float Time;
            public float Seconds;
            public long Memory;
            public long Heap;

            public override string ToString() => FormattableString.Invariant($"{Kind} after {Time:0.0} s: {Seconds * 1000:0.0} ms, {Memory} B, heap {Heap / 1024} KB");
        }
    }
}
