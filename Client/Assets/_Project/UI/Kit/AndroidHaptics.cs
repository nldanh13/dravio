using Dravio.Core;
using UnityEngine;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Gắn <see cref="Haptics.Sink"/> trên Android: View.performHapticFeedback trên luồng UI của Activity.
    /// Dùng hằng HapticFeedbackConstants nên tôn trọng cài đặt "phản hồi chạm" của hệ điều hành và không cần
    /// quyền VIBRATE. Không dùng Handheld.Vibrate(). Lỗi JNI đầu tiên tắt hẳn rung cho phiên, không ném lên game.
    /// </summary>
    public static class AndroidHaptics
    {
        // android.view.HapticFeedbackConstants
        const int LongPress = 0, ClockTick = 4, ContextClick = 6, Confirm = 16;

        /// <summary>Hằng Android cho từng mức; CONFIRM chỉ có từ API 30.</summary>
        public static int Constant(HapticKind kind, int sdk)
        {
            switch (kind)
            {
                case HapticKind.Tick: return ClockTick;
                case HapticKind.Heavy: return LongPress;
                default: return sdk >= 30 ? Confirm : ContextClick;
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _activity;
        static int _sdk;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    _activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (_activity != null) Haptics.Sink = Perform;
            }
            catch (AndroidJavaException) { Haptics.Sink = null; }
        }

        static void Perform(HapticKind kind)
        {
            int constant = Constant(kind, _sdk);
            try
            {
                _activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using (var window = _activity.Call<AndroidJavaObject>("getWindow"))
                        using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                            view.Call<bool>("performHapticFeedback", constant);
                    }
                    catch (AndroidJavaException) { Haptics.Sink = null; }
                }));
            }
            catch (AndroidJavaException) { Haptics.Sink = null; }
        }
#endif
    }
}
