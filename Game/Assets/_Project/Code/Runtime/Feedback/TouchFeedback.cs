#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;
#endif

namespace Game.Runtime
{
    /// <summary>
    /// Android's own small vibrations. They need no permission and respect the setting of the phone. A phone where
    /// they fail plays on without them.
    /// </summary>
    internal sealed class TouchFeedback
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // android.view.HapticFeedbackConstants
        private const int k_LongPress = 0;
        private const int k_ClockTick = 4;

        private readonly AndroidJavaRunnable m_Tick;
        private readonly AndroidJavaRunnable m_Knock;
        private AndroidJavaObject m_Activity;
        private AndroidJavaObject m_View;
        private volatile bool m_HasFailed; // also set by Android's own thread

        public TouchFeedback()
        {
            m_Tick = () => Try(() => Perform(k_ClockTick));
            m_Knock = () => Try(() => Perform(k_LongPress));
            Try(() =>
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                m_Activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            });
        }

        public void Play(Buzz buzz) => Try(() => m_Activity.Call("runOnUiThread", buzz == Buzz.Knock ? m_Knock : m_Tick));

        private void Perform(int constant)
        {
            if (m_View == null)
            {
                using var window = m_Activity.Call<AndroidJavaObject>("getWindow");
                m_View = window.Call<AndroidJavaObject>("getDecorView");
            }
            m_View.Call<bool>("performHapticFeedback", constant);
        }

        /// <summary>After the first failure nothing is tried again.</summary>
        private void Try(Action action)
        {
            if (m_HasFailed)
                return;
            try
            {
                action();
            }
            catch (Exception exception) // whatever it is, a vibration is not worth stopping the game
            {
                m_HasFailed = true;
                Debug.LogWarning($"No vibration on this phone: {exception.Message}");
            }
        }
#else
        public void Play(Buzz buzz)
        {
        }
#endif
    }
}
