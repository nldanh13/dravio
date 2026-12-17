using System.IO;
using Dravio.Core;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
#if UNITY_EDITOR
using Dravio.UI.Dev;
#endif
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.App
{
    /// <summary>
    /// Chọn transport tường minh: Editor local dùng snapshot đã xác thực từ bridge;
    /// Editor demo chỉ chạy khi được chọn riêng. Android cần factory/config được duyệt.
    /// Thiếu hoặc sai cấu hình luôn khóa kết nối, không chuyển sang dữ liệu giả.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindAnyObjectByType<UiRoot>() != null) return;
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
            WorldCatalog.PreviewEnabled = false;
            Dravio.UI.Theme.Skin.ShowSlotNames = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            BuildAndroid();
#elif UNITY_EDITOR
            // A missing/broken local bridge is never permission to load the
            // fake wallet. The existing fake UI is a separately chosen demo.
            var mode = System.Environment.GetEnvironmentVariable("DRAVIO_EDITOR_MODE");
            var descriptor = System.Environment.GetEnvironmentVariable("DRAVIO_EDITOR_CONNECTION");
            var launch = EditorLaunchPolicy.Select(mode, descriptor);
            if (launch != EditorLaunchMode.Demo)
            {
                BuildLocal(launch);
                return; // no exception path or missing file can reach FakeIsland
            }
            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.106f, 0.369f, 0.541f);
            }
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            SettingsStore.ApplyStartup(); // cài đặt cục bộ (S55) trước khi dựng UI
            Dravio.UI.Theme.Skin.Init(); // skin đã chọn (hình tạm nếu chưa có art duyệt)

            var services = new GameObject("Services");
            Object.DontDestroyOnLoad(services);
            services.AddComponent<BootstrapHost>().MarkAlive();

            long serverNow = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // giả: chưa có session.bootstrap
            var clock = new ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, serverNow);
            // Dev: nút "Đảo mới" trên thanh dev bật cờ này để lần mở sau chạy hướng dẫn S08 trên đảo trống.
            // World preview is never enabled automatically, even in the explicit Editor demo.
            Dravio.Domain.State.WorldCatalog.PreviewEnabled = false;
            bool fresh = Debug.isDebugBuild && PlayerPrefs.GetInt(DevOverlay.FreshIslandKey, 0) == 1;
            bool families = UnityEditor.SessionState.GetBool("Dravio.PlayBreedingDemo", false);
            bool growth = families && UnityEditor.SessionState.GetBool("Dravio.PlayGrowthDemo", false);
            var state = growth ? FakeIsland.CreateGrowth(serverNow) :
                families ? FakeIsland.CreateBreeding(serverNow) :
                fresh ? FakeIsland.CreateNew(serverNow) : FakeIsland.Create(serverNow);
            var rules = P1Rules.Default;

            var ctx = new GameContext
            {
                State = state,
                BreedingDemo = families,
                Clock = clock,
                Rules = rules,
                Uid = "fake-uid",
            };
            ctx.Bus = services.AddComponent<CommandBus>();
            // Trận trả pending một lần (giả lease worker, BATTLE_TX_V1) để thấy trạng thái "đang xử lý trận".
            ICommandTransport demo = new FakeServer(state, rules, () => clock.NowSeconds) { BattlePendingPolls = 1 };
            ctx.Bus.Init(ctx, demo);
            ctx.Portraits = services.AddComponent<PortraitService>();
            ctx.Portraits.Init(new PngCodec(), Path.Combine(Application.persistentDataPath, "portraits"));

            var root = UiRoot.Create(ctx);
            Object.DontDestroyOnLoad(root.gameObject);
            // H06 §1 bước 6: chưa có tên thủ lĩnh → leader_create; còn lại → đảo (+ welcome_back).
            // Đang hướng dẫn thì lớp phủ S08 dẫn đường (kể cả mở leader_create ở bước 2).
            // S01: màn khởi động che đảo đang dựng, xong mới tới leader_create / welcome_back.
            DevOverlay.Create(ctx);
            root.ShowBoot(() =>
            {
                if (growth) root.Open("dragon_growth?id=" + FakeIsland.GrowthChildId);
                else if (families) root.Open("breed?a=DRG_A4&b=DRG_A6");
                else if (!ctx.State.Account.TutorialDone) { }
                else if (string.IsNullOrEmpty(ctx.State.Account.LeaderName)) root.Open("leader_create");
                else root.CheckWelcomeBack();
            });
#else
            // All other player builds are unsupported; never start the demo.
            Debug.LogWarning("[Dravio] No approved player transport for this platform.");
#endif
        }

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
                view.Init(ctx, "Local connection missing or conflicting. Set DRAVIO_EDITOR_CONNECTION, or explicitly choose Fake Demo.");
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
                view.Init(ctx, "Local adapter/descriptor unavailable. Rebuild adapter and check local setup. No fake fallback.");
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
