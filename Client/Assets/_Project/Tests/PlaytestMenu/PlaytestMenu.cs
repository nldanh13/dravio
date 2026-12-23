using Dravio.Tests.Playtester;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Dravio.Tests.Menu
{
    /// <summary>Một nút chạy mọi kiểm thử của bot. Nằm trong Tests để không đụng Dravio.Editor.</summary>
    static class PlaytestMenu
    {
        const string All = "Dravio/Kiểm thử/Chạy tất cả kiểm thử";

        [MenuItem(All, true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(All, false, 0)]
        static void Run()
        {
            PlaytestFlags.Requested = true;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Debug.Log("[Playtest] Bắt đầu. Để cửa sổ Unity ở phía trước tới khi thư mục kết quả tự mở.");
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode,
                testNames = new[] { "Dravio.Tests.Playtester.PlaytestBot.Everything" },
            }));
        }
    }
}
