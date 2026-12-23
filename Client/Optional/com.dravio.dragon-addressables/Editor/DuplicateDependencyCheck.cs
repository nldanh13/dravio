using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;

namespace Dravio.DragonAddressables.Editor
{
    // Same rule as Addressables "Check Duplicate Bundle Dependencies": an asset
    // that is not itself addressable but is pulled in by entries of two or more
    // groups (a shared shader, font, smoke texture) is copied into every one of
    // those bundles. Download size and RAM grow with each copy. The fix is to
    // make it an explicit entry of the Shared_Common group.
    //
    // Menu: Dravio → Skin → Check duplicate bundle dependencies (report only)
    //       Dravio → Skin → Move duplicates to Shared_Common
    // Batch: -executeMethod Dravio.DragonAddressables.Editor.DuplicateDependencyCheck.Ci
    //        exits 1 when any duplicate exists, so a build can be blocked on it.
    public static class DuplicateDependencyCheck
    {
        public const string SharedGroup = "Shared_Common";

        // Implicit dependency path -> groups that pull it in.
        public static Dictionary<string, SortedSet<string>> Find(AddressableAssetSettings settings)
        {
            var result = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            if (settings == null) return result;
            foreach (var group in settings.groups)
            {
                if (group == null || group.ReadOnly) continue; // Built-in data group.
                var entries = new List<AddressableAssetEntry>();
                foreach (var entry in group.entries) entry.GatherAllAssets(entries, true, true, false);
                foreach (var entry in entries)
                {
                    foreach (var dep in AssetDatabase.GetDependencies(entry.AssetPath, true))
                    {
                        if (dep == entry.AssetPath || Ignored(dep)) continue;
                        // An explicit entry is built once, in its own group.
                        if (settings.FindAssetEntry(AssetDatabase.AssetPathToGUID(dep), true) != null) continue;
                        if (!result.TryGetValue(dep, out var groups))
                            result[dep] = groups = new SortedSet<string>(StringComparer.Ordinal);
                        groups.Add(group.Name);
                    }
                }
            }
            foreach (var key in result.Where(p => p.Value.Count < 2).Select(p => p.Key).ToList()) result.Remove(key);
            return result;
        }

        static bool Ignored(string path) =>
            path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".asmdef", StringComparison.OrdinalIgnoreCase) ||
            // Built-in resources are not packed into bundles.
            path.StartsWith("Resources/unity_builtin", StringComparison.Ordinal) ||
            path.StartsWith("Library/", StringComparison.Ordinal);

        public static string Report(Dictionary<string, SortedSet<string>> duplicates)
        {
            if (duplicates.Count == 0) return "Addressables: không có tài nguyên bị nhân bản giữa các nhóm.";
            var sb = new StringBuilder();
            sb.Append("Addressables: ").Append(duplicates.Count)
              .Append(" tài nguyên bị nhân bản vào nhiều gói. Đưa chúng vào nhóm ").Append(SharedGroup).AppendLine(":");
            foreach (var pair in duplicates.OrderBy(p => p.Key, StringComparer.Ordinal))
                sb.Append("- ").Append(pair.Key).Append(" ← ").AppendLine(string.Join(", ", pair.Value));
            return sb.ToString();
        }

        // Called by name from the art review validator, which must not reference this optional package.
        public static string[] DuplicatePaths() => Find(AddressableAssetSettingsDefaultObject.Settings).Keys.ToArray();

        [MenuItem("Dravio/Skin/Check duplicate bundle dependencies")]
        static void Check()
        {
            var duplicates = Find(AddressableAssetSettingsDefaultObject.Settings);
            if (duplicates.Count == 0) Debug.Log(Report(duplicates));
            else Debug.LogWarning(Report(duplicates));
        }

        [MenuItem("Dravio/Skin/Move duplicates to Shared_Common")]
        static void Fix()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var duplicates = Find(settings);
            if (duplicates.Count == 0) { Debug.Log(Report(duplicates)); return; }
            var shared = settings.FindGroup(SharedGroup) ??
                settings.CreateGroup(SharedGroup, false, false, true, settings.DefaultGroup.Schemas);
            foreach (var path in duplicates.Keys)
                settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), shared, false, false);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Đã chuyển " + duplicates.Count + " tài nguyên vào " + SharedGroup + ".");
        }

        // Called by a CI build before BuildPlayerContent; never edits the project.
        public static void Ci()
        {
            var duplicates = Find(AddressableAssetSettingsDefaultObject.Settings);
            if (duplicates.Count == 0) { Debug.Log(Report(duplicates)); EditorApplication.Exit(0); return; }
            Debug.LogError(Report(duplicates));
            EditorApplication.Exit(1);
        }
    }
}
