using System.IO;
using Dravio.Core;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Dev;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.App
{
    /// <summary>
    /// Khởi động khung UI với dữ liệu giả. Mở bất kỳ scene nào (kể cả scene trống) rồi bấm Play:
    /// Bootstrap tự dựng camera, EventSystem và UiRoot. Khi có luồng boot thật (H06: phiên, phiên bản,
    /// catalog) thì thay FakeIsland/FakeServer bằng snapshot từ Network, giữ nguyên UI.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            if (Object.FindFirstObjectByType<UiRoot>() != null) return;
            // Test PlayMode tự dựng UiRoot với kho giả riêng; không khởi động bản demo trong scene của test runner.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.StartsWith("InitTestScene")) return;

            // Màn ngang (D21): chỉ cho xoay giữa hai hướng ngang.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.106f, 0.369f, 0.541f);
            }
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var services = new GameObject("Services");
            Object.DontDestroyOnLoad(services);

            long serverNow = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(); // giả: chưa có session.bootstrap
            var clock = new ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, serverNow);
            var state = FakeIsland.Create(serverNow);
            var rules = P1Rules.Default;

            var ctx = new GameContext
            {
                State = state,
                Clock = clock,
                Rules = rules,
                Uid = "fake-uid",
            };
            ctx.Bus = services.AddComponent<CommandBus>();
            ctx.Bus.Init(ctx, new FakeServer(state, rules));
            ctx.Portraits = services.AddComponent<PortraitService>();
            ctx.Portraits.Init(new PngCodec(), Path.Combine(Application.persistentDataPath, "portraits"));

            var root = UiRoot.Create(ctx);
            Object.DontDestroyOnLoad(root.gameObject);
            DevOverlay.Create(ctx);
        }
    }
}
