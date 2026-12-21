using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>Presentation only. The campaign snapshot and its clock control the
    /// weather, including when joining an island in the middle of a storm.</summary>
    [DisallowMultipleComponent]
    public sealed class IslandCoreEffects : MonoBehaviour
    {
        GameContext _ctx;
        IslandWorld _world;
        Transform _rig;
        MeshFilter _grove, _heart, _halo, _mist, _snow;
        Light _light;
        CoreSnow _flakes;
        (CorePhase phase, int step, string result, string skin) _shown;
        float _radius, _targetRadius, _time, _glow;
        bool _cold, _alert;

        public static IslandCoreEffects Attach(IslandWorld world, GameContext ctx)
        {
            var view = world.GetComponent<IslandCoreEffects>();
            if (view == null) view = world.gameObject.AddComponent<IslandCoreEffects>();
            view._world = world;
            view._ctx = ctx;
            return view;
        }

        void Build()
        {
            // Share the land and unlit vertex color materials already owned by the
            // island. The five batches have no gameplay colliders or shadow maps.
            var land = _world.GetComponentInChildren<OrganicIslandMesh>(true);
            _rig = new GameObject("IslandCore").transform;
            _rig.SetParent(transform, false);
            MeshFilter Batch(string name, Material material)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_rig, false);
                OrganicIslandMesh.Attach(go, null, material);
                return go.GetComponent<MeshFilter>();
            }
            _grove = Batch("Roots", land.LandMaterial);
            _heart = Batch("Heart", land.LandMaterial);
            _halo = Batch("Orbit", land.TreeMaterial);
            _mist = Batch("Mist", land.TreeMaterial);
            _snow = Batch("Snow", land.TreeMaterial);
            _light = _heart.gameObject.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = 3.5f;
            _light.renderMode = LightRenderMode.ForceVertex;
            _light.shadows = LightShadows.None;
        }

        static int Growth(IslandState s)
        {
            if (s.Account.TutorialDone) return TutorialPresenter.Steps.Length;
            var steps = TutorialPresenter.Steps;
            for (int i = steps.Length - 1; i >= 0; i--)
                if (s.Account.TutorialFlags.Contains(steps[i].Event)) return i + 1;
            return 0;
        }

        void LateUpdate()
        {
            var s = _ctx?.State;
            if (s?.Core == null || !_ctx.Campaign || !s.Core.Enabled || !_world.SceneVisible ||
                _world.OverviewActive || _ctx.Root != null && _ctx.Root.OpenPanelId == "placement")
            {
                Hide();
                return;
            }
            var hq = TutorialPresenter.Hq(s);
            var center = hq != null ? _world.CenterOf(hq.Id) : null;
            if (!center.HasValue) { Hide(); return; }

            if (_rig == null) Build();
            bool reduced = DisplaySettings.ReducedMotion;
            bool entering = !_rig.gameObject.activeSelf || _grove.sharedMesh == null;
            if (entering) _rig.gameObject.SetActive(true);
            // Front corner of the hall, clear of its doorway, flag and worker.
            _rig.localPosition = center.Value + new Vector3(-2.18f, 0, -1.67f);
            var phase = s.Core.Phase(s, _ctx.Now);
            int step = Growth(s);
            string result = phase == CorePhase.Recovery && s.Core.EndsAt == 0 ? s.Core.LastResult : null;
            var key = (phase, step, result, Skin.Id);
            if (_grove.sharedMesh == null || _shown != key)
            {
                _shown = key;
                Refresh(phase, step, result);
            }

            var camera = _world.Camera;
            bool near = camera.Distance < 105f;
            bool moving = near && !reduced;
            _light.enabled = near && _glow > 0;
            _halo.gameObject.SetActive(near && _glow > 0);
            if (moving) _time += Time.deltaTime;
            if (entering || !moving) _radius = _targetRadius;
            else _radius = Mathf.MoveTowards(_radius, _targetRadius, 6f * Time.deltaTime);
            float t = moving ? _time : 0;
            float pulse = Mathf.Sin(t * (_alert ? 4f : 1.8f));
            _light.intensity = _glow * (1f + pulse * .14f);
            _heart.transform.localPosition = Vector3.up * (.98f + _glow * (.11f + pulse * .035f));
            _heart.transform.localRotation = Quaternion.Euler(0, t * 21f, 0);
            _halo.transform.localPosition = _heart.transform.localPosition;
            _halo.transform.localRotation = Quaternion.Euler(18f, -t * 30f, 12f);
            _mist.transform.localScale = new Vector3(_radius, 1, _radius);
            _mist.transform.localRotation = Quaternion.Euler(0, t * 1.5f, 0);
            // In reduced motion the storm is still legible in frost, light and fog.
            _snow.gameObject.SetActive(moving && _cold);
            if (moving && _cold)
            {
                if (_flakes == null)
                {
                    _flakes = new CoreSnow();
                    _snow.sharedMesh = _flakes.Mesh;
                }
                _flakes.Draw(camera, _snow.transform, _time, phase == CorePhase.Storm);
            }
        }

        void Refresh(CorePhase phase, int step, string result)
        {
            bool storm = phase == CorePhase.Storm;
            bool sleeping = phase == CorePhase.Dormant;
            bool victory = result == "won";
            bool frost = result == "lost" || result == "missed";
            _alert = phase == CorePhase.Warning;
            _cold = storm || _alert;
            _glow = sleeping ? step * .1f : victory ? 2f : _alert || phase == CorePhase.Tending ? 1.6f : 1f;
            _targetRadius = storm ? 3.2f : _alert || frost ? 6f : 4.2f + step * 1.6f;
            var art = new IslandCoreGeometry(phase, step, result);
            _light.color = art.Glow;
            Replace(_grove, art.Grove());
            Replace(_heart, art.Heart());
            Replace(_halo, art.Orbit());
            Replace(_mist, art.Mist());
        }

        static void Replace(MeshFilter filter, Mesh mesh)
        {
            var old = filter.sharedMesh;
            filter.sharedMesh = mesh;
            if (old != null) Destroy(old);
        }

        void Hide()
        {
            if (_rig != null && _rig.gameObject.activeSelf) _rig.gameObject.SetActive(false);
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (_grove != null) Replace(_grove, null);
            if (_heart != null) Replace(_heart, null);
            if (_halo != null) Replace(_halo, null);
            if (_mist != null) Replace(_mist, null);
            if (_snow != null) Replace(_snow, null);
            if (_rig != null) Destroy(_rig.gameObject);
        }
    }
}
