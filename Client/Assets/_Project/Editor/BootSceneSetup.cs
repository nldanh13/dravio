using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Dravio.Editor
{
    /// <summary>
    /// Creates an empty entry scene using the installed Editor's serializer.
    /// Bootstrap selects the explicit Editor mode or the Android transport at
    /// runtime; the scene contains no fixture, credentials or demo objects.
    /// </summary>
    public static class BootSceneSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Boot.unity";

        [MenuItem("Dravio/Setup/Create and register boot scene")]
        public static void Configure()
        {
            string path = EnsureBootScene();
            var scenes = EditorBuildSettings.scenes.ToList();
            var entry = scenes.FirstOrDefault(s => s.path == path);
            if (entry == null) scenes.Add(new EditorBuildSettingsScene(path, true));
            else entry.enabled = true;
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // Also used by AndroidTrialBuild when a clean checkout has no build
        // scenes. Existing scene contents and the user's open scenes survive.
        public static string EnsureBootScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("Create the boot scene outside Play Mode.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return ScenePath;
            if (File.Exists(ScenePath))
                throw new BuildFailedException("Boot scene path exists but is not an imported scene: " + ScenePath);
            const string folder = "Assets/_Project/Scenes";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project", "Scenes");

            var previous = SceneManager.GetActiveScene();
            Scene created = default;
            try
            {
                created = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                if (!EditorSceneManager.SaveScene(created, ScenePath))
                    throw new BuildFailedException("Could not save the boot scene: " + ScenePath);
            }
            finally
            {
                if (created.IsValid() && created.isLoaded) EditorSceneManager.CloseScene(created, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
            return ScenePath;
        }
    }
}
