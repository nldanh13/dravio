using System.IO;
using Dravio.Core;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.App
{
    /// <summary>
    /// One desktop entry point. A configured integration server stays isolated
    /// and an invalid connection never creates or replaces a personal island.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<UiRoot>() != null) return;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Object.FindAnyObjectByType<IslandStartup>() != null) return;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Object.FindAnyObjectByType<AndroidConnectionBlockedView>() != null) return;
#endif
#if UNITY_EDITOR
            if (Object.FindAnyObjectByType<LocalTutorialGameView>() != null) return;
#endif
            // Test PlayMode tự dựng UiRoot với kho giả riêng; không khởi động bản demo trong scene của test runner.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;
            Build();
        }

        internal static void Build()
        {
            ApplyLandscape();
            // Establish audio before any loading screen or cue, even in local
            // or blocked Android routes. A borrowed main camera is left intact.
            var main = MainAudioListener.GetOrCreate(out bool createdCamera);
            if (createdCamera) main.backgroundColor = Dravio.UI.Screens.BootFrame.Background;
            WorldCatalog.PreviewEnabled = false;
            Dravio.UI.Theme.Skin.ShowSlotNames = false;
#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
            BuildCampaign();
#elif UNITY_ANDROID && !UNITY_EDITOR
            BuildAndroid();
#elif UNITY_EDITOR
            var mode = System.Environment.GetEnvironmentVariable("DRAVIO_EDITOR_MODE");
            var descriptor = System.Environment.GetEnvironmentVariable("DRAVIO_EDITOR_CONNECTION");
            if (string.IsNullOrEmpty(mode) && string.IsNullOrEmpty(descriptor)) BuildCampaign();
            else BuildLocal(EditorLaunchPolicy.Select(mode, descriptor));
#elif UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
            BuildCampaign();
#else
            Debug.LogWarning("[Dravio] No approved player transport for this platform.");
#endif
        }

        /// <summary>
        /// Camera, chạm, cài đặt và skin cho màn đầu tiên. Nền camera trùng nền màn khởi động nên giữa splash của Unity và
        /// khung đầu của Canvas không lộ màu khác.
        /// </summary>
        static void PrepareUi()
        {
            SettingsStore.ApplyStartup(); // cài đặt cục bộ (S55) trước khi dựng UI
            Dravio.UI.Theme.Skin.Init(); // skin đã chọn (hình tạm nếu chưa có art duyệt)
            MainAudioListener.GetOrCreate();
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        static void BuildCampaign()
        {
            PrepareUi();
            var services = new GameObject("Services");
            Object.DontDestroyOnLoad(services);
            services.AddComponent<BootstrapHost>().MarkAlive();
            var lifecycle = AppLifecycleDriver.Attach(services);
            // Inert until a reviewed CDN source exists (PatchConfiguration.Approved).
            Patching.PatchDownloader.Attach(services, lifecycle.Lifecycle);
            Invites.DeferredInviteIntake.Attach(services);

            AlphaPlaytestTelemetry.Attach(services);
            services.AddComponent<IslandStartup>().Open();
        }

        internal static void EnterIsland(GameObject services, IslandConnection connection, IslandReply first, CampaignPending pending)
        {
            // Màu biển sau cảnh đảo; màn khởi động đang phủ nên người chơi không thấy lúc đổi.
            if (Camera.main != null) Camera.main.backgroundColor = new Color(0.106f, 0.369f, 0.541f);
            var ctx = new GameContext
            {
                Campaign = true,
                State = first.State,
                Clock = new ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, first.Now),
                Rules = P1Rules.Default,
                Uid = first.State.Account.Uid,
            };
            ctx.Bus = services.AddComponent<CommandBus>();
            ctx.Bus.InitCampaign(ctx, connection, first, pending);
            AlphaPlaytestTelemetry.Bind(first.State);
            var driver = services.GetComponent<AppLifecycleDriver>();
            if (driver != null) driver.Bind(ctx.Bus);
            ctx.Portraits = services.AddComponent<PortraitService>();
            ctx.Portraits.Init(new PngCodec(), Path.Combine(Application.persistentDataPath, "portraits"));
            var root = UiRoot.Create(ctx);
            Object.DontDestroyOnLoad(root.gameObject);
            root.ShowBoot(() =>
            {
                // TutorialOverlay resumes at the first unfinished step, including
                // creation of a leader. Never bootstrap a second tutorial here.
                if (ctx.State.Account.TutorialDone) root.CheckWelcomeBack();
            });
        }
