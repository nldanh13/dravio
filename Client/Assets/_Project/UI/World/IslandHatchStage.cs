#if UNITY_EDITOR || UNITY_STANDALONE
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
    /// <summary>One isolated S36/S39 portrait. Only an explicit reveal may unseal the shell.</summary>
    public sealed partial class IslandHatchStage : IDisposable
    {
        const int Layer = 29;
        const float Focus = 1.06f, Break = 1.45f;
        readonly List<Mesh> _meshes = new List<Mesh>();
        readonly Transform[] _pieces = new Transform[12], _cracks = new Transform[3];
        readonly Transform _stage, _egg, _rays, _motes;
        readonly RawImage _image;
        readonly Camera _camera;
        readonly Canvas _canvas;
        readonly Material _material;
        readonly SpeciesDef _species;
        readonly Color _element;
        readonly PortraitTraits _traits;
        Transform _baby, _head, _jaw, _tail, _left, _right;
        DragonVisual _visual;
        float _size;
        RenderTexture _target;
        bool _disposed;

        public IslandHatchStage(RectTransform parent, string speciesId, string elementId = null,
            IReadOnlyDictionary<string, string> genes = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            _species = SpeciesCatalog.P1.Get(speciesId);
            _traits = new PortraitTraits(genes);
            _element = _species == null ? Tokens.Placeholder :
                Tokens.Element(string.IsNullOrEmpty(elementId) ? _species.Element : elementId);
            _canvas = parent.GetComponentInParent<Canvas>();
            _image = Ui.Stretch(Ui.Node("HatchStage", parent)).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _stage = Node("HatchPortrait", null);
            _stage.position = new Vector3(0, -2500, 0);
            try
            {
                _camera = Node("NestCamera", _stage).gameObject.AddComponent<Camera>();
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

                Backdrop();
                _motes = Sparkles(false);
                _rays = Sparkles(true);
                Nest();
                _egg = Node("Egg", _stage);
                Shell();
                RenderEmpty();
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

        // A single material per stage, a single renderer per independently animated piece.
        Transform Part(Transform parent, string name, ProcMesh data, Func<string, V3, Color> paint,
            V3 pivot = default)
        {
            if (data == null || data.TriangleCount == 0) return null;
            var node = Node(name, parent);
            node.localPosition = V(pivot);
            int count = data.TriangleCount * 3;
            var vertices = new Vector3[count];
            var indices = new int[count];
            var colors = new Color32[count];
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int i = 0;
            foreach (string key in data.Keys)
            foreach (var point in data.Parts[key])
            {
                var color = paint(key, point);
                vertices[i] = V(point);
                indices[i] = i;
                colors[i++] = linear ? color.linear : color;
            }
            var mesh = new Mesh { name = "Nest_" + name };
            _meshes.Add(mesh);
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            OrganicIslandMesh.Attach(node.gameObject, mesh, _material);
            return node;
        }

        void Newborn()
        {
            // Resolve art only after reveal, even with a warm skin cache.
            _baby = Node("Hatchling", _stage);
            _visual = DragonVisual.Spawn(_baby, _species.FamilyId, _element);
            if (_visual != null)
            {
                _size = Mathf.Min(1.64f, 1.93f / _visual.Height, 2.4f / _visual.Length);
                return;
            }
            var rig = DragonShapes.Build(_species.FamilyId, 0, true);
            Portrait(rig);
            _size = Mathf.Min(1.64f, 1.93f / rig.HeadTop.Y);
            var palette = new Dictionary<string, Color> {
                ["glint"] = Glow(Color.white), ["cheek"] = MeshKit.Nature("flower")
            };
            var coat = _traits.Apply(rig, 0, _element, palette);
            Color Tint(string key, V3 p)
            {
                if (!palette.TryGetValue(key, out var color))
                    palette[key] = color = MeshKit.Dragon(key, coat);
                return color;
            }
            Part(_baby, "Body", rig.Body, Tint);
            _head = Part(_baby, "Head", rig.Head, Tint, rig.HeadPivot);
            _head.localScale = Vector3.one * 1.15f;
            _jaw = Part(_head, "Jaw", rig.Jaw, Tint, rig.JawPivot);
            _tail = Part(_baby, "Tail", rig.Tail, Tint, rig.TailPivot);
            _left = Part(_baby, "WingL", rig.WingL, Tint, rig.WingLPivot);
            _right = Part(_baby, "WingR", rig.WingR, Tint, rig.WingRPivot);
        }

        static float Ease(float t, float start, float end) => Mathf.SmoothStep(0, 1, (t - start) / (end - start));

        void PoseBaby(float t)
        {
            if (_baby == null) Newborn();
            _baby.gameObject.SetActive(true);
            float peek = Ease(t, Break, 1.87f), stand = Ease(t, 1.95f, 2.25f);
            float chirp = Ease(t, 2.02f, 2.19f) * (1 - Ease(t, 2.28f, 2.54f));
            float hop = Mathf.Clamp01((t - 2.04f) / .38f);
            float lift = .8f * hop * (1 - hop);
            float squash = Ease(t, 2.35f, 2.43f) * (1 - Ease(t, 2.43f, 2.59f));
            float breath = Mathf.Sin(3.3f * t), wag = Mathf.Sin(2.6f * t);
            float scale = _size * (.68f * peek + .32f * stand);
            _baby.localPosition = new Vector3(-.20f * stand, .32f + lift, .15f);
            _baby.localRotation = Quaternion.Euler(0, 132 + 22 * stand + 5 * wag, 0);
            _baby.localScale = scale * new Vector3(1, 1 - .11f * squash + .022f * breath, 1);
            if (_visual != null)
            {
                if (t < 2.6f) _visual.Sample(DragonPose.Hatch, (t - Break) / (2.6f - Break));
                else _visual.Sample(DragonPose.Idle, t - 2.6f, loop: true);
                return;
            }
            _head.localRotation = Quaternion.Euler(-16 - 12 * chirp + 3 * breath, 16 + 4 * wag,
                -15 + 11 * stand + 4 * breath);
            _jaw.localRotation = Quaternion.Euler(5 + 26 * chirp + 3 * breath, 0, 0);
            _tail.localRotation = Quaternion.Euler(12, 21 * wag - 30, 0);
            float flap = 6 + 5 * breath + 15 * chirp * Mathf.Sin((t - 2.13f) * 18);
            if (_left != null) _left.localRotation = Quaternion.Euler(0, 0, -flap);
            if (_right != null) _right.localRotation = Quaternion.Euler(0, 0, flap);
        }

        void PoseShell(float t, bool reveal, float progress)
        {
            float flight = reveal ? Mathf.Clamp01((t - Break) / .78f) : 0;
            float pulse = reveal ? t % .48f : t % 4;
            float knock = Mathf.Sin(Mathf.PI * Mathf.Clamp01(pulse / .46f));
            float amplitude = reveal ? 7 + 4 * Mathf.Min(t, Break) : progress >= 1 ? 4 : 1 + progress;
            float tilt = amplitude * Mathf.Sin(25 * t) * knock * (1 - Ease(flight, 0, .15f));
            _egg.localRotation = Quaternion.Euler(0, 4 * Mathf.Sin(t * 1.8f) * (1 - flight), tilt);
            _egg.localPosition = Vector3.up * (1.28f + .006f * Mathf.Abs(tilt));
            for (int i = 0; i < _cracks.Length; i++)
                _cracks[i].gameObject.SetActive(reveal ? t >= i * .47f && t < Break : progress >= 1 && i == 0);
            for (int i = 0; i < _pieces.Length; i++)
            {
                bool top = i < 6;
                float arc = flight * (1 - flight);
                var pivot = PiecePivot(i);
                var landing = Radial((i + .5f) * Mathf.PI / 3) * (top ? 1.45f : .94f);
                float height = (top ? 1.22f : .42f) * arc - (top ? 1.47f : .48f) * flight;
                var part = _pieces[i];
                float sweep = (pivot.X > 0 ? 1 : -1) * (top ? 3.1f : 1.8f) * arc;
                part.localPosition = V(V3.Lerp(pivot, landing + V3.Up * pivot.Y, flight) + P(sweep, height, 0));
                part.localRotation = Quaternion.Euler(flight * (90 + 15 * i), 62 * flight, flight * (i % 2 == 0 ? 120 : -120));
                part.localScale = Vector3.one * (1 - .8f * Ease(flight, .04f, .86f));
            }
            float flash = Ease(flight, 0, .2f) * (1 - Ease(flight, .28f, 1));
            _rays.gameObject.SetActive(flash > 0);
            _rays.localScale = Vector3.one * flash;
        }

        bool Prepare(bool empty)
        {
            if (_disposed || _stage == null || _image == null) return false;
            var size = _image.rectTransform.rect.size;
            if (size.x < 2 || size.y < 2 || !_image.isActiveAndEnabled) { _camera.enabled = false; return false; }
            Resize(size);
            _egg.gameObject.SetActive(!empty);
            return true;
        }

        public void RenderEmpty()
        {
            if (!Prepare(true)) return;
            _rays.gameObject.SetActive(false);
            if (_baby != null) _baby.gameObject.SetActive(false);
            _motes.localPosition = Vector3.up * 1.45f;
        }

        public void Render(float elapsedSeconds, bool reveal, float progress01)
        {
            if (!Prepare(false)) return;
            // A full countdown can light a crack but cannot spawn a dragon.
            reveal &= _species != null;
            float t = DisplaySettings.ReducedMotion ? (reveal ? 3 : 0) : Mathf.Max(0, elapsedSeconds);
            _motes.localPosition = Vector3.up * (1.45f + .064f * Mathf.Sin(2.8f * t));
            PoseShell(t, reveal, Mathf.Clamp01(progress01));
            if (reveal && t > Break) PoseBaby(t);
            else if (_baby != null) _baby.gameObject.SetActive(false);
        }

        void Resize(Vector2 size)
        {
            _camera.aspect = size.x / size.y;
            _camera.orthographicSize = Mathf.Max(1.61f, 1.85f / _camera.aspect);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            float scale = Mathf.Min(_canvas == null ? 2 : _canvas.scaleFactor * 2, 1280 / Mathf.Max(size.x, size.y));
            int w = Mathf.Max(2, Mathf.RoundToInt(size.x * scale));
            int h = Mathf.Max(2, Mathf.RoundToInt(size.y * scale));
            if (_target == null || _target.width != w || _target.height != h || !_target.IsCreated())
            {
                ReleaseTarget();
                _target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
                    { name = "HatchPortrait", filterMode = FilterMode.Bilinear };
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
            ReleaseTarget();
            if (_stage != null) { _stage.gameObject.SetActive(false); Object.Destroy(_stage.gameObject); }
            if (_image != null) { _image.gameObject.SetActive(false); Object.Destroy(_image.gameObject); }
            foreach (var mesh in _meshes) Object.Destroy(mesh);
            if (_material != null) Object.Destroy(_material);
        }
    }
}
#endif
