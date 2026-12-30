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

        private readonly object[] m_Tick; // kept as arguments, so that a call makes no garbage here
        private readonly object[] m_Knock;
        private AndroidJavaObject m_Activity;
        private AndroidJavaObject m_View;
        private volatile bool m_HasFailed; // also set by Android's own thread

        public TouchFeedback()
        {
            m_Tick = new object[] { new AndroidJavaRunnable(() => Perform(k_ClockTick)) };
            m_Knock = new object[] { new AndroidJavaRunnable(() => Perform(k_LongPress)) };
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                m_Activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        public void Play(Buzz buzz)
        {
            if (m_HasFailed)
                return;
            try
            {
                m_Activity.Call("runOnUiThread", buzz == Buzz.Knock ? m_Knock : m_Tick);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void Perform(int constant)
        {
            if (m_HasFailed)
                return;
            try
            {
                if (m_View == null)
                {
                    using var window = m_Activity.Call<AndroidJavaObject>("getWindow");
                    m_View = window.Call<AndroidJavaObject>("getDecorView");
                }
                m_View.Call<bool>("performHapticFeedback", constant);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        /// <summary>Whatever it is, a vibration is not worth stopping the game. Nothing is tried again.</summary>
        private void Fail(Exception exception)
        {
            m_HasFailed = true;
            Debug.LogWarning($"No vibration on this phone: {exception.Message}");
        }
#else
        public void Play(Buzz buzz)
        {
        }
#endif
    }
}
