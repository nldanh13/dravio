using System;
using System.Diagnostics;
using System.IO;
using Dravio.Core.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Dravio.Editor
{
    /// <summary>One island for Editor Play and desktop players. Keep the server outside Assets.</summary>
    public sealed class DravioDesktop : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        const string Mode = "DRAVIO_EDITOR_MODE", Connection = "DRAVIO_EDITOR_CONNECTION";
        const string Session = "Dravio.Desktop.Play";
        const string Alpha = "DRAVIO_ALPHA_P1", AlphaBuild = "Dravio.Desktop.AlphaBuild";
        const string Server = "Dravio.IslandServer";
        const string QaEndpointAsset = "Assets/_Project/Resources/QaReportEndpoint.txt";
        const string Folder = "DravioServer";
        static string Client => Directory.GetParent(Application.dataPath).FullName;
        static string Library => Path.Combine(Client, "Library");
        static string Gateway => Path.GetFullPath(Path.Combine(Client, "..", "Backend", "Realtime"));
        static string Enabled => Path.Combine(Library, "DravioRealtime", "enabled");

        const string Flights = "DRAVIO_EXPEDITIONS";
        const string Survival = "DRAVIO_SURVIVAL", Greybox = "DRAVIO_GREYBOX";
        const string GreyboxMenu = "Dravio/Đồ họa/Dùng hình khối thử nghiệm";
        const string LongTextMenu = "Dravio/Kiểm thử/Thử chữ dài (+40%)";
        const string LongTextSession = "Dravio.Editor.LongTextPreview";
        const string ExpeditionMenu = "Dravio/Quần đảo/Cho phép hành quân trên đảo cá nhân";

        // Session-scoped development switch. Never change a release profile,
        // bake a flag into a player build, or override a remote realm.
        [MenuItem(ExpeditionMenu)]
        static void ToggleFlights()
        {
            bool enable = Environment.GetEnvironmentVariable(Flights) != "1";
            Environment.SetEnvironmentVariable(Flights, enable ? "1" : null);
            Menu.SetChecked(ExpeditionMenu, enable);
            Debug.Log(enable
                ? "[Dravio] Đã bật hành quân cho phiên Editor này. Sau hướng dẫn và Nhà chính cấp 3, hãy zoom ra Quần đảo."
                : "[Dravio] Tắt khởi hành mới. Đoàn đang đi vẫn sẽ về bến.");
        }

        [MenuItem(ExpeditionMenu, true)]
        static bool CanToggleFlights()
        {
            Menu.SetChecked(ExpeditionMenu, Environment.GetEnvironmentVariable(Flights) == "1");
            return !EditorApplication.isPlayingOrWillChangePlaymode &&
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL"));
        }

        // Apply before the game creates its UI, including after a play-mode domain reload.
        [InitializeOnLoadMethod]
        static void LoadLongTextPreview() =>
            EditorPseudoLocale.Enabled = SessionState.GetBool(LongTextSession, false);

        [MenuItem(LongTextMenu)]
        static void ToggleLongTextPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool enabled = !SessionState.GetBool(LongTextSession, false);
            SessionState.SetBool(LongTextSession, enabled);
            EditorPseudoLocale.Enabled = enabled;
            Menu.SetChecked(LongTextMenu, enabled);
        }

        [MenuItem(LongTextMenu, true)]
        static bool CanToggleLongTextPreview()
        {
            Menu.SetChecked(LongTextMenu, SessionState.GetBool(LongTextSession, false));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem("Dravio/Colyseus/Bật hoặc cập nhật")]
        static void EnableRooms()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                EditorUtility.DisplayProgressBar("Dravio", "Đang cài Colyseus cho đảo…", .4f);
                Run("node", "setup-desktop.mjs", Gateway);
                Debug.Log("[Dravio] Đã bật Colyseus. Vào Dravio → Chơi Dravio để tiếp tục trên đảo hiện tại.");
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Dravio/Colyseus/Tắt")]
        static void DisableRooms()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(Enabled)) File.Delete(Enabled);
            Debug.Log("[Dravio] Đã tắt phòng Colyseus cục bộ. Hồ sơ đảo được giữ nguyên.");
        }

        [MenuItem(GreyboxMenu)]
        static void ToggleGreybox()
        {
            bool enable = Environment.GetEnvironmentVariable(Greybox) != "1";
            Environment.SetEnvironmentVariable(Greybox, enable ? "1" : null);
            Menu.SetChecked(GreyboxMenu, enable);
        }

        [MenuItem(GreyboxMenu, true)]
        static bool CanToggleGreybox()
        {
            Menu.SetChecked(GreyboxMenu, Environment.GetEnvironmentVariable(Greybox) == "1");
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        [MenuItem("Dravio/Chơi Dravio", false, 1)]
        public static void Play() => StartIsland(false);

        [MenuItem("Dravio/Chơi Alpha P1 (hồ sơ riêng)", false, 3)]
        public static void PlayAlpha() => StartIsland(false, alpha: true);

        // One Boot scene and the same save. The server owns the feature
        // switch. Editor flags are restored even after a failed publish.
        [MenuItem("Dravio/Chơi Đảo sinh tồn", false, 2)]
        static void PlaySurvival() => StartIsland(true);

        static void StartIsland(bool survival, bool alpha = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Session, false)) return;
            string boot = BootSceneSetup.EnsureBootScene();
            if (boot == null) return;
            var previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Session + ".scene", previous == null ? "" : AssetDatabase.GetAssetPath(previous));
            SessionState.SetString(Session + ".mode", Environment.GetEnvironmentVariable(Mode) ?? "");
            SessionState.SetString(Session + ".path", Environment.GetEnvironmentVariable(Connection) ?? "");
            SessionState.SetString(Session + ".survival", Environment.GetEnvironmentVariable(Survival) ?? "");
            SessionState.SetString(Session + ".flights", Environment.GetEnvironmentVariable(Flights) ?? "");
            SessionState.SetString(Session + ".alpha", Environment.GetEnvironmentVariable(Alpha) ?? "");
            SessionState.SetBool(Session, true);
            Environment.SetEnvironmentVariable(Alpha, alpha ? "1" : null);
            if (survival && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL")))
            {
                Environment.SetEnvironmentVariable(Survival, "1");
                Environment.SetEnvironmentVariable(Flights, "1");
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(boot);
            Environment.SetEnvironmentVariable(Mode, null);
            Environment.SetEnvironmentVariable(Connection, null);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void ObservePlay()
        {
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.playModeStateChanged += OnPlay;
        }

        static void OnPlay(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) Restore();
            if (change != PlayModeStateChange.ExitingEditMode || Application.isBatchMode ||
                (Environment.GetEnvironmentVariable(Alpha) != "1" && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL"))) ||
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Mode)) ||
                !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(Connection))) return;
            try
            {
                EditorUtility.DisplayProgressBar("Dravio", "Đang chuẩn bị máy chủ cho đảo của bạn…", .5f);
                Publish(null, Folder);
            }
            catch (Exception ex)
            {
                EditorApplication.isPlaying = false;
                Restore();
                Debug.LogError("[Dravio] " + ex.Message);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static void Restore()
        {
            if (!SessionState.GetBool(Session, false)) return;
            string path = SessionState.GetString(Session + ".scene", "");
            EditorSceneManager.playModeStartScene = path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Environment.SetEnvironmentVariable(Mode, SessionState.GetString(Session + ".mode", ""));
            Environment.SetEnvironmentVariable(Connection, SessionState.GetString(Session + ".path", ""));
            Environment.SetEnvironmentVariable(Survival, SessionState.GetString(Session + ".survival", ""));
            Environment.SetEnvironmentVariable(Flights, SessionState.GetString(Session + ".flights", ""));
            Environment.SetEnvironmentVariable(Alpha, SessionState.GetString(Session + ".alpha", ""));
            SessionState.EraseBool(Session);
            foreach (string suffix in new[] { ".mode", ".path", ".scene", ".survival", ".flights", ".alpha" })
                SessionState.EraseString(Session + suffix);
        }

        [MenuItem("Dravio/Build/Windows x64")]
        static void Windows() => Build(BuildTarget.StandaloneWindows64, "exe");

        [MenuItem("Dravio/Build/Windows x64 (Alpha P1 release)")]
        static void WindowsAlpha() => Build(BuildTarget.StandaloneWindows64, "exe", alpha: true);

        [MenuItem("Dravio/Build/Linux x64")]
        static void Linux() => Build(BuildTarget.StandaloneLinux64, "x86_64");

        static void Build(BuildTarget target, string extension, bool alpha = false)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new BuildFailedException("Chọn " + target + " trong File → Build Profiles và chuyển nền tảng trước khi build.");
            string path = EditorUtility.SaveFilePanel("Dravio", "", "Dravio", extension);
            if (string.IsNullOrEmpty(path)) return;
            string project = Path.GetFullPath(Client).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (Path.GetFullPath(path).StartsWith(project, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Chọn thư mục xuất game bên ngoài dự án Unity.");
            string boot = BootSceneSetup.EnsureBootScene();
            if (boot == null) return;
            var normalDefines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';');
            if (Array.IndexOf(normalDefines, "DRAVIO_ALPHA_PLAYTEST") >= 0 || Array.IndexOf(normalDefines, Alpha) >= 0)
                throw new BuildFailedException("Alpha defines must be scoped to the Alpha build menu.");
            if (alpha)
            {
                ValidateAlphaRelease(NamedBuildTarget.Standalone, BuildOptions.None);
                // Distribute only a new, empty directory, not leftovers, .env,
                // saves, developer logs or a previously bundled room server.
                string output = Path.GetDirectoryName(Path.GetFullPath(path));
                if (Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length != 0)
                    throw new BuildFailedException("Alpha P1 cần thư mục xuất mới, trống hoàn toàn.");
            }
            SessionState.SetBool(AlphaBuild, alpha);
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { boot }, target = target, locationPathName = path, options = BuildOptions.None,
                    extraScriptingDefines = alpha ? new[] { Alpha, "DRAVIO_ALPHA_PLAYTEST" } : null
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build Dravio thất bại.");
                EditorUtility.RevealInFinder(path);
            }
            finally { SessionState.EraseBool(AlphaBuild); }
        }

        // Only dedicated per-build defines may enable Alpha. Shared by both
        // release build menus; do not persist debug/QA/experimental defines.
        internal static void ValidateAlphaRelease(NamedBuildTarget target, BuildOptions options)
        {
            if (options != BuildOptions.None)
                throw new BuildFailedException("Alpha P1 requires non-development build options.");
            foreach (string raw in PlayerSettings.GetScriptingDefineSymbols(target).Split(';'))
            {
                string define = raw.Trim();
                if (define == "DEBUG" || define == "DEVELOPMENT_BUILD" ||
                    define.StartsWith("DRAVIO_", StringComparison.Ordinal))
                    throw new BuildFailedException("Remove persistent DEBUG/development/Dravio defines before Alpha build.");
            }
            if (File.Exists(QaEndpointAsset) || File.Exists(QaEndpointAsset + ".meta") ||
                AssetDatabase.LoadAssetAtPath<TextAsset>(QaEndpointAsset) != null)
                throw new BuildFailedException("Remove the QA endpoint before building Alpha.");
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
                throw new BuildFailedException("Alpha P1 requires Linear color space.");
        }

        static string Runtime(BuildTarget target) => target == BuildTarget.StandaloneWindows64 ? "win-x64" :
            target == BuildTarget.StandaloneLinux64 ? "linux-x64" : null;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            string rid = Runtime(report.summary.platform);
            if (rid == null) return;
            var defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';');
            if (Array.IndexOf(defines, "DRAVIO_ALPHA_PLAYTEST") >= 0 || Array.IndexOf(defines, Alpha) >= 0)
                throw new BuildFailedException("Do not persist Alpha defines in Player Settings.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) != ScriptingImplementation.Mono2x)
                throw new BuildFailedException("Chọn Mono trong Player Settings cho bản desktop có máy chủ cục bộ.");
            bool alpha = SessionState.GetBool(AlphaBuild, false);
            if (alpha)
            {
                ValidateAlphaRelease(NamedBuildTarget.Standalone, report.summary.options);
                if (File.Exists(AndroidTrialBuild.StagingOriginsAsset) || File.Exists(AndroidTrialBuild.StagingOriginsAsset + ".meta"))
                    throw new BuildFailedException("Remove stale Android staging origin asset before desktop Alpha.");
            }
            // A fresh directory keeps old runtime files and anything unrelated
            // in the Editor cache out of the distributable game.
            string id = Guid.NewGuid().ToString("N");
            Publish(rid, Folder + "-" + id);
            if (!alpha && File.Exists(Enabled))
                Run("node", "setup-desktop.mjs " + rid + " " + id, Gateway);
            SessionState.SetString(Session + "." + rid, id);
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            string rid = Runtime(report.summary.platform);
            if (rid == null) return;
            string path = Path.GetFullPath(report.summary.outputPath);
            string data = Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_Data");
            if (!Directory.Exists(data)) throw new BuildFailedException("Không tìm thấy thư mục dữ liệu của bản desktop.");
            string target = Path.Combine(data, Folder);
            string key = Session + "." + rid;
            string id = SessionState.GetString(key, "");
            SessionState.EraseString(key);
            if (!Guid.TryParseExact(id, "N", out _))
                throw new BuildFailedException("Chưa chuẩn bị máy chủ cho bản build này.");
            string source = Path.Combine(Library, Folder + "-" + id);
            string binary = Server + (rid == "win-x64" ? ".exe" : "");
            if (!File.Exists(Path.Combine(source, binary)))
                throw new BuildFailedException("Bản build thiếu máy chủ Dravio.");
            if (SessionState.GetBool(AlphaBuild, false) &&
                (Directory.Exists(target) || Directory.Exists(Path.Combine(source, "Realtime"))))
                throw new BuildFailedException("Alpha P1 cannot package a stale or realtime server folder.");
            string previous = Path.Combine(target, "Realtime", "enabled");
            if (File.Exists(previous)) File.Delete(previous);
            CopyFiles(source, target);
            if (rid == "linux-x64" && Application.platform != RuntimePlatform.WindowsEditor)
            {
                Run("/bin/chmod", "u+x " + Server, target);
                if (File.Exists(Path.Combine(source, "Realtime", "node")))
                    Run("/bin/chmod", "u+x node", Path.Combine(target, "Realtime"));
            }
            Directory.Delete(source, true);
        }

        static void CopyFiles(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (var path in Directory.GetFiles(source))
                File.Copy(path, Path.Combine(target, Path.GetFileName(path)), true);
            foreach (var child in Directory.GetDirectories(source))
                CopyFiles(child, Path.Combine(target, Path.GetFileName(child)));
        }

        // The SDK infers the host runtime in Editor. The player includes its own
        // runtime, never the command-line SDK or a developer's project settings.
        static void Publish(string rid, string output)
        {
            string directory = Path.GetFullPath(Path.Combine(Client, "..", "Backend", "IslandServer"));
            if (!File.Exists(Path.Combine(directory, Server + ".csproj")))
                throw new BuildFailedException("Thiếu Backend/IslandServer. Giữ Client và Backend trong cùng thư mục Dravio.");
            string options = rid == null ? " --self-contained false" : " -r " + rid + " --self-contained true";
            Run("dotnet", "publish " + Server + ".csproj -c Release --nologo -v quiet" + options +
                " -p:UseAppHost=true -p:DebugType=None --artifacts-path ../../Client/Library/DravioPublish" +
                " -o ../../Client/Library/" + output, directory);
            bool windows = rid == null ? Application.platform == RuntimePlatform.WindowsEditor : rid == "win-x64";
            if (!File.Exists(Path.Combine(Library, output, Server + (windows ? ".exe" : ""))))
                throw new BuildFailedException("Thiếu tệp chạy máy chủ Dravio sau khi biên dịch.");
        }

        // Only fixed tokens and generated IDs. Project paths (including spaces) go
        // through WorkingDirectory, never a shell or a command-line template.
        static void Run(string file, string arguments, string directory)
        {
            var start = new ProcessStartInfo(file, arguments)
            {
                WorkingDirectory = directory,
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.EnvironmentVariables.Remove(Mode);
            start.EnvironmentVariables.Remove(Connection);
            bool alpha = SessionState.GetBool(AlphaBuild, false);
            if (alpha)
            {
                // Do not pass invite, webhook, or staging secrets from the
                // build operator environment into the publish subprocess.
                var names = new System.Collections.Generic.List<string>();
                foreach (string name in start.EnvironmentVariables.Keys) names.Add(name);
                foreach (string name in names)
                    if (name.StartsWith("DRAVIO_", StringComparison.OrdinalIgnoreCase))
                        start.EnvironmentVariables.Remove(name);
            }
            try
            {
                using var process = Process.Start(start);
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(300000))
                {
                    process.Kill();
                    throw new BuildFailedException("Quá thời gian chuẩn bị máy chủ Dravio.");
                }
                if (process.ExitCode != 0)
                    throw new BuildFailedException(alpha
                        ? "Không chuẩn bị được máy chủ Alpha. Kiểm tra SDK .NET và dependency trên máy build."
                        : "Không chuẩn bị được máy chủ Dravio.\n" + stdout.Result + "\n" + stderr.Result);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                if (file == "node") throw new BuildFailedException("Cần Node.js 22.14 trở lên và npm trong PATH. Cài xong hãy mở lại Unity.");
                throw new BuildFailedException("Không chạy được " + file + ". Cần .NET SDK 8 và lệnh dotnet trong PATH của Unity.");
            }
        }
    }
}
