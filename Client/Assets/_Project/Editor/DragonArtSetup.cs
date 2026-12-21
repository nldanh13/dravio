using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Dravio.Editor
{
    static class DragonArtSetup
    {
        const string Menu = "Dravio/Skin/Install local dragon Addressables";
        static AddRequest _request;

        [MenuItem(Menu, true)]
        static bool CanInstall() => _request == null && !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        static void Install()
        {
            if (!EditorUtility.DisplayDialog("Dravio", "Cài gói cục bộ và tải Unity Addressables 2.10.4 qua Package Manager?", "Cài", "Hủy")) return;
            _request = Client.Add("file:../Optional/com.dravio.dragon-addressables");
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (!_request.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (_request.Status == StatusCode.Failure) Debug.LogError("[Dravio] " + _request.Error.message);
            else Debug.Log("[Dravio] " + _request.Result.displayName);
            _request = null;
        }
    }
}
