using System.IO;
using Dravio.Tests.Playtester;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Dravio.Tests.Menu
{
    /// <summary>Menu chạy bot. Nằm trong Tests để không đụng Dravio.Editor.</summary>
    static class PlaytestMenu
    {
        const string All = "Dravio/Kiểm thử/Chạy Bot duyệt toàn bộ màn hình";
        const string Long = "Dravio/Kiểm thử/Chạy Bot duyệt màn hình với chữ dài (+40%)";
        const string Perf = "Dravio/Kiểm thử/Chạy cổng hiệu năng (Đảo và Trận 4x)";
        const string Baseline = "Dravio/Kiểm thử/Lưu số đo hiệu năng làm mốc so sánh";
        const string Folder = "Dravio/Kiểm thử/Mở thư mục ảnh của Bot";
        const string Bot = "Dravio.Tests.Playtester.PlaytestBot.";

        [MenuItem(All, false, 20)]
        static void RunAll() => Run(false, Bot + "Screens", Bot + "Performance");

        [MenuItem(Long, false, 21)]
        static void RunLong() => Run(true, Bot + "Screens");

        [MenuItem(Perf, false, 22)]
        static void RunPerf() => Run(false, Bot + "Performance");

        [MenuItem(All, true)]
        [MenuItem(Long, true)]
        [MenuItem(Perf, true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(Baseline, false, 23)]
        static void SaveBaseline()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PlaytestFlags.PerfBaseline));
            File.Copy(PlaytestFlags.PerfCsv, PlaytestFlags.PerfBaseline, true);
            Debug.Log("[Playtest] Đã lưu mốc hiệu năng. Các lượt đo sau sẽ báo WARN khi kém mốc này quá 10%.");
        }

        [MenuItem(Baseline, true)]
        static bool CanSaveBaseline() => File.Exists(PlaytestFlags.PerfCsv);

        [MenuItem(Folder, false, 24)]
        static void OpenFolder() => EditorUtility.RevealInFinder(PlaytestFlags.Shots);

        [MenuItem(Folder, true)]
        static bool CanOpenFolder() => Directory.Exists(PlaytestFlags.Shots);

        static void Run(bool longText, params string[] tests)
        {
            PlaytestFlags.Requested = true;
            PlaytestFlags.LongText = longText;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Debug.Log("[Playtest] Bot bắt đầu. Để cửa sổ Unity ở phía trước tới khi có bảng PASS/FAIL trong Console.");
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
            {
                testMode = TestMode.PlayMode,
                testNames = tests,
            }));
        }
    }
}
