using UnityEngine;

namespace Game.Runtime
{
    /// <summary>Something grows for a moment to be noticed.</summary>
    internal struct Pulse
    {
        private const float k_Time = .25f;
        private const float k_Growth = .28f;

        private float m_Left;

        public bool IsRunning => m_Left > 0;

        public float Scale => m_Left > 0 ? 1 + k_Growth * Mathf.Sin(Mathf.PI * m_Left / k_Time) : 1;

        public void Start() => m_Left = k_Time;

        public void Tick(float seconds) => m_Left -= seconds;
    }
}
