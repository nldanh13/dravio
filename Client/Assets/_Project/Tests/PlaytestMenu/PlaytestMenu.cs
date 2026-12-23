using System;
using System.Linq;
using Dravio.Tests.Playtester;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dravio.Tests.Menu
{
    /// <summary>
    /// Một nút chạy mọi kiểm thử của bot. Tự vào Play trong một cảnh trống tạm, không qua Unity Test Runner,
    /// rồi trả lại cảnh, cài đặt và biến môi trường khi thoát Play. Nằm trong Tests để không đụng Dravio.Editor.
    /// </summary>
    static class PlaytestMenu
    {
        const string All = "Dravio/Kiểm thử/Chạy tất cả kiểm thử";
        // Bootstrap của game đứng yên trong cảnh có tên bắt đầu bằng InitTestScene.
        const string TempScene = "Assets/InitTestScenePlaytest.unity";
        // DravioDesktop chỉ publish máy chủ khi vào Play nếu biến này trống. Bot dùng kho giả nên không cần.
        const string Mode = "DRAVIO_EDITOR_MODE";
        const string Settings = "dravio.settings.v1";
        const string Key = "Dravio.Playtest.";

        [MenuItem(All, true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

        [MenuItem(All, false, 0)]
        static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var open = Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i).path).Where(p => p.Length > 0 && p != TempScene);
            SessionState.SetString(Key + "Scenes", string.Join("\n", open));
            SessionState.SetString(Key + "Start", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetString(Key + "Mode", Environment.GetEnvironmentVariable(Mode) ?? "");
            SessionState.SetString(Key + "Settings", PlayerPrefs.GetString(Settings, ""));
            SessionState.SetBool(Key + "Active", true);
            SessionState.SetBool(Key + "Entered", false);
            try
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!EditorSceneManager.SaveScene(scene, TempScene)) throw new InvalidOperationException("không lưu được cảnh tạm " + TempScene);
                EditorSceneManager.playModeStartScene = null;
                Environment.SetEnvironmentVariable(Mode, "playtest");
                EditorApplication.ExecuteMenuItem("Window/General/Game");
                Debug.Log("[Playtest] Bắt đầu. Để cửa sổ Unity ở phía trước tới khi thư mục kết quả tự mở.");
                EditorApplication.isPlaying = true;
            }
            catch (Exception e)
            {
                Restore();
                Debug.LogException(e);
            }
        }

        [InitializeOnLoadMethod]
        static void Observe()
        {
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.playModeStateChanged += OnPlay;
        }

        static void OnPlay(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key + "Active", false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                SessionState.SetBool(Key + "Entered", true);
                PlaytestBot.Begin();
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                if (!SessionState.GetBool(Key + "Entered", false))
                    Debug.LogError("[Playtest] Unity không vào được Play. Lỗi ngay phía trên dòng này trong Console là nguyên nhân.");
                else if (!PlaytestBot.Finished)
                    Debug.LogWarning("[Playtest] Play bị dừng trước khi bot chạy xong nên chưa có bảng tổng kết. Bấm lại menu và để bot tự thoát.");
                Restore();
            }
        }

        static void Restore()
        {
            SessionState.SetBool(Key + "Active", false);
            string mode = SessionState.GetString(Key + "Mode", "");
            Environment.SetEnvironmentVariable(Mode, mode.Length == 0 ? null : mode);
            string settings = SessionState.GetString(Key + "Settings", "");
            if (settings.Length == 0) PlayerPrefs.DeleteKey(Settings); else PlayerPrefs.SetString(Settings, settings);
            PlayerPrefs.Save();
            string start = SessionState.GetString(Key + "Start", "");
            EditorSceneManager.playModeStartScene = start.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(start);

            var scenes = SessionState.GetString(Key + "Scenes", "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null).ToArray();
            if (scenes.Length == 0) EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            for (int i = 0; i < scenes.Length; i++)
                EditorSceneManager.OpenScene(scenes[i], i == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
            AssetDatabase.DeleteAsset(TempScene);
        }
    }
}
