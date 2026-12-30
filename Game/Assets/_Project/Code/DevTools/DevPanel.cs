using System;
using System.Collections.Generic;
using Game.Core;
using Game.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.DevTools
{
    /// <summary>The frame rate in the top left corner. Touching it opens and closes the developer panel. Only in the Dev build profile.</summary>
    public sealed class DevPanel : MonoBehaviour
    {
        private const float k_CornerDp = 64;
        private const float k_BaselineDpi = 160;

        private GameRoot m_Game;
        private Overlay m_Overlay;
        private Measurement m_Measurement;
        private HeroClass m_Hero;
        private Element m_Element = Element.Poison;

        private static float DpScale => (Screen.dpi > 0 ? Screen.dpi : k_BaselineDpi) / k_BaselineDpi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var game = FindAnyObjectByType<GameRoot>();
            if (game == null)
                return;
            var panel = game.gameObject.AddComponent<DevPanel>();
            panel.m_Game = game;
            var measurement = new GameObject("Measurement");
            measurement.SetActive(false); // it starts when it is switched on
            panel.m_Measurement = measurement.AddComponent<Measurement>();
            panel.m_Measurement.enabled = false;
            panel.m_Measurement.Game = game;
            measurement.SetActive(true);
            panel.m_Overlay = game.gameObject.AddComponent<Overlay>();
            panel.m_Overlay.Measurement = panel.m_Measurement;
            panel.m_Overlay.Rows = panel.CreateRows();
#if UNITY_ANDROID && !UNITY_EDITOR
            // adb shell am start -n <package>/com.unity3d.player.UnityPlayerGameActivity --ez measure true, or --ei minutes 20
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            panel.m_Measurement.Minutes = intent.Call<int>("getIntExtra", "minutes", 0);
            panel.m_Measurement.enabled = panel.m_Measurement.Minutes > 0 || intent.Call<bool>("getBooleanExtra", "measure", false);
#endif
        }

        private void Update()
        {
            // drawing it costs time and memory, so a measurement runs without it
            m_Overlay.enabled = !m_Measurement.enabled;
            if (!m_Overlay.enabled)
                return;
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;
            Vector2 point = pointer.position.ReadValue();
            Rect safe = Screen.safeArea;
            var fromCorner = new Vector2(point.x - safe.xMin, safe.yMax - point.y);
            if (fromCorner.x < k_CornerDp * DpScale && fromCorner.y < k_CornerDp * DpScale)
                Show(!m_Overlay.IsOpen);
            else if (m_Overlay.IsOpen)
                m_Overlay.Press(fromCorner / DpScale);
        }

        private void Show(bool isOpen)
        {
            m_Overlay.IsOpen = isOpen;
            m_Game.IsInputOff = isOpen;
        }

        private List<(string, Action)[]> CreateRows()
        {
            var rows = new List<(string, Action)[]>
            {
                new (string, Action)[] { ("Warrior", () => Restart(HeroClass.Warrior, m_Element)), ("Rogue", () => Restart(HeroClass.Rogue, m_Element)) },
                new (string, Action)[] { ("Poison", () => Restart(m_Hero, Element.Poison)), ("Electricity", () => Restart(m_Hero, Element.Electricity)) }
            };
            for (int i = 0; i < Enemies.All.Count; i++)
            {
                int index = i;
                rows.Add(new (string, Action)[] { (Enemies.All[i].Id.ToString(), () => Restart(m_Hero, m_Element, index)) });
            }
            rows.Add(new (string, Action)[] { ("Win now", Win), ("Full energy", FillEnergy), ("+20 gold", AddGold) });
            rows.Add(new[] { Tempo(.75f), Tempo(1), Tempo(1.25f) });
            rows.Add(new (string, Action)[] { ("Measure 10 seconds", Measure) });
            return rows;
        }

        /// <summary>The one that is on stands in brackets.</summary>
        private (string, Action) Tempo(float speed)
        {
            string label = FormattableString.Invariant($"{speed}x");
            return (m_Game.Speed == speed ? $"[ {label} ]" : label, () =>
            {
                m_Game.Speed = speed;
                m_Overlay.Rows = CreateRows();
                Show(false);
            });
        }

        private void Restart(HeroClass hero, Element element, int enemy = 0)
        {
            m_Hero = hero;
            m_Element = element;
            m_Game.Play(new Run(hero, element, Seed()) { FightIndex = enemy });
            Show(false);
        }

        private void AddGold()
        {
            if (m_Game.Run == null)
                return;
            m_Game.Run.Gold += 20;
            m_Game.Refresh();
            Show(false);
        }

        private static uint Seed() => (uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue);

        private void Win()
        {
            if (m_Game.Fight == null)
                return;
            // a taken or destroyed key opens its lock, so this ends
            while (m_Game.Fight.Outcome == Outcome.None)
                m_Game.Fight.DestroyRandom(1);
            m_Game.Refresh();
            Show(false);
        }

        private void Measure()
        {
            m_Measurement.enabled = false;
            m_Measurement.Minutes = 0;
            m_Measurement.enabled = true;
            Show(false);
        }

        private void FillEnergy()
        {
            if (m_Game.Fight == null)
                return;
            foreach (CardType type in (CardType[])Enum.GetValues(typeof(CardType)))
                m_Game.Fight.GainEnergy(type, 20);
            m_Game.Refresh();
            Show(false);
        }

        /// <summary>Its own component, so that it can be switched off with its OnGUI.</summary>
        private sealed class Overlay : MonoBehaviour
        {
            private const float k_Interval = 0.5f;
            private const float k_Margin = 4;
            private const float k_Width = 260;
            private const float k_RowHeight = 40;
            private const float k_Gap = 6;

            private static readonly Color s_Button = new Color(.22f, .24f, .3f);

            private GUIStyle m_Centered;
            private GUIStyle m_Wrapped;
            private string m_FpsText = "";
            private float m_Clock;
            private int m_Frames;

            public List<(string label, Action action)[]> Rows { get; set; }
            public Measurement Measurement { get; set; }
            public bool IsOpen { get; set; }

            private void Awake()
            {
                useGUILayout = false; // it would allocate in every frame
                m_Centered = new GUIStyle { alignment = TextAnchor.MiddleCenter, fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                m_Wrapped = new GUIStyle { fontSize = 14, wordWrap = true, normal = { textColor = Color.white } };
            }

            private void Update()
            {
                m_Clock += Time.unscaledDeltaTime;
                m_Frames++;
                if (m_Clock < k_Interval)
                    return;
                m_FpsText = $"{m_Frames / m_Clock:0} fps";
                m_Clock = 0;
                m_Frames = 0;
            }

            /// <param name="point">From the upper left corner of the safe area, in dp. OnGUI itself gets no touches from the Input System.</param>
            public void Press(Vector2 point)
            {
                for (int i = 0; i < Rows.Count; i++)
                {
                    for (int k = 0; k < Rows[i].Length; k++)
                    {
                        if (!Area(i, k).Contains(point))
                            continue;
                        Rows[i][k].action();
                        return;
                    }
                }
            }

            private void OnGUI()
            {
                Rect safe = Screen.safeArea;
                GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax), Quaternion.identity, new Vector3(DpScale, DpScale, 1));
                if (!IsOpen)
                {
                    Fill(new Rect(k_Margin, k_Margin, k_CornerDp, 28), Color.black, m_FpsText);
                    return;
                }
                float bottom = Area(Rows.Count, 0).y;
                float result = Measurement.Result == "" ? 0 : 170;
                Fill(new Rect(k_Margin, k_Margin, k_Width + 2 * k_Gap, bottom + result - k_Margin), Color.black, "");
                Fill(new Rect(k_Margin, k_Margin, k_CornerDp, 28), s_Button, m_FpsText);
                for (int i = 0; i < Rows.Count; i++)
                {
                    for (int k = 0; k < Rows[i].Length; k++)
                        Fill(Area(i, k), s_Button, Rows[i][k].label);
                }
                GUI.Label(new Rect(k_Margin + k_Gap, bottom, k_Width, result), Measurement.Result, m_Wrapped);
            }

            private void Fill(Rect area, Color color, string text)
            {
                GUI.color = color;
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(area, text, m_Centered);
            }

            private Rect Area(int row, int index)
            {
                int count = row < Rows.Count ? Rows[row].Length : 1;
                float width = (k_Width - k_Gap * (count - 1)) / count;
                return new Rect(k_Margin + k_Gap + index * (width + k_Gap), k_CornerDp + row * (k_RowHeight + k_Gap), width, k_RowHeight);
            }
        }
    }
}
