using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dravio.Editor
{
    // Explicit build command: no permanent ProjectSettings changes in this
    // workstream. Apply only during this build and restore even on failure.
    public static class AndroidTrialBuild
    {
        [MenuItem("Dravio/Build/Android trial ARM64 (release)")]
        public static void Menu()
        {
            string path = EditorUtility.SaveFilePanel("Android trial APK", "", "Dravio-trial", "apk");
            if (!string.IsNullOrEmpty(path)) Build(path);
        }

        // -executeMethod Dravio.Editor.AndroidTrialBuild.Batch
        // -dravioAndroidOutput /absolute/path/Dravio-trial.apk
        public static void Batch()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-dravioAndroidOutput");
            if (i < 0 || i + 1 >= args.Length) throw new BuildFailedException("Output path required");
            Build(args[i + 1]);
        }

        public static void Validate(BuildOptions options)
        {
            if ((options & (BuildOptions.Development | BuildOptions.AllowDebugging | BuildOptions.ConnectWithProfiler)) != 0)
                throw new BuildFailedException("Android trial must be a non-development player.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP ||
                PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64)
                throw new BuildFailedException("Android trial requires IL2CPP ARM64 only.");
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation ||
                PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown ||
                !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight)
                throw new BuildFailedException("Android trial requires landscape-only autorotation.");
        }

        public static void Build(string path)
        {
            if (!Path.IsPathRooted(path) || !path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Absolute APK output path required.");
            string full = Path.GetFullPath(path);
            string project = Path.GetFullPath(".").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (full.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Write trial APK outside the project.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch active build target to Android first (or -buildTarget Android).");
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                string boot = BootSceneSetup.EnsureBootScene();
                if (boot == null) return; // Interactive save cancelled; no build or settings changes.
                scenes = new[] { boot };
            }
            foreach (string scene in scenes)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                    throw new BuildFailedException("Enabled build scene is missing or invalid: " + scene);
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            var arch = PlayerSettings.Android.targetArchitectures;
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            bool p = PlayerSettings.allowedAutorotateToPortrait, pu = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool l = PlayerSettings.allowedAutorotateToLandscapeLeft, r = PlayerSettings.allowedAutorotateToLandscapeRight;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
                EditorUserBuildSettings.buildAppBundle = false;
                Validate(BuildOptions.None);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                { scenes = scenes, target = BuildTarget.Android, locationPathName = full, options = BuildOptions.None });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android trial build failed.");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, backend);
                PlayerSettings.Android.targetArchitectures = arch;
                PlayerSettings.defaultInterfaceOrientation = orientation;
                PlayerSettings.allowedAutorotateToPortrait = p; PlayerSettings.allowedAutorotateToPortraitUpsideDown = pu;
                PlayerSettings.allowedAutorotateToLandscapeLeft = l; PlayerSettings.allowedAutorotateToLandscapeRight = r;
                EditorUserBuildSettings.buildAppBundle = bundle;
            }
        }
    }
}
