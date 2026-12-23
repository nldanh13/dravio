using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Dravio.Editor
{
    // Build-time defense in depth. Known fixture/descriptor files must never
    // be imported, even if a developer manually copies them into the project.
    public sealed class AndroidFixtureBuildGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -10000;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            AndroidTrialBuild.Validate(report.summary.options);
            if (File.Exists(AndroidTrialBuild.StagingOriginsAsset) && !AndroidTrialBuild.StagingBuildActive)
                throw new BuildFailedException("Staging origin asset outside dedicated staging build.");
            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                string name = Path.GetFileName(path);
                if (name.Equals("editor-connection.json", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("Dravio.LocalEditorBridge.dll", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("serve-local.mjs", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("local-http-fixture.mjs", StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Android build blocked: forbidden local fixture asset.");
                // Also catch a renamed JSON descriptor, without logging its content.
                if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                string file = Path.Combine(Application.dataPath, path.Substring("Assets/".Length));
                if (!File.Exists(file)) continue;
                var info = new FileInfo(file);
                if (info.Length > 1024 * 1024) continue;
                string json = File.ReadAllText(file);
                if (json.Contains("disposable_editor_only") && json.Contains("auth_public_key") &&
                    json.Contains("password"))
                    throw new BuildFailedException("Android build blocked: disposable descriptor detected.");
            }
        }
    }
}
