using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using Dravio.Core.Net;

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

        [MenuItem("Dravio/Build/Android Alpha P1 (staging)")]
        public static void MenuStaging()
        {
            string path = EditorUtility.SaveFilePanel("Android Alpha P1 staging APK", "", "Dravio-Alpha-P1", "apk");
            if (!string.IsNullOrEmpty(path)) Build(path, staging: true);
        }

        // Bản thử nghiệm có nút báo lỗi QA (define DRAVIO_QA). Nơi gửi đọc từ biến môi trường
        // DRAVIO_QA_WEBHOOK (https), chỉ ghi tạm vào Resources trong lúc build rồi xóa.
        [MenuItem("Dravio/Build/Android trial ARM64 (QA, có nút báo lỗi)")]
        public static void MenuQa()
        {
            string path = EditorUtility.SaveFilePanel("Android trial APK (QA)", "", "Dravio-trial-qa", "apk");
            if (!string.IsNullOrEmpty(path)) Build(path, qa: true);
        }

        // -executeMethod Dravio.Editor.AndroidTrialBuild.Batch
        // -dravioAndroidOutput /absolute/path/Dravio-trial.apk
        public static void Batch()
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-dravioAndroidOutput");
            if (i < 0 || i + 1 >= args.Length) throw new BuildFailedException("Output path required");
            Build(args[i + 1], qa: Array.IndexOf(args, "-dravioQa") >= 0,
                staging: Array.IndexOf(args, "-dravioStaging") >= 0);
        }

        // GameCI runs this only on manually dispatched main builds.
        // Same trial guard and Boot scene as a local build; no store signing.
        public static void Ci()
        {
            try
            {
                if (PlayerSettings.Android.useCustomKeystore)
                    throw new BuildFailedException("Store signing is not allowed in the trial workflow.");
                string project = Directory.GetParent(Application.dataPath).FullName;
                string output = Path.Combine(Directory.GetParent(project).FullName, "build", "Android", "Dravio-trial.apk");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                Build(output);
                if (!File.Exists(output) || new FileInfo(output).Length == 0)
                    throw new BuildFailedException("Missing trial APK.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Validate(BuildOptions options)
        {
            var alphaDefines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
            if (Array.IndexOf(alphaDefines, "DRAVIO_ALPHA_PLAYTEST") >= 0 || Array.IndexOf(alphaDefines, "DRAVIO_ALPHA_P1") >= 0 ||
                Array.IndexOf(alphaDefines, "DRAVIO_ANDROID_STAGING") >= 0)
                throw new BuildFailedException("Do not persist Alpha or staging defines; use the dedicated build command.");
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

        const string QaEndpointAsset = "Assets/_Project/Resources/QaReportEndpoint.txt";

        internal const string StagingOriginsAsset = "Assets/_Project/Resources/AndroidAlphaOrigins.txt";

        internal static bool StagingBuildActive { get; private set; }

        public static void Build(string path, bool qa = false, bool staging = false)
        {
            if (qa && staging) throw new BuildFailedException("P1 staging cannot include QA reporter.");
            if (File.Exists(StagingOriginsAsset) || File.Exists(StagingOriginsAsset + ".meta"))
                throw new BuildFailedException("Remove stale temporary staging origin asset before building.");
            string origins = null;
            if (staging)
            {
                // Only validated public URLs, not credentials, in the transient asset.
                try
                {
                    var endpoints = RealmInvitePolicy.StagingEndpoints(Environment.GetEnvironmentVariable("DRAVIO_ANDROID_STAGING_ORIGINS"));
                    origins = string.Join(",", endpoints.Ordered().Select(x => x.AbsoluteUri));
                }
                catch (Exception) { throw new BuildFailedException("Set DRAVIO_ANDROID_STAGING_ORIGINS to approved HTTPS origins."); }
                if (PlayerSettings.Android.useCustomKeystore)
                    throw new BuildFailedException("Use trial signing, not Store signing.");
            }
            if (!Path.IsPathRooted(path) || !path.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Absolute APK output path required.");
            string full = Path.GetFullPath(path);
            if (staging)
            {
                DravioDesktop.ValidateAlphaRelease(NamedBuildTarget.Android, BuildOptions.None);
                if (File.Exists(full))
                    throw new BuildFailedException("Choose a new Alpha APK output, not a previous build.");
            }
            string project = Path.GetFullPath(".").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (full.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Write trial APK outside the project.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("Switch active build target to Android first (or -buildTarget Android).");
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (staging || scenes.Length == 0)
            {
                string boot = BootSceneSetup.EnsureBootScene();
                if (boot == null) return; // Interactive save cancelled; no build or settings changes.
                scenes = new[] { boot };
            }
            foreach (string scene in scenes)
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                    throw new BuildFailedException("Enabled build scene is missing or invalid: " + scene);
            if (!qa)
            {
                var defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
                if (Array.IndexOf(defines, "DRAVIO_QA") >= 0 || Array.IndexOf(defines, "DEBUG") >= 0 || File.Exists(QaEndpointAsset))
                    throw new BuildFailedException("Release trial cannot include QA defines or a QA endpoint.");
                if (PlayerSettings.colorSpace != ColorSpace.Linear)
                    throw new BuildFailedException("P1 trial requires Linear color space.");
            }
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            var arch = PlayerSettings.Android.targetArchitectures;
            var orientation = PlayerSettings.defaultInterfaceOrientation;
            bool p = PlayerSettings.allowedAutorotateToPortrait, pu = PlayerSettings.allowedAutorotateToPortraitUpsideDown;
            bool l = PlayerSettings.allowedAutorotateToLandscapeLeft, r = PlayerSettings.allowedAutorotateToLandscapeRight;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            bool endpoint = false, stagingAsset = false;
            bool defaultApi = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var graphicsApis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            var textureFormat = EditorUserBuildSettings.androidBuildSubtarget;
            var internet = PlayerSettings.Android.forceInternetPermission;
            try
            {
                string webhook = qa ? Environment.GetEnvironmentVariable("DRAVIO_QA_WEBHOOK") : null;
                if (!string.IsNullOrEmpty(webhook))
                {
                    if (!webhook.StartsWith("https://", StringComparison.Ordinal))
                        throw new BuildFailedException("DRAVIO_QA_WEBHOOK must be an https URL.");
                    File.WriteAllText(QaEndpointAsset, webhook.Trim());
                    endpoint = true;
                    AssetDatabase.ImportAsset(QaEndpointAsset);
                }
                if (staging)
                {
                    stagingAsset = true;
                    StagingBuildActive = true;
                    File.WriteAllText(StagingOriginsAsset, origins);
                    AssetDatabase.ImportAsset(StagingOriginsAsset, ImportAssetOptions.ForceSynchronousImport);
                }
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
                EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
                PlayerSettings.Android.forceInternetPermission = true;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
                EditorUserBuildSettings.buildAppBundle = false;
                Validate(BuildOptions.None);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes, target = BuildTarget.Android, locationPathName = full, options = BuildOptions.None,
                    extraScriptingDefines = staging ? new[] { "DRAVIO_ANDROID_STAGING", "DRAVIO_ALPHA_P1", "DRAVIO_ALPHA_PLAYTEST" } : qa ? new[] { "DRAVIO_QA" } : null,
                });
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
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, graphicsApis);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, defaultApi);
                EditorUserBuildSettings.androidBuildSubtarget = textureFormat;
                PlayerSettings.Android.forceInternetPermission = internet;
                StagingBuildActive = false;
                if (stagingAsset)
                {
                    AssetDatabase.DeleteAsset(StagingOriginsAsset);
                    File.Delete(StagingOriginsAsset);
                    File.Delete(StagingOriginsAsset + ".meta");
                }
                if (endpoint) AssetDatabase.DeleteAsset(QaEndpointAsset); // Không để webhook lọt vào bản sau hay vào git.
            }
        }
    }
}
