using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Dravio.ArtReview
{
    /// <summary>Đọc số đo của một prefab/FBX trong Project. Chỉ đọc, không đổi asset hay cài đặt nhập.</summary>
    public static class ArtProbe
    {
        public static ArtReport Review(AlphaArtItem item, string path) => ArtGate.Review(item, Read(item, path));

        /// <summary>Tệp của từng mục trong thư mục nhận art Alpha; mục chưa có tệp thì trả null.</summary>
        public static string FindFile(AlphaArtItem item) => ModelsIn(item.Folder).FirstOrDefault(p => AlphaArtSpec.FromPath(p) == item);

        static IEnumerable<string> ModelsIn(string folder)
        {
            folder = folder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder)) return Enumerable.Empty<string>();
            // Prefab đứng trước FBX cùng tên: đó là bản đã ghép vật liệu.
            return AssetDatabase.FindAssets("t:GameObject", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .OrderBy(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(p => p, StringComparer.Ordinal);
        }

        public static ArtFacts Read(AlphaArtItem item, string path)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null) throw new ArgumentException("Không phải prefab hoặc FBX: " + path);
            var f = new ArtFacts { Path = path, LinearProject = PlayerSettings.colorSpace == ColorSpace.Linear };
            var files = Dependencies(path);

            var levels = Levels(root, out f.HasLodGroup);
            foreach (var level in levels) f.LodTris.Add(Tris(level));
            var box = Measure(root, levels[0]);
            f.SizeX = box.size.x; f.SizeY = box.size.y; f.SizeZ = box.size.z;
            f.CenterX = box.center.x; f.CenterZ = box.center.z; f.MinY = box.min.y;
            var scale = root.transform.localScale - Vector3.one;
            f.RootScaleError = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            f.RootTilt = Quaternion.Angle(root.transform.localRotation, Quaternion.identity);

            var materials = new HashSet<Material>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in renderer.sharedMaterials)
                    if (m == null) f.MissingMaterials++;
                    else materials.Add(m);
            f.Materials = materials.Count;
            f.BrokenShaders = materials.Count(m => m.shader == null || m.shader.name == "Hidden/InternalErrorShader");

            var skinned = levels[0].OfType<SkinnedMeshRenderer>().ToList();
            f.SkinnedMeshes = skinned.Count;
            f.Bones = skinned.SelectMany(s => s.bones).Where(b => b != null).Distinct().Count();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("sk_", StringComparison.Ordinal)) f.Sockets.Add(t.name);

            foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script == null) { f.MissingScripts++; continue; }
                string name = script.GetType().Name;
                if (f.Scripts.Contains(name)) continue;
                f.Scripts.Add(name);
                var source = MonoScript.FromMonoBehaviour(script);
                if (source != null && ArtGate.CopiesMaterial(source.text)) f.LeakyScripts.Add(name);
            }
            f.Rigidbodies = root.GetComponentsInChildren<Rigidbody>(true).Length;
            f.Colliders = root.GetComponentsInChildren<Collider>(true).Length;
            f.LightsOrCameras = root.GetComponentsInChildren<Light>(true).Length + root.GetComponentsInChildren<Camera>(true).Length;

            foreach (string file in files)
            {
                var importer = AssetImporter.GetAtPath(file);
                if (importer is ModelImporter model)
                {
                    f.MeshReadable |= model.isReadable;
                    foreach (var t in AssetDatabase.LoadAllAssetsAtPath(file).OfType<Texture>())
                        f.Textures.Add(new ArtTexture { Name = t.name, Embedded = true });
                }
                else if (importer is TextureImporter texture) f.Textures.Add(Texture(file, texture));
            }
            foreach (var clip in Clips(path))
                f.Clips.Add(new ArtClip { Name = clip.name, Legacy = clip.legacy, Seconds = clip.length, Loop = clip.isLooping, RootMotion = clip.hasRootCurves || clip.hasMotionCurves });
            Duplicates(item, path, files, f);
            return f;
        }

        static ArtTexture Texture(string file, TextureImporter importer)
        {
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var android = importer.GetPlatformTextureSettings("Android");
            return new ArtTexture
            {
                Name = Path.GetFileName(file), Width = width, Height = height, Readable = importer.isReadable,
                AndroidFormat = android.overridden ? android.format.ToString() : null,
            };
        }

        /// <summary>Mọi clip đi cùng model: trong FBX, trong tệp .anim và trong Animator Controller mà prefab dùng.</summary>
        public static List<AnimationClip> Clips(string path) => Dependencies(path)
            .Where(p => AssetImporter.GetAtPath(p) is ModelImporter || p.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
            .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview", StringComparison.Ordinal)).Distinct().ToList();

        /// <summary>Tệp của dự án mà model kéo theo, gồm chính nó.</summary>
        public static List<string> Dependencies(string path) => AssetDatabase.GetDependencies(path, true).Where(p =>
            p.StartsWith("Assets/", StringComparison.Ordinal) && !p.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
            && !p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p, StringComparer.Ordinal).ToList();

        /// <summary>Renderer theo từng mức LOD. Phần nằm ngoài LODGroup luôn hiện nên tính vào mọi mức.</summary>
        public static List<HashSet<Renderer>> Levels(GameObject root, out bool hasGroup)
        {
            var always = new HashSet<Renderer>(root.GetComponentsInChildren<Renderer>(true));
            var levels = new List<HashSet<Renderer>>();
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                for (int i = 0; i < lods.Length; i++)
                {
                    if (levels.Count <= i) levels.Add(new HashSet<Renderer>());
                    foreach (var r in lods[i].renderers)
                    {
                        if (r == null) continue;
                        levels[i].Add(r);
                        always.Remove(r);
                    }
                }
            }
            hasGroup = levels.Count > 0;
            if (!hasGroup) levels.Add(new HashSet<Renderer>());
            foreach (var level in levels) level.UnionWith(always);
            return levels;
        }

        static Mesh MeshOf(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh
            : r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;

        static int Tris(IEnumerable<Renderer> renderers)
        {
            long n = 0;
            foreach (var mesh in renderers.Select(MeshOf))
            {
                if (mesh == null) continue;
                for (int i = 0; i < mesh.subMeshCount; i++)
                    if (mesh.GetTopology(i) == MeshTopology.Triangles) n += mesh.GetIndexCount(i) / 3;
            }
            return (int)Math.Min(n, int.MaxValue);
        }

        /// <summary>Khối bao ở tư thế gốc, trong không gian của gốc model (không gồm transform của chính gốc).</summary>
        public static Bounds Measure(GameObject root, IEnumerable<Renderer> renderers)
        {
            var box = new Bounds();
            bool started = false;
            foreach (var r in renderers)
            {
                var mesh = MeshOf(r);
                if (mesh == null) continue;
                var toWorld = r.transform.localToWorldMatrix;
                // Mesh có xương nằm theo xương, không theo transform của renderer.
                if (r is SkinnedMeshRenderer s && s.bones.Length > 0 && s.bones[0] != null && mesh.bindposes.Length > 0)
                    toWorld = s.bones[0].localToWorldMatrix * mesh.bindposes[0];
                var toRoot = root.transform.worldToLocalMatrix * toWorld;
                Vector3 min = mesh.bounds.min, max = mesh.bounds.max;
                for (int i = 0; i < 8; i++)
                {
                    var p = toRoot.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z));
                    if (started) box.Encapsulate(p);
                    else { box = new Bounds(p, Vector3.zero); started = true; }
                }
            }
            return box;
        }

        static void Duplicates(AlphaArtItem item, string path, List<string> files, ArtFacts f)
        {
            // Công trình và rồng nằm ở hai nhóm tải: tệp dùng ở cả hai phía sẽ bị chép vào từng gói.
            var groups = new List<KeyValuePair<string, IEnumerable<string>>> { Group(item.Kind.ToString(), files) };
            foreach (var other in AlphaArtSpec.Items.GroupBy(i => i.Folder))
                foreach (string model in ModelsIn(other.Key))
                    if (model != path) groups.Add(Group(other.First().Kind.ToString(), Dependencies(model)));
            var shared = ArtGate.SharedAcrossGroups(groups);

            // Gói com.dravio.dragon-addressables là tùy chọn nên gọi qua reflection, không tham chiếu cứng.
            var check = Type.GetType("Dravio.DragonAddressables.Editor.DuplicateDependencyCheck, Dravio.DragonAddressables.Editor")?.GetMethod("DuplicatePaths");
            f.AddressablesInstalled = check != null;
            if (check != null) shared.UnionWith((string[])check.Invoke(null, null));
            f.Duplicates.AddRange(shared.Where(files.Contains));
        }

        static KeyValuePair<string, IEnumerable<string>> Group(string name, IEnumerable<string> files) =>
            new KeyValuePair<string, IEnumerable<string>>(name, files);
    }
}