#endif

        static void ApplyLandscape()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void BuildAndroid()
        {
            WorldCatalog.PreviewEnabled = false;
            var services = new GameObject("AndroidTransportServices");
            Object.DontDestroyOnLoad(services);
            services.AddComponent<BootstrapHost>().MarkAlive();
            var lifecycle = AppLifecycleDriver.Attach(services);
            Patching.PatchDownloader.Attach(services, lifecycle.Lifecycle);
            Invites.DeferredInviteIntake.Attach(services);
            var view = services.AddComponent<AndroidConnectionBlockedView>();
            var ctx = new GameContext { GameState = new GameState() };
            IAuthoritativeCommandTransport transport = null;
            try
            {
                // The Android profile is deliberately unconfigured. Create
                // fails closed before opening the vault or attempting Auth.
                transport = AndroidBuildTransport.Create();
                ctx.Bus = services.AddComponent<CommandBus>();
                ctx.Bus.Init(ctx, transport);
                lifecycle.Bind(ctx.Bus);
                view.Init(ctx);
                ctx.Startup = new AuthoritativeStartup(ctx);
                ctx.Startup.Begin();
            }
            catch (System.Exception)
            {
                transport?.Dispose();
                ctx.Bus = null;
                ctx.GameState.BlockWrites("Android transport not approved");
                view.Init(ctx);
                PrepareUi();
                var closed = Dravio.UI.Screens.LaunchScreen.Create();
                Object.DontDestroyOnLoad(closed.transform.root.gameObject);
                closed.Error("ui.launch.closed_title", "ui.launch.closed_body", null, null);
            }
        }
#endif

#if UNITY_EDITOR
        static void BuildLocal(EditorLaunchMode launch)
        {
            WorldCatalog.PreviewEnabled = false;
            var services = new GameObject("LocalTutorialServices");
            Object.DontDestroyOnLoad(services);
            services.AddComponent<BootstrapHost>().MarkAlive();
            var view = services.AddComponent<LocalTutorialGameView>();
            var ctx = new GameContext { GameState = new GameState() };
            if (launch != EditorLaunchMode.Local)
            {
                view.Init(ctx, "Invalid integration configuration. Check the connection or return to your island.");
                return;
            }
            IAuthoritativeCommandTransport transport = null;
            try
            {
                transport = LocalEditorTransport.Create();
                ctx.Bus = services.AddComponent<CommandBus>();
                ctx.Bus.Init(ctx, transport);
            }
            catch (System.Exception)
            {
                transport?.Dispose();
                ctx.Bus = null;
                view.Init(ctx, "Local adapter/descriptor unavailable. Rebuild the adapter and check the connection.");
                return;
            }
            SettingsStore.ApplyStartup();
            Dravio.UI.Theme.Skin.Init();
            view.Init(ctx);
            ctx.Startup = new AuthoritativeStartup(ctx);
            ctx.Startup.Begin();
        }
#endif
    }

    /// <summary>
    /// Unity biên dịch lại script khi đang Play (vd. sau git pull) thì nạp lại domain: mọi đối tượng C# thường
    /// (GameContext, kho giả, đồng hồ) mất hết, còn GameObject vẫn sống với tham chiếu null. Host này phát hiện
    /// việc đó (cờ NonSerialized trở về false) và dựng lại toàn bộ UI thay vì ném NullReferenceException mỗi giây.
    /// Cờ không có giá trị khởi tạo vì Unity chạy lại constructor khi nạp lại; chỉ Build mới bật nó.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    sealed class BootstrapHost : MonoBehaviour
    {
        [System.NonSerialized] bool _alive;

        internal void MarkAlive() => _alive = true;

        void Update()
        {
            if (_alive) return;
            Debug.LogWarning("[Dravio] Script vừa biên dịch lại khi đang Play; kiểm tra lại chế độ Editor trước khi dựng UI.");
            // Tắt trước khi Destroy để các Update khác trong frame này không chạy trên trạng thái đã mất.
            foreach (var root in Object.FindObjectsByType<UiRoot>())
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            gameObject.SetActive(false);
            Object.Destroy(gameObject);
            Bootstrap.Build();
        }
    }
}
