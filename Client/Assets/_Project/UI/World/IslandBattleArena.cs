#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dravio.UI.World
{
    // Read-only view of a settled ENGINE_V1 battle or an explicit Demo log. No physics, combat
    // decisions, scene light changes, camera tags or autonomous Update methods.
    public sealed partial class IslandBattleArena : IDisposable
    {
        const int Layer = 30;
        readonly BattleReplayPlayback _playback;
        readonly bool _demo;
        readonly Actor[] _actors;
        readonly List<Mesh> _meshes = new List<Mesh>();
        // Impact amounts of a server replay, built once with the stage. The Demo screen draws its own numbers.
        readonly Dictionary<long, string> _amounts = new Dictionary<long, string>();
        readonly Transform _stage;
        readonly RawImage _image;
        readonly Camera _camera;
        readonly Material _material;
        readonly Canvas _canvas;
        RenderTexture _target;
        int _tick = -1, _upcoming;
        float _clock;
        Vector3 _focus;
        bool _disposed, _still;

        public IslandBattleArena(RectTransform parent, BattleReplayPlayback playback, SliceSnapshot read,
            DemoReplay portraits = null)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            _playback = playback ?? throw new ArgumentNullException(nameof(playback));
            _demo = portraits != null;
            _image = Ui.Stretch(Ui.Node("BattleArena", parent)).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _canvas = parent.GetComponentInParent<Canvas>();
            _stage = Node("ReplayStage", null);
            _stage.position = new Vector3(0, -2000, 0);
            try
            {
                _camera = Node("ReplayCamera", _stage).gameObject.AddComponent<Camera>();
                _camera.enabled = false;
                _camera.orthographic = true;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Tokens.BgPanelOpaque;
                _camera.nearClipPlane = .1f;
                _camera.farClipPlane = 60;
                _camera.allowHDR = _camera.useOcclusionCulling = false;
                _camera.cullingMask = 1 << Layer;
                _camera.transform.localRotation = Quaternion.Euler(35, 0, 0);
                var shader = Shader.Find("Hidden/Dravio/IslandBattle");
                _material = shader != null && shader.isSupported ? new Material(shader)
                    : OrganicIslandMesh.MaterialFor("DravioOrganicSurface");
                BuildEffects();
                Landscape(playback.Replay.StageId);
                _actors = new Actor[playback.Units.Count];
                for (int i = 0; i < _actors.Length; i++)
                    _actors[i] = new Actor(this, read, i, portraits?.Get(playback.Replay.Entities[i].Ref));
                foreach (var ev in playback.Replay.Events)
                {
                    if (ev.Kind == BattleReplayV1.Kind.Move) _actors[ev.Entity].Moves.Add(ev);
                    else if (!_demo && (ev.Kind == BattleReplayV1.Kind.Hit || ev.Kind == BattleReplayV1.Kind.Heal)) AmountText(ev);
                }
                _positions = null;
                _triangles = null;
                _colors = null;
                Render(null, 0);
            }
            catch { Dispose(); throw; }
        }

        string AmountText(BattleReplayV1.Event ev)
        {
            if ((ev.Flags & BattleReplayV1.HitMiss) != 0) return "×";
            bool heal = ev.Kind == BattleReplayV1.Kind.Heal, critical = (ev.Flags & BattleReplayV1.HitCrit) != 0;
            long key = (long)ev.Amount * 4 + (heal ? 2 : 0) + (critical ? 1 : 0);
            if (!_amounts.TryGetValue(key, out string text))
                _amounts[key] = text = (heal ? "+" : "-") + ev.Amount.ToString(CultureInfo.InvariantCulture) + (critical ? "!" : "");
            return text;
        }

        static Transform Node(string name, Transform parent)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Vector3 V(V3 p) => new Vector3(p.X, p.Y, p.Z);

        // Unity copies these streams on upload. Reuse one scratch set for all
        // parts during construction and drop it before the first rendered frame.
        List<Vector3> _positions = new List<Vector3>();
        List<int> _triangles = new List<int>();
        List<Color32> _colors = new List<Color32>();

        // One draw per moving part, regardless of the number of palette keys.
        // All battle meshes belong to this stage and are released with it.
        Transform Part(Transform parent, string name, ProcMesh data, Func<string, Color> tint, V3 pivot = default)
        {
            if (data == null) return null;
            int count = data.TriangleCount * 3;
            if (count == 0) return null;
            var node = Node(name, parent);
            node.localPosition = V(pivot);
            _positions.Clear();
            _colors.Clear();
            if (_positions.Capacity < count) _positions.Capacity = _colors.Capacity = _triangles.Capacity = count;
            for (int i = _triangles.Count; i < count; i++) _triangles.Add(i);
            for (int i = 0; i < data.Keys.Count; i++)
            {
                var key = data.Keys[i];
                Color32 packed = tint(key); // sRGB; shader converts for Linear.
                foreach (var point in data.Parts[key])
                {
                    _positions.Add(V(point));
                    _colors.Add(packed);
                }
            }
            var mesh = new Mesh { name = "Battle_" + name };
            _meshes.Add(mesh);
            if (count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_positions);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_triangles, 0, count, 0);
            mesh.RecalculateNormals();
            OrganicIslandMesh.Attach(node.gameObject, mesh, _material);
            return node;
        }

        void Resize(Vector2 size)
        {
            float scale = Mathf.Min(_canvas != null ? _canvas.scaleFactor : 1f,
                1536f / Mathf.Max(size.x, size.y));
            // Quantize the render target: a few pixels of layout movement should
            // not destroy/recreate the GPU texture. Camera retains exact aspect.
            int w = Mathf.Max(16, Mathf.CeilToInt(size.x * scale / 16f) * 16);
            int h = Mathf.Max(16, Mathf.CeilToInt(size.y * scale / 16f) * 16);
            _camera.aspect = size.x / size.y;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (_target == null || w != _target.width || h != _target.height || !_target.IsCreated())
            {
                ReleaseTarget();
                _target = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
                    { name = "PveReplay", filterMode = FilterMode.Bilinear };
                if (!_target.Create()) { ReleaseTarget(); return; }
                _camera.targetTexture = _target;
                _image.texture = _target;
            }
            _camera.enabled = true;
        }

        public void Render(IReadOnlyList<BattleReplayV1.Event> events, float elapsedSeconds)
        {
#if UNITY_EDITOR
            using var allocation = new WorldAllocationSample(WorldAllocationSample.Part.BattleRender);
#endif
            if (_disposed || _image == null || _stage == null) return;
            bool reset = _tick < 0 || _playback.Tick < _tick || _still != DisplaySettings.ReducedMotion;
            _still = DisplaySettings.ReducedMotion;
            _tick = _playback.Tick;
            // Lock interpolation to the folded tick; frame hitches never leave
            // a character trailing an old event. Zero elapsed freezes all poses.
            float dt = Mathf.Max(0, elapsedSeconds);
            // Keep the last impact and landing animating during the result hold.
            float limit = _tick + (_playback.Finished ? 8 : .999f);
            _clock = reset ? _tick : Mathf.Clamp(_clock + 10 * dt, _tick, limit);
            if (reset)
            {
                _upcoming = 0;
                ResetEffects();
                foreach (var a in _actors) a.Reset();
            }
            if (events != null && !_still)
                for (int i = 0; i < events.Count; i++)
                {
                    var ev = events[i];
                    if (_tick - ev.Tick > 8) continue;
                    switch (ev.Kind)
                    {
                        case BattleReplayV1.Kind.Cast:
                            _actors[ev.Entity].WindUp(ev);
                            _actors[ev.Entity].CastSkill = ev.Skill;
                            break;
                        case BattleReplayV1.Kind.Hit:
                        case BattleReplayV1.Kind.Heal:
                            if ((ev.Flags & (BattleReplayV1.HitDot | BattleReplayV1.HitReflect)) == 0)
                                _actors[ev.Source].Strike(ev);
                            _actors[ev.Entity].Impact(ev, _demo ? null : AmountText(ev));
                            AddCue(ev);
                            break;
                        case BattleReplayV1.Kind.Defeat:
                            _actors[ev.Entity].FallTick = ev.Tick;
                            break;
                    }
                }
            // The Demo has impact ticks only. Start a brief head movement and
            // projectile just before each recorded impact without touching HP,
            // named skill events or the server replay's own wind-up timing.
            if (_demo && !_still)
            {
                var log = _playback.Replay.Events;
                while (_upcoming < log.Count && log[_upcoming].Tick <= _tick) _upcoming++;
                for (int i = _upcoming; i < log.Count && log[i].Tick <= _clock + Actor.Travel; i++)
                {
                    var ev = log[i];
                    if ((ev.Kind == BattleReplayV1.Kind.Hit || ev.Kind == BattleReplayV1.Kind.Heal) &&
                        (ev.Flags & BattleReplayV1.HitReflect) == 0)
                        _actors[ev.Source].Anticipate(ev, _clock);
                }
            }
            var size = _image.rectTransform.rect.size;
            if (size.x < 2 || size.y < 2 || !_image.isActiveAndEnabled) { _camera.enabled = false; return; }
            Resize(size);
            var bounds = new Bounds();
            for (int i = 0; i < _actors.Length; i++)
            {
                Vector3 point = _actors[i].Sample(_playback.Units[i], _clock, _still);
                if (i == 0) bounds.center = point;
                else bounds.Encapsulate(point);
            }
            // Fit both sides without stretching narrow single-lane fights.
            // Reduced motion holds the whole board still for the entire fight.
            var center = _still ? Vector3.zero : bounds.center;
            var extents = _still ? new Vector3(6, 0, 4) : bounds.extents;
            float ease = reset || _still ? 1 : 1 - Mathf.Exp(-4f * dt);
            _focus = Vector3.Lerp(_focus, center, ease);
            var error = center - _focus;
            float height = Mathf.Max((extents.x + Mathf.Abs(error.x) + 1.72f) / _camera.aspect,
                (extents.z + Mathf.Abs(error.z)) * .574f + 1.86f);
            _camera.orthographicSize = Mathf.Max(height, Mathf.Lerp(_camera.orthographicSize, height, ease));
            _camera.transform.localPosition = _focus + Vector3.up * .76f - _camera.transform.forward * 24;
            for (int i = 0; i < _actors.Length; i++)
                _actors[i].Pose(this, _playback.Units[i], i, size);
            DrawEffects();
        }

        public RectTransform Viewport => _image.rectTransform;

        public Vector2 FloatOrigin(int entity) => !_disposed && entity >= 0 && entity < _actors.Length
            ? _actors[entity].BadgePosition : Vector2.zero;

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
            ReleaseEffects();
            if (_material != null) Object.Destroy(_material);
        }
    }
}
#endif
