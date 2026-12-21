#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Dravio.Core.Skin;
using UnityEditor;
using UnityEngine;

namespace Dravio.UI.Theme
{
    /// <summary>Kiểm FBX ngay trong Editor, kể cả trước khi có dòng duyệt hoặc cài Addressables.</summary>
    public sealed class DragonArtAudit
    {
        public const string ExternalRoot = "Assets/_Project/AddressableModels/";
        const string SkinRoot = "Assets/_Project/Resources/Skins/";
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public SkinModel Model;
        public string SkinId, Sha256;
        public Vector3 Size;
        public int ColliderCount, LodGroups;
        public bool Ready => Errors.Count == 0;

        [MenuItem("Dravio/Skin/Check selected dragon FBX")]
        static void CheckSelection()
        {
            var report = Read(AssetDatabase.GetAssetPath(Selection.activeObject));
            if (report.Ready) Debug.Log(report.ToString());
            else Debug.LogWarning(report.ToString());
        }

        public static DragonArtAudit Read(string path)
        {
            var report = new DragonArtAudit();
            var parts = path.Split('/');
            if ((!path.StartsWith(ExternalRoot, StringComparison.Ordinal) && !path.StartsWith(SkinRoot, StringComparison.Ordinal))
                || path.Substring(path.StartsWith(ExternalRoot, StringComparison.Ordinal) ? ExternalRoot.Length : SkinRoot.Length).Split('/').Length != 2
                || !path.EndsWith(".fbx", StringComparison.Ordinal))
            {
                report.Errors.Add("Chọn <skin>/model.dragon.FAM_00x.fbx trong " + SkinRoot + " hoặc " + ExternalRoot);
                return report;
            }
            string id = parts[parts.Length - 2], slot = Path.GetFileNameWithoutExtension(path);
            var model = new SkinModel {
                Slot = slot, Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                Clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview", StringComparison.Ordinal)).ToArray()
            };
            report = Inspect(model);
            report.SkinId = id;
            using (var hash = SHA256.Create())
            using (var stream = File.OpenRead(path))
                report.Sha256 = BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            var dir = SkinRoot + id + "/";
            if (File.Exists(dir + slot + ".fbx") && File.Exists(ExternalRoot + id + "/" + slot + ".fbx"))
                report.Errors.Add("Chỉ để FBX ở một nguồn.");
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(dir + "skin.txt");
            var manifest = SkinManifest.Parse(asset == null ? "" : asset.text);
            report.Errors.AddRange(manifest.Errors);
            string why = manifest.ReviewModel(slot, model.Tris);
            if (why != null) report.Errors.Add(why);
            else if (manifest.Approvals[slot].Sha256 != report.Sha256) report.Errors.Add("SHA-256 khác bản được duyệt.");
            if (AssetDatabase.GetDependencies(path).Any(file =>
                AssetImporter.GetAtPath(file) is TextureImporter t && new[] { "Android", "iPhone" }
                    .Any(platform => !t.GetPlatformTextureSettings(platform).format.ToString().StartsWith("ASTC", StringComparison.Ordinal))))
                report.Warnings.Add("Kiểm tra định dạng ASTC trên Android/iOS, có texture dùng cấu hình khác hoặc Automatic.");
            return report;
        }

        public static DragonArtAudit Inspect(SkinModel model)
        {
            var report = new DragonArtAudit { Model = model };
            var slot = SkinCatalog.Get(model.Slot);
            if (slot == null || !slot.Id.StartsWith("model.dragon.", StringComparison.Ordinal) || model.Prefab == null)
            {
                report.Errors.Add("Thiếu model hoặc sai slot rồng.");
                return report;
            }
            var root = model.Prefab;
            var renderers = SkinModel.LevelZero(root);
            model.Tris = SkinModel.CountTris(renderers);
            if (model.Tris <= 0 || model.Tris > slot.MaxTris) report.Errors.Add("LOD0 cần 1–" + slot.MaxTris + " tam giác.");
            var bounds = new Bounds();
            bool started = false;
            foreach (var renderer in renderers)
            {
                var b = renderer.localBounds;
                var matrix = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = matrix.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    if (started) bounds.Encapsulate(p);
                    else { bounds = new Bounds(p, Vector3.zero); started = true; }
                }
            }
            if (bounds.size.z <= 0.0001f || !float.IsFinite(bounds.size.sqrMagnitude))
                report.Errors.Add("Không có chiều dài hữu hạn theo +Z.");
            else
            {
                float scale = slot.SizeM / bounds.size.z;
                report.Size = bounds.size * scale;
                if (Mathf.Abs(bounds.min.y) * scale > .01f)
                    report.Warnings.Add("Chân lệch pivot Y trên 1 cm, ModelView sẽ căn lại.");
                if (report.Size.x > slot.SizeM * .48f + .01f || report.Size.y > slot.SizeM * .62f + .01f)
                    report.Warnings.Add("Rộng/cao vượt khối thử, kiểm tra cánh và khung hình.");
            }
            if (Quaternion.Angle(root.transform.localRotation, Quaternion.identity) > 1f)
                report.Warnings.Add("Root bị xoay, ModelView sẽ đặt lại hướng +Z.");
            report.ColliderCount = root.GetComponentsInChildren<Collider>(true).Length;
            if (report.ColliderCount > 0) report.Warnings.Add("Bỏ collider khỏi FBX, ModelView sẽ vô hiệu hóa khi tạo.");
            if (root.GetComponentInChildren<Rigidbody>(true) != null) report.Errors.Add("Không đặt Rigidbody trên phần hiển thị.");
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                report.LodGroups++;
                int previous = int.MaxValue;
                foreach (var level in group.GetLODs())
                {
                    int tris = SkinModel.CountTris(level.renderers);
                    if (tris <= 0 || tris > previous) report.Errors.Add("LOD rỗng hoặc nặng hơn mức gần.");
                    previous = tris;
                }
            }
            if (report.LodGroups == 0) report.Warnings.Add("Không có LODGroup trong FBX.");
            foreach (string state in new[] { "idle", "walk/move", "work", "attack", "windup/skill", "defeat/die" })
                if (!state.Split('/').Any(s => model.Clip(s) != null)) report.Warnings.Add("Thiếu clip " + state);
            return report;
        }

        public override string ToString() =>
            $"[Dravio] {SkinId}/{Model?.Slot} sha256:{Sha256} tris:{Model?.Tris} | m sau khi căn {Size:F2}, collider {ColliderCount}, LODGroup {LodGroups}." +
            "\nKiểm tra thủ công đầu rồng hướng +Z.\n" + string.Join("\n", Errors.Concat(Warnings));
    }
}
#endif
