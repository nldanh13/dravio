#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Media;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    public sealed partial class IslandBattleArena
    {
        // Presentation only. Every cue comes from a recorded event and is sampled on
        // the replay clock, so pause, seek and 2x/4x need no extra state.
        struct Cue
        {
            public BattleVfx.Kind Kind;
            public int Tick, Source, Target, Tint;
        }

        const int ShakeGapTicks = 6; // A flurry of skills stays a tap, not a tremor.
        static readonly int FlashColor = Shader.PropertyToID("_Color");
        // vfx_specs: 6 effects at once on the low tier, 12 on the middle one.
        readonly Cue[] _cues = new Cue[QualitySettings.GetQualityLevel() == 0 ? 6 : 12];
        readonly Color[] _cuePalette = new Color[BattleVfx.Tints];
        VfxBuffer _dots;
        SoftParticles _particles;
        Material _dotMaterial, _flashMaterial;
        MaterialPropertyBlock _flashBlock;
        float _shakeTick;

        void BuildEffects()
        {
            for (int i = 0; i < BattleVfx.ElementCount; i++) _cuePalette[i] = Tokens.Element(BattleVfx.ElementId(i));
            // Ám nearly matches the shaded floor. Use its approved outline colour for light.
            int dark = BattleVfx.Tint("dark");
            _cuePalette[dark] = Color.Lerp(_cuePalette[dark], Tokens.DarkElementOutline, .75f);
            _cuePalette[BattleVfx.Neutral] = Tokens.Warning;
            _cuePalette[BattleVfx.Green] = Tokens.SuccessText;
            _cuePalette[BattleVfx.Sap] = Color.Lerp(Tokens.SuccessText, Tokens.Element("light"), .6f);
            _cuePalette[BattleVfx.White] = Color.white;
            _dots = new VfxBuffer(_cues.Length * BattleVfx.MaxDots);
            _dotMaterial = OrganicIslandMesh.MaterialFor("DravioOverview");
            _particles = new SoftParticles(Node("Effects", _stage).gameObject, _dots.Dots.Length, _dotMaterial);
            _flashMaterial = WorldKit.TransparentMaterial(Color.white);
            _flashBlock = new MaterialPropertyBlock();
            ResetEffects();
        }

        void ResetEffects()
        {
            for (int i = 0; i < _cues.Length; i++) _cues[i] = default;
            _shakeTick = -100;
        }

        Color CueColor(int tint) => _cuePalette[tint];

        void AddCue(BattleReplayV1.Event ev)
        {
            var source = _actors[ev.Source];
            var kind = BattleVfx.Choose(ev, source.CastSkill);
            if (kind == BattleVfx.Kind.None) return;
            if (kind == BattleVfx.Kind.LifeSap) source.CastSkill = 0;
            // Reuse a finished slot, otherwise the least important and oldest one.
            int slot = 0;
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < _cues.Length; i++)
            {
                bool done = _cues[i].Kind == BattleVfx.Kind.None ||
                    _clock - _cues[i].Tick >= BattleVfx.Duration(_cues[i].Kind);
                float rank = done ? -1 : (int)_cues[i].Kind * 10000f + _cues[i].Tick;
                if (rank >= lowest) continue;
                lowest = rank;
                slot = i;
            }
            _cues[slot] = new Cue { Kind = kind, Tick = ev.Tick, Source = ev.Source, Target = ev.Entity, Tint = source.CueTint };
            if (ev.Kind == BattleReplayV1.Kind.Hit)
                _actors[ev.Entity].Flash(ev.Tick, source.CueTint, kind == BattleVfx.Kind.Counter);
            if (BattleVfx.Shakes(kind) && ev.Tick - _shakeTick >= ShakeGapTicks) _shakeTick = ev.Tick;
        }

        // Runs after health bars are projected: only the picture moves, never the
        // bars, the numbers or the recorded positions.
        void DrawEffects()
        {
            if (_still)
            {
                _particles.Hide();
                return;
            }
            var view = _camera.transform;
            V3 right = ToV3(view.right), up = ToV3(view.up);
            // Orthographic: moving towards the lens changes depth only.
            var lift = view.forward * -1.4f;
            _dots.Clear();
            for (int i = 0; i < _cues.Length; i++)
            {
                var cue = _cues[i];
                if (cue.Kind == BattleVfx.Kind.None) continue;
                var target = _actors[cue.Target];
                BattleVfx.Add(_dots, cue.Kind, cue.Tint, cue.Tick * 7 + cue.Target, _clock - cue.Tick,
                    ToV3(target.Ground), ToV3(target.Chest + lift), ToV3(_actors[cue.Source].Chest + lift),
                    target.Height, right, up);
            }
            _particles.Draw(_dots, _cuePalette, new Bounds(Vector3.zero, Vector3.one * 60));
            BattleVfx.Shake(_clock - _shakeTick, out float x, out float y);
            view.localPosition += view.right * x + view.up * y;
        }

        static V3 ToV3(Vector3 p) => new V3(p.x, p.y, p.z);

        // White shell over one body part. Its tint and strength are set per renderer,
        // so the shared body material is never copied or edited.
        MeshRenderer FlashShell(Transform part)
        {
            if (part == null) return null;
            var body = part.GetComponent<MeshFilter>().sharedMesh;
            var colors = new Color32[body.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = new Color32(255, 255, 255, 255);
            var mesh = new Mesh { name = "BattleFlash", indexFormat = body.indexFormat };
            _meshes.Add(mesh);
            mesh.vertices = body.vertices;
            mesh.colors32 = colors;
            mesh.triangles = body.triangles;
            var node = Node("Flash", part);
            node.localScale = Vector3.one * 1.015f; // Clear of the surface it covers.
            var shell = OrganicIslandMesh.Attach(node.gameObject, mesh, _flashMaterial);
            shell.enabled = false;
            return shell;
        }

        void Tint(MeshRenderer[] shells, Color color)
        {
            _flashBlock.SetColor(FlashColor, color);
            foreach (var shell in shells)
            {
                if (shell == null) continue;
                shell.SetPropertyBlock(_flashBlock);
                shell.enabled = true;
            }
        }

        void ReleaseEffects()
        {
            _particles?.Dispose();
            if (_dotMaterial != null) UnityEngine.Object.Destroy(_dotMaterial);
            if (_flashMaterial != null) UnityEngine.Object.Destroy(_flashMaterial);
        }

        sealed partial class Actor
        {
            MeshRenderer[] _shells;
            float _flashTick;
            int _flashTint;
            bool _flashStrong, _lit;
            /// <summary>Kỹ năng vừa tung, để nhận ra Nhựa sống trong nhật ký máy chủ.</summary>
            public int CastSkill;
            public int CueTint { get; private set; }
            public float Height => _height;
            public Vector3 Ground => _root.localPosition;
            public Vector3 Chest => _root.localPosition + Vector3.up * (_height * .52f);

            void BuildFlash(IslandBattleArena arena) => _shells = new[]
            {
                arena.FlashShell(_part), arena.FlashShell(_head), arena.FlashShell(_jaw),
                arena.FlashShell(_tail), arena.FlashShell(_left), arena.FlashShell(_right),
            };

            public void Flash(int tick, int tint, bool strong)
            {
                _flashTick = tick;
                _flashTint = tint;
                _flashStrong = strong;
            }

            void PoseFlash(IslandBattleArena arena)
            {
                float light = arena._still ? 0 : BattleVfx.Flash(arena._clock - _flashTick);
                if (light > 0)
                {
                    var color = Color.Lerp(Color.white, arena.CueColor(_flashTint), _flashStrong ? .45f : .15f);
                    color.a = light * (_flashStrong ? .75f : .50f);
                    arena.Tint(_shells, color);
                    _lit = true;
                }
                else if (_lit)
                {
                    _lit = false;
                    foreach (var shell in _shells) if (shell != null) shell.enabled = false;
                }
            }
        }
    }
}
#endif
