using Game.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.DevTools
{
    /// <summary>Developer panel, opened and closed by touching the top left corner. Only in the Dev build profile.</summary>
    public sealed class DevPanel : MonoBehaviour
    {
        private const float k_CornerDp = 64;
        private const float k_BaselineDpi = 160;

        private Overlay m_Overlay;

        private static float DpScale => (Screen.dpi > 0 ? Screen.dpi : k_BaselineDpi) / k_BaselineDpi;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var game = FindAnyObjectByType<GameRoot>();
            if (game == null)
                return;
            var panel = game.gameObject.AddComponent<DevPanel>();
            panel.m_Overlay = game.gameObject.AddComponent<Overlay>();
            panel.m_Overlay.enabled = false;
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;
            Vector2 point = pointer.position.ReadValue();
            Rect safe = Screen.safeArea;
            float corner = k_CornerDp * DpScale;
            if (point.x - safe.xMin < corner && safe.yMax - point.y < corner)
                m_Overlay.enabled = !m_Overlay.enabled;
        }

        /// <summary>Its own component, so that a closed panel has no OnGUI that would disturb measurements.</summary>
        private sealed class Overlay : MonoBehaviour
        {
            private const float k_Interval = 0.5f;

            private float m_Clock;
            private int m_Frames;
            private float m_Fps;

            private void Update()
            {
                m_Clock += Time.unscaledDeltaTime;
                m_Frames++;
                if (m_Clock < k_Interval)
                    return;
                m_Fps = m_Frames / m_Clock;
                m_Clock = 0;
                m_Frames = 0;
            }

            private void OnGUI()
            {
                Rect safe = Screen.safeArea;
                GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax), Quaternion.identity, new Vector3(DpScale, DpScale, 1));
                GUI.Box(new Rect(8, k_CornerDp, 120, 28), $"{m_Fps:0.0} fps");
            }
        }
    }
}
