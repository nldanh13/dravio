using System;
using System.IO;
using Dravio.UI.Theme;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Dravio.DragonAddressables.Editor
{
    static class DragonPackBuilder
    {
        [MenuItem("Dravio/Skin/Register selected local dragon FBX")]
        static void Register()
        {
            var source = AssetDatabase.GetAssetPath(Selection.activeObject);
            if (!source.StartsWith(DragonArtAudit.ExternalRoot, StringComparison.Ordinal))
            {
                Debug.LogWarning("Chọn FBX trong " + DragonArtAudit.ExternalRoot + "<skin>/");
                return;
            }
            var report = DragonArtAudit.Read(source);
            if (!report.Ready) { Debug.LogError(report.ToString()); return; }
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var group = settings.DefaultGroup;
            var schema = group.GetSchema<BundledAssetGroupSchema>();
            if (settings.BuildRemoteCatalog || schema == null || !schema.IncludeInBuild ||
                schema.LoadPath.GetValue(settings, false) != AddressableAssetSettings.kLocalLoadPathValue)
            {
                Debug.LogError("Gói rồng cần nhóm mặc định Local, Include in Build và tắt Build Remote Catalog.");
                return;
            }
            string path = Path.ChangeExtension(source, ".asset");
            var pack = AssetDatabase.LoadAssetAtPath<DragonModelPack>(path);
            if (pack == null)
            {
                if (File.Exists(path)) { Debug.LogError("Đã có tệp khác tại " + path); return; }
                pack = ScriptableObject.CreateInstance<DragonModelPack>();
                AssetDatabase.CreateAsset(pack, path);
            }
            pack.SkinId = report.SkinId;
            pack.Slot = report.Model.Slot;
            pack.Sha256 = report.Sha256;
            pack.Prefab = report.Model.Prefab;
            pack.Clips = report.Model.Clips;
            EditorUtility.SetDirty(pack);
            var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group);
            entry.address = DragonModelPack.Key(pack.SkinId, pack.Slot);
            AssetDatabase.SaveAssets();
            Debug.Log(report + "\nAddressables: " + entry.address, pack);
            // A new pack can share a shader or texture with an existing one.
            var duplicates = DuplicateDependencyCheck.Find(settings);
            if (duplicates.Count > 0) Debug.LogWarning(DuplicateDependencyCheck.Report(duplicates));
        }
    }
}
