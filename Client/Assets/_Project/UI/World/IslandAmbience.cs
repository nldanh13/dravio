using Dravio.Core.Media;
using Dravio.Core.Procedural;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Đảo "sống": khói từ ống khói Nhà chính, hạt sáng quanh công trình đầy hàng và vài cánh hoa bay. Một mesh, một draw call,
    /// dùng chung vật liệu có sẵn của đảo. Giảm chuyển động: tắt khói và cánh hoa, hạt sáng đứng yên để vẫn báo "đầy".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class IslandAmbience : MonoBehaviour
    {
        /// <summary>Xa hơn mức này các hạt chỉ còn dưới một điểm ảnh nên không vẽ.</summary>
        const float MaxDistance = 105f;
        static readonly Quaternion View = Quaternion.Euler(IslandCamera.Pitch, IslandCamera.Yaw, 0);
        static readonly V3 Right = P(View * Vector3.right), Up = P(View * Vector3.up);

        readonly VfxBuffer _dots = new VfxBuffer(IslandLife.Capacity);
        readonly Color[] _palette = new Color[IslandLife.Tints];
        IslandWorld _world;
        SoftParticles _particles;
        string _skin;
        float _time, _smoke;
        bool _still;
        int _harvests;
        /// <summary>Số công trình đang có hạt sáng ở khung hình gần nhất.</summary>
        public int HarvestCount => _harvests;
        public int DotCount => _dots.Count;

        internal static IslandAmbience Create(IslandWorld world, Material shared)
        {
            var go = new GameObject("Ambience");
            go.transform.SetParent(world.transform, false);
            var view = go.AddComponent<IslandAmbience>();
            view._world = world;
            view._particles = new SoftParticles(go, IslandLife.Capacity, shared);
            return view;
        }

        static V3 P(Vector3 p) => new V3(p.x, p.y, p.z);

        void LateUpdate()
        {
            _dots.Clear();
            _harvests = 0;
            var camera = _world.Camera;
            if (!_world.ShowsDetail || camera == null || camera.Distance > MaxDistance)
            {
                _particles.Hide();
                return;
            }
            if (_skin != Skin.Id) Paint();
            _still = DisplaySettings.ReducedMotion;
            if (!_still && !Dravio.Core.SimulationGate.Frozen) _time += Mathf.Min(Time.deltaTime, .1f);
            float day = 1f - .5f * Mathf.Clamp01(NightBorder.Level);
            _smoke = day;
            _world.CollectAmbience(this);
            // Bão Lõi Đảo có tuyết riêng: không cho cánh hoa bay lẫn vào.
            if (!_still && !_world.SeekShelter)
                IslandLife.AddPetals(_dots, P(camera.Focus), Dravio.Domain.State.BuildingCatalog.IslandSize, _time, day, Right, Up);
            _particles.Draw(_dots, _palette, new Bounds(camera.Focus, Vector3.one * (2.5f * MaxDistance)));
        }

        internal void Chimney(Vector3 at)
        {
            if (!_still && IslandCamera.InView(at, 2.5f)) IslandLife.AddSmoke(_dots, P(at), _time, _smoke, Right, Up);
        }

        internal void Harvest(Vector3 center, float radius, float top)
        {
            if (_harvests >= IslandLife.MaxHarvests || !IslandCamera.InView(center, radius + top)) return;
            _harvests++;
            IslandLife.AddHarvest(_dots, P(center), radius, top, _still ? 0 : _time, Right, Up);
        }

        void Paint()
        {
            _skin = Skin.Id;
            _palette[IslandLife.Smoke] = WorldKit.Pal("smoke", "#FBF6EC");
            _palette[IslandLife.Glow] = WorldKit.Pal("harvest_glow", "#FFD76A");
            _palette[IslandLife.Spark] = WorldKit.Pal("harvest_spark", "#FFF6CF");
            _palette[IslandLife.Petal] = MeshKit.Nature("flower");
            _palette[IslandLife.PetalLight] = Color.Lerp(MeshKit.Nature("flower"), Color.white, .55f);
            _palette[IslandLife.Leaf] = Color.Lerp(MeshKit.Nature("leaf"), MeshKit.Nature("flower2"), .30f);
        }

        void OnDestroy() => _particles?.Dispose();
    }
}
