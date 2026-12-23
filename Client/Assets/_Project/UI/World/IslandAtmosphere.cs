using System.Collections.Generic;
using Dravio.Core.Procedural;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    /// <summary>Owns the island-only global render state while the island camera
    /// is visible. The previous scene's ambient/fog/sun are restored on hide or
    /// teardown. A replacement world retires the old owner synchronously.</summary>
    public sealed class IslandAtmosphere : MonoBehaviour
    {
        static IslandAtmosphere _owner;
        readonly List<Light> _muted = new List<Light>();
        IslandCamera _camera;
        Light _sun, _priorSun;
        AmbientMode _ambient;
        Color _sky, _equator, _ground, _fogColor, _background;
        bool _fog;
        FogMode _fogMode;
        float _fogStart, _fogEnd, _night;
        int _quality = -1;
        float _appliedNight = -1, _appliedDistance = -1;
        string _appliedSkin;
        IslandShadowPlan _plan;
        public IslandShadowPlan Plan => _plan;
        public Light Sun => _sun;

        public static IslandAtmosphere Attach(GameObject host, IslandCamera camera)
        {
            var a = host.AddComponent<IslandAtmosphere>();
            a._camera = camera;
            var go = new GameObject("Sun");
            go.transform.SetParent(host.transform, false);
            a._sun = go.AddComponent<Light>();
            a._sun.type = LightType.Directional;
            a._sun.transform.rotation = Quaternion.Euler(48f, IslandCamera.Yaw - 55f, 0);
            a._sun.renderMode = LightRenderMode.ForcePixel;
            a._sun.shadowStrength = .55f;
            a._sun.shadowBias = .05f;
            a._sun.shadowNormalBias = .30f;
            a._sun.enabled = false;
            a.SetVisible(true);
            return a;
        }

        public void SetVisible(bool visible)
        {
            if (!visible) { Release(); return; }
            if (_owner == this) return;
            if (_owner != null) _owner.Release();
            _owner = this;
            _ambient = RenderSettings.ambientMode;
            _sky = RenderSettings.ambientSkyColor; _equator = RenderSettings.ambientEquatorColor; _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fog; _fogMode = RenderSettings.fogMode; _fogColor = RenderSettings.fogColor;
            _fogStart = RenderSettings.fogStartDistance; _fogEnd = RenderSettings.fogEndDistance;
            _priorSun = RenderSettings.sun;
            if (_camera != null && _camera.Cam != null) _background = _camera.Cam.backgroundColor;
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l == _sun || l.type != LightType.Directional || !l.enabled) continue;
                l.enabled = false; _muted.Add(l);
            }
            RenderSettings.sun = _sun;
            _sun.enabled = true;
            _quality = -1; _appliedNight = -1; _appliedDistance = -1; _appliedSkin = null;
            Apply();
        }

        /// <summary>Phần của đêm thật áp lên ánh sáng đảo (0,4): nửa đêm vẫn sáng, chỉ ngả xanh nhẹ.</summary>
        public const float NightDepth = 0.4f;

        public void SetNight(float night)
        {
            _night = Mathf.Clamp01(night);
            if (_owner == this) Apply();
        }
        void LateUpdate() { if (_owner == this) Apply(); }

        void Apply()
        {
            if (_sun == null || _camera == null) return;
            int quality = QualitySettings.GetQualityLevel();
            bool qualityChanged = quality != _quality;
            if (qualityChanged)
            {
                _quality = quality;
                var names = QualitySettings.names;
                _plan = IslandLightingPlan.Shadows(quality >= 0 && quality < names.Length ? names[quality] : "");
                _sun.shadows = _plan.Tier == IslandShadowTier.Soft ? LightShadows.Soft :
                    _plan.Tier == IslandShadowTier.Hard ? LightShadows.Hard : LightShadows.None;
                _sun.shadowCustomResolution = _plan.Resolution == 0 ? -1 : _plan.Resolution;
            }
            float distance = _camera.Distance;
            string skin = Dravio.UI.Theme.Skin.Id;
            bool paletteChanged = _appliedSkin != skin || Mathf.Abs(_appliedNight - _night) > .001f;
            bool distanceChanged = Mathf.Abs(_appliedDistance - distance) > .05f;
            if (!qualityChanged && !paletteChanged && !distanceChanged) return;
            if (paletteChanged)
            {
                _appliedSkin = skin; _appliedNight = _night;
                // Đêm chỉ là sắc xanh dịu (tối đa NightDepth), không làm đảo u ám như trời sắp mưa:
                // người chơi mở game lúc nửa đêm vẫn thấy đảo tươi, ấm.
                float night = _night * NightDepth;
                _sun.color = Color.Lerp(WorldKit.Pal("sun", "#FFE4B8"), WorldKit.Pal("moon", "#9DB8FF"), night);
                _sun.intensity = Mathf.Lerp(1.15f, .65f, night);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Color.Lerp(WorldKit.Pal("ambient_sky", "#CFE3EE"), WorldKit.Pal("ambient_night", "#4F6390"), night);
                RenderSettings.ambientEquatorColor = Color.Lerp(WorldKit.Pal("ambient_equator", "#E3DCC0"), WorldKit.Pal("ambient_equator_night", "#526681"), night);
                RenderSettings.ambientGroundColor = Color.Lerp(WorldKit.Pal("ambient_ground", "#73875A"), WorldKit.Pal("ambient_ground_night", "#354D57"), night);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = Color.Lerp(WorldKit.Pal("fog", "#C8E5F7"), WorldKit.Pal("fog_night", "#294762"), night);
                if (_camera.Cam != null) _camera.Cam.backgroundColor = RenderSettings.fogColor;
            }
            if (distanceChanged)
            {
                _appliedDistance = distance;
                RenderSettings.fogStartDistance = IslandLightingPlan.FogStart(distance);
                RenderSettings.fogEndDistance = IslandLightingPlan.FogEnd(distance);
            }
            WorldKit.SetShadowNight(_night, IslandLightingPlan.RealtimeWeight(_plan, distance));
        }
        void Release()
        {
            if (_owner != this) return;
            _owner = null;
            if (_sun != null) _sun.enabled = false;
            foreach (var l in _muted) if (l != null) l.enabled = true;
            _muted.Clear();
            RenderSettings.sun = _priorSun;
                RenderSettings.ambientMode = _ambient;
                RenderSettings.ambientSkyColor = _sky; RenderSettings.ambientEquatorColor = _equator; RenderSettings.ambientGroundColor = _ground;
                RenderSettings.fog = _fog; RenderSettings.fogMode = _fogMode; RenderSettings.fogColor = _fogColor;
            RenderSettings.fogStartDistance = _fogStart; RenderSettings.fogEndDistance = _fogEnd;
            if (_camera != null && _camera.Cam != null) _camera.Cam.backgroundColor = _background;
        }
        void OnDisable() => Release();
        void OnDestroy() => Release();

        // Only explicitly opted-in opaque island geometry; never a placement
        // ghost, UI, sea, or separate dragon preview.
        public static void Caster(Renderer r, bool on)
        {
            r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = on;
        }
    }
}
