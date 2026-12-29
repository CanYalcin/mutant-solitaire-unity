using Unity.Scripting.LifecycleManagement;

namespace Game.Runtime
{
    /// <summary>Whether the player has switched animations off for the whole phone. Then nothing slams, slides or shakes much.</summary>
    [NoAutoStaticsCleanup] // every start asks again
    internal static class MotionSetting
    {
        public static bool IsReduced { get; set; }

        /// <summary>There is no other sign of it on Android than the length of the system animations.</summary>
        public static void AskPhone()
        {
            IsReduced = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity");
            using var resolver = activity.Call<UnityEngine.AndroidJavaObject>("getContentResolver");
            using var settings = new UnityEngine.AndroidJavaClass("android.provider.Settings$Global");
            IsReduced = settings.CallStatic<float>("getFloat", resolver, "animator_duration_scale", 1f) == 0;
#endif
        }
    }
}
