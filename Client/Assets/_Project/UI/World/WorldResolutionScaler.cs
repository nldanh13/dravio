using Dravio.Domain.Presenters;
using Dravio.UI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    /// <summary>
    /// Co giãn độ phân giải động (DRS) cho riêng camera đảo: 100 → 90 → 85 → 75% khi tụt khung hoặc máy nóng,
    /// theo <see cref="ResolutionPolicy"/>. Mọi Canvas là Screen Space Overlay nên chữ và nút vẫn vẽ ở 100%.
    /// Dùng Camera.allowDynamicResolution + ScalableBufferManager của pipeline built-in; chỉ có tác dụng trên API
    /// đồ họa hỗ trợ dynamic resolution (Android: Vulkan). Trên GLES, lớp này không làm gì và giữ 100%.
    /// Tắt bằng Cài đặt › Hiển thị › Tự điều chỉnh hiệu năng.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WorldResolutionScaler : MonoBehaviour
    {
        const float SampleSeconds = 1f, ThermalSeconds = 10f;
        readonly ResolutionPolicy _policy = new ResolutionPolicy();
        Camera _camera;
        bool _supported, _suspended;
        float _frames, _elapsed, _headroom = float.NaN, _nextThermal;

        public float Scale => _policy.Scale;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _supported = Supported(SystemInfo.graphicsDeviceType);
            if (_supported) _camera.allowDynamicResolution = true;
        }

        static bool Supported(GraphicsDeviceType api) =>
            api == GraphicsDeviceType.Vulkan || api == GraphicsDeviceType.Metal || api == GraphicsDeviceType.Direct3D12;

        void Update()
        {
            if (!_supported) return;
            if (Dravio.Core.SimulationGate.Frozen || !Application.isFocused)
            {
                _frames = _elapsed = 0;
                _suspended = true;
                return;
            }
            if (_suspended)
            {
                _suspended = false;
                _policy.Suspend(Time.realtimeSinceStartupAsDouble);
                return;
            }
            if (!SettingsStore.Current.AutoPerformance)
            {
                if (_policy.Scale != 1f) Apply(1f);
                _policy.Reset();
                _frames = _elapsed = 0;
                return;
            }
            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < SampleSeconds) return;
            double frameMs = _elapsed * 1000.0 / _frames;
            _frames = _elapsed = 0;
            if (Time.unscaledTime >= _nextThermal)
            {
                _nextThermal = Time.unscaledTime + ThermalSeconds;
                _headroom = ThermalHeadroom();
            }
            int fps = Application.targetFrameRate > 0 ? Application.targetFrameRate : 30;
            bool enabled = SettingsStore.Current.AutoPerformance;
            if (_policy.Tick(Time.realtimeSinceStartupAsDouble, frameMs, 1000.0 / fps, _headroom, enabled))
                Apply(_policy.Scale);
        }

        static void Apply(float scale) => ScalableBufferManager.ResizeBuffers(scale, scale);

        void OnDisable()
        {
            if (_supported) Apply(1f);
            _policy.Reset();
            _suspended = false;
            _frames = _elapsed = _nextThermal = 0;
            _headroom = float.NaN;
        }

        /// <summary>PowerManager.getThermalHeadroom (Android 11+); NaN nếu máy không hỗ trợ.</summary>
        static float ThermalHeadroom()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") < 30) return float.NaN;
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var power = activity.Call<AndroidJavaObject>("getSystemService", "power");
                return power.Call<float>("getThermalHeadroom", 10);
            }
            catch (AndroidJavaException) { return float.NaN; }
#else
            return float.NaN;
#endif
        }
    }
}
