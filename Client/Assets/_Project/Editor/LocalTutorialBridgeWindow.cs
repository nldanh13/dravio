using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dravio.Editor
{
    /// <summary>Explicit local diagnostic UI, not the fake island or a player build.
    /// All HTTP is performed by the local-only managed library inside Editor.</summary>
    public sealed class LocalTutorialBridgeWindow : EditorWindow
    {
        const string Mode = "DRAVIO_EDITOR_MODE", Connection = "DRAVIO_EDITOR_CONNECTION";
        object _controller;
        PropertyInfo _tutorialCompleted, _canAdvanceTutorial;
        Task<string> _operation;
        string _status = "Chưa kết nối. Chọn descriptor bên ngoài repository.";
        string _path;
        static string _library;
        static bool _resolverInstalled;

        [MenuItem("Dravio/Local Tutorial Bridge")]
        static void Open() => GetWindow<LocalTutorialBridgeWindow>("Local Tutorial");

        [MenuItem("Dravio/Explicit Fake Demo")]
        static void Demo()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorUtility.DisplayDialog("Fake demo", "Dữ liệu giả, không kết nối backend. Chỉ dùng xem giao diện.", "Chọn demo", "Hủy")) return;
            Environment.SetEnvironmentVariable(Connection, null);
            Environment.SetEnvironmentVariable(Mode, "demo");
        }

        const string Breeding = "Dravio.PlayBreedingDemo";
        const string Growth = "Dravio.PlayGrowthDemo";

        [MenuItem("Dravio/Chơi thử lai rồng (Demo)")]
        static void PlayFamilies() => PlayFamilyDemo(false);

        [MenuItem("Dravio/Chơi thử nuôi rồng (Demo)")]
        static void PlayGrowth() => PlayFamilyDemo(true);

        static void PlayFamilyDemo(bool growth)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Breeding, false)) return;
            if (!EditorUtility.DisplayDialog(growth ? "Chơi thử nuôi rồng" : "Chơi thử lai rồng",
                growth ? "Nuôi rồng mới nở, học kỹ năng và vào trận cùng bố mẹ. Tiến trình thử kết thúc khi dừng Play."
                    : "Mở đảo mẫu với ba rồng trưởng thành. Bạn có thể tua thời gian lai và ấp. Tiến trình thử kết thúc khi dừng Play.",
                "Chơi thử", "Hủy")) return;
            var boot = BootSceneSetup.EnsureBootScene();
            if (boot == null) return;
            // Unity can reload assemblies on both boundaries. Restore the
            // previous scene and connection selection on returning to Edit Mode.
            var scene = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Breeding + ".scene", scene == null ? "" : AssetDatabase.GetAssetPath(scene));
            SessionState.SetString(Breeding + ".mode", Environment.GetEnvironmentVariable(Mode) ?? "");
            SessionState.SetString(Breeding + ".path", Environment.GetEnvironmentVariable(Connection) ?? "");
            SessionState.SetBool(Breeding, true);
            SessionState.SetBool(Growth, growth);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(boot);
            Environment.SetEnvironmentVariable(Connection, null);
            Environment.SetEnvironmentVariable(Mode, "demo");
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void ObserveDemoExit()
        {
            EditorApplication.playModeStateChanged -= RestoreAfterDemo;
            EditorApplication.playModeStateChanged += RestoreAfterDemo;
        }

        static void RestoreAfterDemo(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Breeding, false)) return;
            var path = SessionState.GetString(Breeding + ".scene", "");
            EditorSceneManager.playModeStartScene = path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            Environment.SetEnvironmentVariable(Mode, SessionState.GetString(Breeding + ".mode", ""));
            Environment.SetEnvironmentVariable(Connection, SessionState.GetString(Breeding + ".path", ""));
            SessionState.EraseBool(Breeding);
            SessionState.EraseBool(Growth);
            foreach (string suffix in new[] { ".mode", ".path", ".scene" }) SessionState.EraseString(Breeding + suffix);
        }

        void OnEnable()
        {
            _path = Environment.GetEnvironmentVariable(Connection);
            EditorApplication.update += Poll;
            EditorApplication.playModeStateChanged += OnPlayMode;
            AssemblyReloadEvents.beforeAssemblyReload += CloseController;
        }
        void OnDisable()
        {
            EditorApplication.update -= Poll;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            AssemblyReloadEvents.beforeAssemblyReload -= CloseController;
            CloseController();
        }
        void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                CloseController();
                _status = "Diagnostic disconnected for Play Mode. Local mode uses CommandBus.";
            }
        }

        void CloseController()
        {
            (_controller as IDisposable)?.Dispose();
            _controller = null;
            _tutorialCompleted = _canAdvanceTutorial = null;
            _operation = null;
        }

        static Assembly Resolve(object sender, ResolveEventArgs e)
        {
            string name = new AssemblyName(e.Name).Name;
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
            var file = Path.Combine(_library, name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        }

        void Prepare()
        {
            // Establish local intent before even trying to load the adapter;
            // an invalid descriptor never falls through into the fake game.
            Environment.SetEnvironmentVariable(Mode, "local");
            Environment.SetEnvironmentVariable(Connection, _path);
            try
            {
                var client = Directory.GetParent(Application.dataPath);
                var repo = client.Parent.FullName;
                _library = Path.Combine(client.FullName, "Library", "DravioEditorBridge");
                if (!_resolverInstalled)
                {
                    AppDomain.CurrentDomain.AssemblyResolve += Resolve;
                    _resolverInstalled = true;
                }
                var asm = Assembly.LoadFrom(Path.Combine(_library, "Dravio.LocalEditorBridge.dll"));
                var type = asm.GetType("Dravio.LocalEditorBridge.EditorBridgeController", true);
                _controller = Activator.CreateInstance(type, _path, repo);
                _tutorialCompleted = type.GetProperty("TutorialCompleted", BindingFlags.Instance | BindingFlags.Public);
                _canAdvanceTutorial = type.GetProperty("CanAdvanceTutorial", BindingFlags.Instance | BindingFlags.Public);
                Invoke("Connect");
            }
            catch (Exception)
            {
                CloseController();
                _status = "Không mở được adapter/descriptor. Đã khóa local mode; không fallback. Kiểm tra prepare-editor-bridge và file local.";
            }
        }
        bool ReadFlag(PropertyInfo property)
        {
            if (_operation != null || EditorApplication.isPlayingOrWillChangePlaymode ||
                _controller == null || property?.PropertyType != typeof(bool)) return false;
            try { return (bool)property.GetValue(_controller); }
            catch (Exception) { return false; } // An older/unavailable adapter cannot enable Next.
        }
        void Invoke(string method)
        {
            if (_operation != null || _controller == null) return;
            try
            {
                _operation = (Task<string>)_controller.GetType().GetMethod(method).Invoke(_controller, null);
                _status = "Đang thực hiện " + method + "…";
            }
            catch (Exception) { _status = "Không gọi được adapter; không gửi lệnh mới."; }
        }
        void Poll()
        {
            if (_operation == null || !_operation.IsCompleted) return;
            _status = _operation.Status == TaskStatus.RanToCompletion ? _operation.Result : "Thao tác thất bại; không fallback.";
            _operation = null;
            // Redacted evidence: adapter emits only step/revision/epoch/status
            // and request identity, never descriptor, token, name or password.
            Debug.Log("[Dravio local Editor] " + _status);
            Repaint();
        }

        // The Play path opens no diagnostic session. A single CommandBus
        // connects at Boot and validates the chosen descriptor in the bridge.
        void PlayIsland()
        {
            var start = UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene;
            var scene = start != null ? AssetDatabase.GetAssetPath(start) :
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (scene != BootSceneSetup.ScenePath)
            {
                _status = "Mở scene Boot trước khi chơi. Nếu chưa có, chọn Dravio → Setup → Create and register boot scene.";
                return;
            }
            var dll = Path.Combine(Application.dataPath, "..", "Library", "DravioEditorBridge", "Dravio.LocalEditorBridge.dll");
            if (!File.Exists(dll))
            {
                _status = "Đóng Unity, chạy node Client/tools/prepare-editor-bridge.mjs tại thư mục gốc dự án, rồi mở lại.";
                return;
            }
            var path = EditorUtility.OpenFilePanel("Chọn editor-connection.json của máy chủ local", "", "json");
            if (string.IsNullOrEmpty(path)) return;
            _path = path;
            Environment.SetEnvironmentVariable(Mode, "local");
            Environment.SetEnvironmentVariable(Connection, path);
            EditorApplication.isPlaying = true;
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox("Chơi trên đảo trong Windows Editor. Để mở PvE sau hướng dẫn, dùng máy chủ local chạy với --serve-pve. Giữ tệp kết nối ngoài dự án.", MessageType.Info);
            using (new EditorGUI.DisabledScope(_operation != null || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (_controller == null)
                {
                    if (GUILayout.Button("Chọn kết nối và chơi", GUILayout.MinHeight(36))) PlayIsland();
                    EditorGUILayout.LabelField("Chẩn đoán kết nối", EditorStyles.boldLabel);
                    if (GUILayout.Button("Chọn editor-connection.json và kết nối"))
                    {
                        var path = EditorUtility.OpenFilePanel("Descriptor local", "", "json");
                        if (!string.IsNullOrEmpty(path)) { _path = path; Prepare(); }
                    }
                    if (!string.IsNullOrEmpty(_path) && GUILayout.Button("Kết nối lại descriptor đã chọn")) Prepare();
                }
                else
                {
                    if (GUILayout.Button("Refresh (session.delta)")) Invoke("Refresh");
                    if (GUILayout.Button("Reconnect (cùng token, full bootstrap)")) Invoke("Reconnect");
                    if (GUILayout.Button("Đăng nhập phiên mới (không takeover tự động)")) Invoke("NewSession");
                    if (GUILayout.Button("Xác nhận takeover / thử lại xác nhận"))
                    {
                        if (EditorUtility.DisplayDialog("Takeover rõ ràng",
                            "Bạn đồng ý chuyển phiên sang Editor này? Nếu chưa có challenge, không có lệnh gửi.", "Xác nhận", "Hủy"))
                            Invoke("ConfirmTakeover");
                    }
                    using (new EditorGUI.DisabledScope(!ReadFlag(_canAdvanceTutorial)))
                        if (GUILayout.Button(ReadFlag(_tutorialCompleted)
                            ? "Tutorial — đã hoàn tất (11/11)" : "Tutorial — bước tiếp theo")) Invoke("Next");
                    if (GUILayout.Button("TUT_010 — thử mất biên nhận feed")) Invoke("LoseFeedReceipt");
                    if (GUILayout.Button("Thử lại pending đúng request_id")) Invoke("RetryPending");
                    if (GUILayout.Button("Kiểm tra phiên cũ bị từ chối")) Invoke("CheckStaleSession");
                    if (GUILayout.Button("Ngắt kết nối (giữ pending đã bảo vệ)")) CloseController();
                }
            }
            EditorGUILayout.HelpBox(_status, MessageType.None);
            EditorGUILayout.LabelField("Chờ ít nhất 3 giây sau TUT_001, 7 giây sau đặt trứng; refresh nếu syncing.", EditorStyles.wordWrappedLabel);
        }
    }
}
