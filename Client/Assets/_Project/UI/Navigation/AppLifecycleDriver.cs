using Dravio.Core;
using Dravio.Domain.Presenters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Single owner of OnApplicationPause/OnApplicationFocus side effects for the whole app
    /// (MOBILE-PATCHING-LIFECYCLE.md §4). Screens keep their own local reactions (cancel a drag,
    /// pause a replay); this component handles the process-wide ones:
    /// freeze client-only simulation, drop CPU/GPU to near zero, mute audio, and on resume
    /// re-read server time and state before the player can write again.
    /// </summary>
    public sealed class AppLifecycleDriver : MonoBehaviour
    {
        public AppLifecycle Lifecycle { get; private set; }
        CommandBus _bus;

        public static AppLifecycleDriver Attach(GameObject host)
        {
            var d = host.GetComponent<AppLifecycleDriver>();
            return d != null ? d : host.AddComponent<AppLifecycleDriver>();
        }

        public void Bind(CommandBus bus)
        {
            _bus = bus;
#if UNITY_ANDROID && DRAVIO_ANDROID_STAGING && !UNITY_EDITOR
            _bus?.CampaignPresence(Lifecycle.Presence == AppPresence.Foreground);
#endif
        }

        void Awake()
        {
            Lifecycle = new AppLifecycle(() => Time.realtimeSinceStartupAsDouble);
            Lifecycle.Changed += Apply;
            Lifecycle.Resumed += OnResumed;
            // Mobile players must not keep simulating behind another app. Desktop keeps the
            // existing behaviour so a second window or an alt-tab does not stall a session.
            if (Application.isMobilePlatform) Application.runInBackground = false;
        }

        void OnDestroy()
        {
            if (Lifecycle == null) return;
            Lifecycle.Changed -= Apply;
            Lifecycle.Resumed -= OnResumed;
            SimulationGate.Frozen = false;
        }

        void Update() => Lifecycle.Tick();

        void OnApplicationFocus(bool focused) =>
            Lifecycle.Focus(focused, !focused && TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible);

        void OnApplicationPause(bool paused) => Lifecycle.Pause(paused);

        void Apply(AppPresence presence)
        {
            bool foreground = presence == AppPresence.Foreground;
            SimulationGate.Frozen = !foreground;
#if UNITY_ANDROID && DRAVIO_ANDROID_STAGING && !UNITY_EDITOR
            _bus?.CampaignPresence(foreground);
#endif
            AudioListener.pause = !foreground;
            Application.targetFrameRate = Lifecycle.TargetFps(SettingsPresenter.TargetFps(SettingsStore.Current));
            OnDemandRendering.renderFrameInterval = Lifecycle.RenderInterval;
        }

        void OnResumed(AppResume resume)
        {
            if (resume.Resync) _bus?.ResumeFromBackground();
        }
    }
}
