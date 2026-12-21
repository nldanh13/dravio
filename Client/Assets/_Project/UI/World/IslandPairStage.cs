using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dravio.UI.World
{
    /// <summary>Independent camera portrait for a dragon or its selected pair. Receives public traits only.</summary>
    public sealed partial class IslandPairStage : IDisposable
    {
        const int Layer = 28;
        const float Focus = .76f;
        // Keep concurrent viewports apart even for two open panels on the same layer.
        static readonly HashSet<int> Slots = new HashSet<int>();
        readonly int _slot;
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly Transform _stage, _motes, _bloom, _petals;
        readonly Canvas _canvas;
        readonly Camera _camera;
        readonly Material _material;
        readonly RawImage _image;
        readonly Dragon _a, _b;
        readonly bool _pair;
        RenderTexture _target;
        bool _disposed, _confirmed;
        float _phase, _idle;

        sealed class Dragon
        {
            public Transform Root, Head, Eyes, Jaw, Tail, Left, Right;
            public DragonVisual Visual;
            public float Scale, Side, Offset, TailYaw;
        }

        public IslandPairStage(RectTransform parent, string speciesA, string speciesB,
            string elementA = null, string elementB = null, string ageA = null, string ageB = null,
            IReadOnlyDictionary<string, string> genesA = null, IReadOnlyDictionary<string, string> genesB = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            var a = SpeciesCatalog.P1.Get(speciesA);
            var b = SpeciesCatalog.P1.Get(speciesB);
            _pair = a != null && b != null;
            _canvas = parent.GetComponentInParent<Canvas>();
            _image = Ui.Stretch(Ui.Node("PairStage", parent)).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _stage = Node("PairPortrait", null);
            int slot = 0;
            while (!Slots.Add(slot)) slot++;
            _slot = slot;
            _stage.position = new Vector3(0, -3200, 48 * slot);
            try
            {
                _camera = Node("GardenCamera", _stage).gameObject.AddComponent<Camera>();
                _camera.enabled = false;
                _camera.orthographic = true;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Tokens.BgPanelOpaque;
                _camera.nearClipPlane = .1f;
                _camera.farClipPlane = 24;
                _camera.allowHDR = _camera.useOcclusionCulling = false;
                _camera.cullingMask = 1 << Layer;
                _camera.transform.localRotation = Quaternion.Euler(16, 0, 0);
                _camera.transform.localPosition = Vector3.up * Focus - _camera.transform.forward * 10;
                var shader = Shader.Find("Hidden/Dravio/IslandBattle");
                _material = shader != null && shader.isSupported ? new Material(shader)
                    : OrganicIslandMesh.MaterialFor("DravioOrganicSurface");
                Color Tint(SpeciesDef def, string element) => def == null ? Tokens.Placeholder :
                    Tokens.Element(string.IsNullOrEmpty(element) ? def.Element : element);
                var left = Tint(a, elementA);
                var right = Tint(b, elementB);
                _a = BuildDragon(a, 1, left, ageA, new PortraitTraits(genesA));
                _b = BuildDragon(b, -1, right, ageB, new PortraitTraits(genesB));
                Sunset();
                Garden();
                _motes = Fireflies(left, right, false);
                if (_pair)
                {
                    _petals = Fireflies(left, right, true);
                    _bloom = Blossom(left, right);
                }
                Render(0);
            }
            catch { Dispose(); throw; }
        }

        static Transform Node(string name, Transform parent)
        {
            var node = new GameObject(name) { layer = Layer }.transform;
            node.SetParent(parent, false);
            return node;
        }

        static Vector3 V(V3 p) => new Vector3(p.X, p.Y, p.Z);

        Transform Part(Transform parent, string name, ProcMesh shape, Func<string, V3, Color> paint, V3 pivot = default)
        {
            if (shape == null || shape.TriangleCount == 0) return null;
            var node = Node(name, parent);
            node.localPosition = V(pivot);
            int count = shape.TriangleCount * 3;
            var vertices = new Vector3[count];
            var indices = new int[count];
            var colors = new Color32[count];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int i = 0;
            foreach (var key in shape.Keys)
            foreach (var point in shape.Parts[key])
            {
                var color = paint(key, point);
                vertices[i] = V(point);
                indices[i] = i;
                colors[i++] = linear ? color.linear : color;
            }
            var mesh = new Mesh { name = "Pair_" + name };
            _meshes.Add(mesh);
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            OrganicIslandMesh.Attach(node.gameObject, mesh, _material);
            return node;
        }

        Dragon BuildDragon(SpeciesDef species, float side, Color element, string stage, PortraitTraits traits)
        {
            if (species == null) return null;
            int age = stage == "baby" ? 0 : stage == "juvenile" ? 1 : 2;
            float ageScale = age == 0 ? .77f : age == 1 ? .89f : 1;
            var d = new Dragon
            {
                Root = Node(side > 0 ? "ParentA" : "ParentB", _stage),
                Side = side, TailYaw = species.FamilyId == "FAM_006" ? 31 : 11
            };
            d.Visual = DragonVisual.Spawn(d.Root, species.FamilyId, element);
            if (d.Visual != null)
            {
                d.Scale = Mathf.Min(1.13f, 1.6f / d.Visual.Height, 2.2f / d.Visual.Length) * ageScale;
                d.Offset = _pair ? .255f + .4f * d.Visual.Length * d.Scale : .22f;
                return d;
            }
            var model = DragonShapes.Build(species.FamilyId, age, true);
            var eyes = Portrait(model, age);
            d.Scale = Mathf.Min(1.13f, 1.6f / model.HeadTop.Y) * ageScale;
            // Leave a little room between snouts, including the longer sea-dragon muzzle.
            d.Offset = _pair ? .255f + (.74f * model.HeadPivot.Z - side * .66f * model.HeadPivot.X +
                .4f * DragonShapes.HeadScale(age)) * d.Scale : .22f;
            var palette = new Dictionary<string, Color> {
                ["glint"] = Glow(Color.white), ["cheek"] = MeshKit.Nature("flower"),
                ["iris"] = Color.Lerp(element, Color.black, .56f),
                ["scales"] = Color.Lerp(element, Tokens.Element("light"), .55f)
            };
            var coat = traits.Apply(model, age, element, palette);
            Color Paint(string key, V3 point)
            {
                if (!palette.TryGetValue(key, out var color)) palette[key] = color = MeshKit.Dragon(key, coat);
                return color;
            }
            Part(d.Root, "Body", model.Body, Paint);
            d.Head = Part(d.Root, "Head", model.Head, Paint, model.HeadPivot);
            d.Eyes = Part(d.Head, "Eyes", eyes, Paint, V3.Up * .058f * DragonShapes.HeadScale(age));
            d.Jaw = Part(d.Head, "Jaw", model.Jaw, Paint, model.JawPivot);
            d.Tail = Part(d.Root, "Tail", model.Tail, Paint, model.TailPivot);
            d.Left = Part(d.Root, "WingL", model.WingL, Paint, model.WingLPivot);
            d.Right = Part(d.Root, "WingR", model.WingR, Paint, model.WingRPivot);
            return d;
        }

        static float Ease(float t, float start, float end) => Mathf.SmoothStep(0, 1, (t - start) / (end - start));

        void Pose(Dragon d, float t, bool celebrate)
        {
            if (d == null) return;
            float dir = d.Side;
            float local = t + (celebrate ? _phase : 0) + (dir > 0 ? 0 : .62f);
            float call = local % 5.5f;
            float answer = Ease(call, .9f, 1.3f) * (1 - Ease(call, 1.4f, 1.9f));
            float blink = Mathf.Clamp01(1 - Mathf.Abs(local % 3.68f - 2.2f) / .098f);
            float nod = celebrate ? Ease(t, .09f, .61f) * (1 - Ease(t, .75f, 1.13f)) : 0;
            float delight = celebrate ? Ease(t, .78f, 1.17f) * (1 - Ease(t, 1.39f, 1.98f)) : 0;
            float greet = celebrate ? 0 : (1 - Ease(t, .05f, .52f));
            float breathing = .021f * Mathf.Sin(2.61f * local);
            float yaw = _pair ? 129 : 143;
            d.Root.localPosition = new Vector3(-dir * (d.Offset - .21f * nod), 0, 0);
            d.Root.localRotation = Quaternion.Euler(0, dir * yaw, 0);
            d.Root.localScale = d.Scale * new Vector3(1, 1 + breathing - .08f * nod + .05f * delight, 1);
            if (d.Visual != null)
            {
                float gesture = t - _gestureStart;
                if (!_pair && gesture >= 0 && gesture < 1.35f && !DisplaySettings.ReducedMotion)
                    d.Visual.Sample(DragonPose.Happy, gesture / 1.35f);
                else if (celebrate && t < 1.98f) d.Visual.Sample(DragonPose.Happy, t / 1.98f);
                else d.Visual.Sample(DragonPose.Idle, local, loop: true);
                return;
            }
            d.Head.localRotation = Quaternion.Euler(
                -11 + 4 * Mathf.Sin(local * 2.1f) + 15 * nod - 13 * delight + 10 * greet,
                dir * (_pair ? -17 + 12 * Mathf.Sin(local * 1.38f) - 16 * nod : 11 + 13 * Mathf.Sin(t * 1.4f)),
                dir * (5 + 9 * answer - 9 * delight + 3 * Mathf.Sin(local * 2)));
            d.Eyes.localScale = new Vector3(1, 1 - .91f * Mathf.Max(blink, nod), 1);
            d.Jaw.localRotation = Quaternion.Euler(3 + 16 * answer + 23 * delight, 0, 0);
            d.Tail.localRotation = Quaternion.Euler(8 + 5 * Mathf.Sin(local * 3.2f), dir * (11 * Mathf.Sin(local * 2.1f) + d.TailYaw), 0);
            float wing = 17 + 6 * Mathf.Sin(2.9f * local) + 21 * delight * Mathf.Sin(16 * local);
            if (d.Left != null) d.Left.localRotation = Quaternion.Euler(0, 0, -wing);
            if (d.Right != null) d.Right.localRotation = Quaternion.Euler(0, 0, wing);
        }

        // Single-dragon gestures are cosmetic. They never advance the biology clock.
        float _gestureStart = -10;
        bool _flight;

        public void Greet(float elapsedSeconds, bool flight)
        {
            if (_pair || _a == null || _disposed || elapsedSeconds - _gestureStart < 1.35f) return;
            _gestureStart = elapsedSeconds;
            _flight = flight;
        }

        void Gesture(float elapsed)
        {
            float t = elapsed - _gestureStart;
            if (_a == null || t < 0 || t >= 1.35f || DisplaySettings.ReducedMotion) return;
            float motion = Ease(t, 0, .2f) * (1 - Ease(t, 1, 1.35f));
            float u = Mathf.Clamp01((t - .19f) / .86f);
            float arc = 4 * u * (1 - u);
            float dip = Ease(t, 0, .15f) * (1 - Ease(t, .15f, .24f))
                      + Ease(t, .94f, 1.05f) * (1 - Ease(t, 1.05f, 1.29f));
            if (_flight)
            {
                _a.Root.localPosition += Vector3.up * (.29f * arc - .05f * dip);
                _a.Root.localRotation = Quaternion.Euler(7 * dip, 143 - 15 * arc, -7 * arc);
                float open = 17 + motion * (22 + 31 * Mathf.Sin((t - .17f) * Tau * 3.25f));
                if (_a.Left != null) _a.Left.localRotation = Quaternion.Euler(0, 0, -open);
                if (_a.Right != null) _a.Right.localRotation = Quaternion.Euler(0, 0, open);
            }
            else if (_a.Visual == null)
            {
                _a.Eyes.localScale = new Vector3(1, 1 - .9f * motion, 1);
                _a.Head.localRotation = Quaternion.Euler(-11 - 15 * motion, 11 + 20 * motion, 4 + 13 * motion);
                _a.Jaw.localRotation = Quaternion.Euler(3 + 17 * motion, 0, 0);
            }
            if (_a.Tail != null) _a.Tail.localRotation = Quaternion.Euler(10, _a.TailYaw + 26 * motion * Mathf.Sin(Tau * 2 * t), 0);
        }

        // Time is relative to selection or the verified start. Jump to 2.4s to skip.
        public void Render(float elapsedSeconds, bool confirmed = false)
        {
            if (_disposed || _camera == null) return;
            if (_image == null || !_image.isActiveAndEnabled) { _camera.enabled = false; return; }
            var size = _image.rectTransform.rect.size;
            if (size.x < 2 || size.y < 2) { _camera.enabled = false; return; }
            Resize(size);
            float t = DisplaySettings.ReducedMotion ? 2.6f : Mathf.Max(0, elapsedSeconds);
            bool celebrate = confirmed && _pair;
            // Preserve wing and breathing phases when the start command returns mid-idle.
            if (DisplaySettings.ReducedMotion) _idle = _phase = 0;
            else if (!celebrate) _idle = t;
            else if (!_confirmed) _phase = _idle;
            _confirmed = celebrate;
            Pose(_a, t, celebrate);
            Pose(_b, t, celebrate);
            _motes.localPosition = Vector3.up * (.72f + .059f * Mathf.Sin(2.22f * (t + (celebrate ? _phase : 0))));
            if (!_pair) { Gesture(elapsedSeconds); return; }
            float flash = celebrate ? Ease(t, .64f, .99f) * (1 - Ease(t, 1.23f, 1.91f)) : 0;
            _petals.gameObject.SetActive(flash > 0);
            _petals.localScale = Vector3.one * flash * (.28f + .85f * Ease(t, .64f, 1.87f));
            _petals.localRotation = Quaternion.Euler(0, 0, 32 * t);
            float rise = celebrate ? Ease(t, .52f, 1.37f) : 0;
            _bloom.gameObject.SetActive(rise > 0);
            _bloom.localPosition = new Vector3(0, .48f + 1.21f * rise + .036f * Mathf.Sin(3 * t), -.67f);
            _bloom.localScale = Vector3.one * (rise * (.85f + .31f * flash));
        }

        void Resize(Vector2 size)
        {
            _camera.aspect = size.x / size.y;
            _camera.orthographicSize = Mathf.Max(_pair ? 1.34f : 1.26f, (_pair ? 2.80f : 1.65f) / _camera.aspect);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            float scale = Mathf.Min(_canvas == null ? 2 : _canvas.scaleFactor * 2, 1440 / Mathf.Max(size.x, size.y));
            int w = Mathf.Max(2, Mathf.RoundToInt(size.x * scale));
            int h = Mathf.Max(2, Mathf.RoundToInt(size.y * scale));
            if (_target == null || _target.width != w || _target.height != h || !_target.IsCreated())
            {
                ReleaseTarget();
                _target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
                    { name = "PairPortrait", filterMode = FilterMode.Bilinear };
                if (!_target.Create()) { ReleaseTarget(); return; }
                _camera.targetTexture = _target;
                _image.texture = _target;
            }
            _camera.enabled = true;
        }

        void ReleaseTarget()
        {
            if (_camera != null) { _camera.enabled = false; _camera.targetTexture = null; }
            if (_image != null) _image.texture = null;
            if (_target == null) return;
            _target.Release();
            Object.Destroy(_target);
            _target = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Slots.Remove(_slot);
            ReleaseTarget();
            if (_stage != null) { _stage.gameObject.SetActive(false); Object.Destroy(_stage.gameObject); }
            if (_image != null) { _image.gameObject.SetActive(false); Object.Destroy(_image.gameObject); }
            foreach (var mesh in _meshes) Object.Destroy(mesh);
            if (_material != null) Object.Destroy(_material);
        }
    }
}
