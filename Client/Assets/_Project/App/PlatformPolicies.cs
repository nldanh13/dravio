using Dravio.Core;
using Dravio.Core.Text;
using UnityEngine;

namespace Dravio.App
{
    /// <summary>
    /// Chính sách nền tảng áp trước khi nạp scene: văn hóa Invariant cho mọi chuyển đổi chuỗi, số, ngày giờ
    /// (<see cref="CulturePolicy"/>) và bộ điều khiển ngủ màn hình theo ngữ cảnh (<see cref="ScreenWake"/>).
    /// </summary>
    static class PlatformPolicies
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            CulturePolicy.Apply();
            if (Object.FindAnyObjectByType<ScreenWakeDriver>() != null) return;
            var go = new GameObject("ScreenWake");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<ScreenWakeDriver>();
        }
    }

    /// <summary>Áp <see cref="ScreenWake"/> vào <c>Screen.sleepTimeout</c>, chỉ ghi khi đổi trạng thái.</summary>
    [DefaultExecutionOrder(10000)]
    sealed class ScreenWakeDriver : MonoBehaviour
    {
        bool? _awake;

        void LateUpdate()
        {
            bool awake = ScreenWake.ShouldKeepAwake(Time.unscaledTime);
            if (_awake == awake) return;
            _awake = awake;
            Screen.sleepTimeout = awake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        void OnApplicationPause(bool paused)
        {
            // Khi quay lại app, áp lại theo ngữ cảnh mới thay vì tin giá trị cũ.
            if (!paused) _awake = null;
        }

        void OnDestroy()
        {
            if (_awake == true) Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }
    }
}
