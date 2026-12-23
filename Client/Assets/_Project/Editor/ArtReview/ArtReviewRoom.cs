using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Core.Skin;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Dravio.ArtReview
{
    /// <summary>
    /// Phòng duyệt art: scene tạm trong bộ nhớ, không có tệp nên không thể vào build. Dùng lại camera, đèn, sương, màu cỏ
    /// và bóng tiếp xúc của đảo thật (IslandCamera, IslandAtmosphere, OrganicSurface) để màu duyệt ở đây khớp trong game.
    /// </summary>
    public sealed class ArtReviewRoom
    {
        const string RootName = "[Dravio] Phòng duyệt Art";
        const float GroundHalf = 60f, GridHalf = 6f;
        /// <summary>Gần hơn mức zoom của game, chỉ để soi chi tiết.</summary>
        public const float InspectDistance = 9f;

        GameObject _root, _grid, _subject, _shadow;
        IslandCamera _camera;
        IslandAtmosphere _atmosphere;
        readonly List<Object> _owned = new List<Object>();

        Mesh _gridMesh;
        Material _lines;
        bool _night;
        PlayableGraph _graph;
        AnimationClipPlayable _playable;
        double _clipStart;

        public AnimationClip Playing { get; private set; }
        public bool Ready => _root != null;
        public IslandShadowPlan Shadows => _atmosphere != null ? _atmosphere.Plan : default;

        /// <summary>Mở scene mới. Hỏi lưu scene đang sửa trước; bấm Hủy thì giữ nguyên.</summary>
        public bool Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            Dispose();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Build();
            return true;
        }

        /// <summary>Sau khi Unity biên dịch lại, scene còn nhưng tham chiếu đã mất: dựng lại tại chỗ.</summary>
        public bool Reattach()
        {
            if (Ready || EditorApplication.isPlayingOrWillChangePlaymode) return Ready;
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || !string.IsNullOrEmpty(scene.path)) return false;
            bool found = false;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == RootName) { Object.DestroyImmediate(go); found = true; }
            if (found) Build();
            return found;
        }

        void Build()
        {
            Skin.Init(); // Cùng bộ màu người dùng đang chọn trong game.
            _root = new GameObject(RootName) { tag = "EditorOnly" };

            var cam = new GameObject("Camera") { tag = "MainCamera" };
            cam.transform.SetParent(_root.transform, false);
            cam.AddComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            _camera = cam.AddComponent<IslandCamera>();
            _camera.Init(new Rect(-GroundHalf, -GroundHalf, GroundHalf * 2, GroundHalf * 2), Vector3.zero);

            _atmosphere = IslandAtmosphere.Attach(_root, _camera);
            Ground();
            View(IslandCamera.NearDistance);
        }

        public void Dispose()
        {
            Clear();
            if (_atmosphere != null) _atmosphere.SetVisible(false);
            if (_root != null) Object.DestroyImmediate(_root);
            foreach (var o in _owned) if (o != null) Object.DestroyImmediate(o);
            _owned.Clear();
            _root = _grid = null;
        }

        public void View(float distance)
        {
            if (!Ready) return;
            _camera.MoveTo(Vector3.zero, distance, instant: true);
            _atmosphere.SetNight(_night ? 1 : 0);
            // MoveTo không cho gần hơn mức gần nhất của game.
            if (distance < IslandCamera.NearDistance)
                _camera.transform.position = _camera.Focus - _camera.transform.forward * distance;
            Repaint();
        }

        public void Night(bool night, float distance)
        {
            _night = night;
            View(distance);
        }

        /// <param name="gameFit">true: co giãn và căn chân như ModelView trong game; false: giữ nguyên pivot và tỷ lệ của tệp.</param>
        public void Show(string path, AlphaArtItem item, int footprint, bool gameFit, int quarterTurns, int lod)
        {
            if (!Ready) return;
            Clear();
            Grid(footprint);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return;
            bool building = item == null || item.Kind == ArtKind.Building;

            _subject = new GameObject("Model");
            _subject.transform.SetParent(_root.transform, false);
            var model = Object.Instantiate(asset, _subject.transform, false);
            model.name = asset.name;
            if (gameFit)
            {
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                var box = ArtProbe.Measure(model, ArtProbe.Levels(model, out _)[0]);
                float measured = building ? Mathf.Max(box.size.x, box.size.z) : box.size.z;
                float target = building ? footprint - AlphaArtSpec.FootprintMargin : SkinCatalog.Get("model.dragon.FAM_001").SizeM;
                float k = measured > 1e-4f ? target / measured : 1f;
                model.transform.localScale = Vector3.one * k;
                model.transform.localPosition = new Vector3(building ? -box.center.x : 0, -box.min.y, building ? -box.center.z : 0) * k;
            }
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                bool opaque = r is MeshRenderer || r is SkinnedMeshRenderer;
                foreach (var m in r.sharedMaterials) if (m == null || m.renderQueue >= 3000) opaque = false;
                IslandAtmosphere.Caster(r, opaque);
            }
            foreach (var group in model.GetComponentsInChildren<LODGroup>(true)) group.ForceLOD(lod);
            // Công trình trong game quay 180° so với tệp (WorldBuilding.Facing).
            _subject.transform.localRotation = Quaternion.Euler(0, (building ? 180f : 0f) + 90f * quarterTurns, 0);

            // Cùng cỡ và độ lệch với IslandWorld.
            _shadow = Quad("ContactShadow", building ? new Vector3(.30f, .028f, -.30f) : new Vector3(0, .028f, 0),
                building ? new Vector2(footprint * 1.35f, footprint * 1.2f) : new Vector2(1.4f, 1.75f), WorldKit.ContactShadowMaterial());
            Repaint();
        }

        public void Clear()
        {
            StopClip();
            if (_subject != null) Object.DestroyImmediate(_subject);
            if (_shadow != null) Object.DestroyImmediate(_shadow);
        }

        /// <summary>Phát clip bằng Playables như ModelView; clip một lần được lặp lại để dễ xem.</summary>
        public bool Play(AnimationClip clip)
        {
            StopClip();
            if (_subject == null || clip == null || clip.legacy) return false;
            var animator = _subject.GetComponentInChildren<Animator>(true);
            if (animator == null) animator = _subject.transform.GetChild(0).gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.fireEvents = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _playable = AnimationPlayableUtilities.PlayClip(animator, clip, out _graph);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _clipStart = EditorApplication.timeSinceStartup;
            Playing = clip;
            return true;
        }

        public void StopClip()
        {
            if (_graph.IsValid()) _graph.Destroy();
            Playing = null;
        }

        /// <summary>Gọi mỗi nhịp Editor. Trả true khi đang có clip chạy.</summary>
        public bool Tick()
        {
            if (Playing == null || !_graph.IsValid()) return false;
            double t = EditorApplication.timeSinceStartup - _clipStart;
            _playable.SetTime(Playing.length > 0 ? t % Playing.length : 0);
            _graph.Evaluate(0);
            Repaint();
            return true;
        }

        static void Repaint()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        // --- Nền và lưới ---

        void Ground()
        {
            var lawn = WorldKit.Pal("lawn", "#AECB70");
            const int n = 60;
            const float step = GroundHalf * 2 / n;
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                float px = x * step - GroundHalf, pz = z * step - GroundHalf;
                v.Add(new Vector3(px, 0, pz));
                // Cùng độ loang với cỏ đảo (OrganicIslandMesh.Grass). Shader tự đổi sRGB sang Linear.
                var tone = lawn * (1f + IslandVisualGeometry.Noise(px * .18f, pz * .18f, 3) * .07f);
                tone.a = 1;
                c.Add(tone);
                if (x == n || z == n) continue;
                int i = z * (n + 1) + x;
                t.AddRange(new[] { i, i + n + 1, i + n + 2, i, i + n + 2, i + 1 });
            }
            var mesh = Own(new Mesh { name = "Lawn" });
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            var r = Part("Lawn", _root.transform, mesh, Own(OrganicIslandMesh.MaterialFor("DravioOrganicSurface")));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
        }

        /// <summary>Lưới 1 m, khung vàng là ô đất đang chọn, khung trắng là 1 × 1, 2 × 2, 3 × 3, cọc trắng cao 1 m. Dấu đỏ là pivot, vạch xanh là +Z.</summary>
        void Grid(int footprint)
        {
            if (_grid != null) Object.DestroyImmediate(_grid);
            _grid = new GameObject("Grid");
            _grid.transform.SetParent(_root.transform, false);
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            void Bar(Vector3 a, Vector3 b, float width, Color color, float y)
            {
                var side = Vector3.Cross(Vector3.up, (b - a).normalized) * (width / 2);
                int i = v.Count;
                foreach (var p in new[] { a - side, a + side, b + side, b - side }) { v.Add(new Vector3(p.x, y, p.z)); c.Add(color.linear); }
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            void Frame(Vector3 center, float size, Color color, float width)
            {
                float h = size / 2;
                Vector3 a = center + new Vector3(-h, 0, -h), b = center + new Vector3(-h, 0, h), d = center + new Vector3(h, 0, h), e = center + new Vector3(h, 0, -h);
                Bar(a, b, width, color, .036f); Bar(b, d, width, color, .036f); Bar(d, e, width, color, .036f); Bar(e, a, width, color, .036f);
            }
            var line = new Color(1f, .97f, .88f, .35f);
            // Ô lẻ thì pivot nằm giữa một ô, ô chẵn thì nằm trên giao điểm lưới.
            float offset = footprint % 2 == 1 ? .5f : 0;
            for (float p = -GridHalf + offset; p <= GridHalf; p += 1f)
            {
                Bar(new Vector3(p, 0, -GridHalf), new Vector3(p, 0, GridHalf), .03f, line, .02f);
                Bar(new Vector3(-GridHalf, 0, p), new Vector3(GridHalf, 0, p), .03f, line, .02f);
            }
            var frame = new Color(1f, .82f, .35f, .95f);
            Frame(Vector3.zero, footprint, frame, .07f);
            var sample = new Color(1f, 1f, 1f, .8f);
            for (int size = 1; size <= 3; size++) if (size != footprint) Frame(Vector3.zero, size, sample, .05f);
            Bar(new Vector3(-.25f, 0, 0), new Vector3(.25f, 0, 0), .05f, Color.red, .04f);
            Bar(new Vector3(0, 0, -.25f), new Vector3(0, 0, .25f), .05f, Color.red, .04f);
            Bar(new Vector3(0, 0, .25f), new Vector3(0, 0, footprint / 2f + .6f), .04f, new Color(.2f, .45f, 1f), .04f);

            if (_gridMesh == null) _gridMesh = Own(new Mesh { name = "Grid" });
            _gridMesh.Clear();
            _gridMesh.SetVertices(v); _gridMesh.SetColors(c); _gridMesh.SetTriangles(t, 0);
            _gridMesh.RecalculateBounds();
            var r = Part("Lines", _grid.transform, _gridMesh, Lines());
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var pole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pole.name = "Cọc 1 m";
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(_grid.transform, false);
            pole.transform.localScale = new Vector3(.06f, 1f, .06f);
            pole.transform.localPosition = new Vector3(footprint / 2f + .5f, .5f, footprint / 2f + .5f);
            pole.GetComponent<Renderer>().sharedMaterial = WorldKit.SolidMaterial(Color.white);
        }

        Material Lines()
        {
            if (_lines == null) _lines = Own(new Material(Shader.Find("Sprites/Default")) { name = "Art review lines" });
            return _lines;
        }

        GameObject Quad(string name, Vector3 at, Vector2 size, Material material)
        {
            var mesh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            mesh.name = name;
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(_root.transform, false);
            mesh.transform.localPosition = at;
            mesh.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            mesh.transform.localScale = new Vector3(size.x, size.y, 1);
            var r = mesh.GetComponent<Renderer>();
            r.sharedMaterial = material;
            IslandAtmosphere.Caster(r, false);
            return mesh;
        }

        static MeshRenderer Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return r;
        }

        T Own<T>(T asset) where T : Object
        {
            _owned.Add(asset);
            return asset;
        }
    }
}
