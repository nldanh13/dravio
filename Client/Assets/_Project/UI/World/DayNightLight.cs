using System;
using Dravio.Core;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Ánh sáng đảo theo chu kỳ ngày đêm toàn cầu (D06.48–49, ART_BIBLE §4: đêm xanh lam dịu, không tối đen).
    /// Mỗi khung đặt <see cref="NightBorder.Level"/> cho viền panel, pha màu nắng/trăng, ánh sáng nền, màu trời và
    /// cửa sổ nhà sáng đèn. Đổi pha mượt theo smoothstep của <see cref="DayNightCycle"/>, không chớp.
    /// </summary>
    public sealed class DayNightLight : MonoBehaviour
    {
        /// <summary>Thanh Dev ép mức đêm (0 … 1) để kiểm giao diện; null = theo giờ máy chủ.</summary>
        public static float? Forced;

        DayNightCycle _cycle;
        Func<long> _now;
        Light _sun;
        Camera _cam;
        Color _sunDay, _sunNight, _ambDay, _ambNight, _skyDay, _skyNight;
        const float DayIntensity = 1.05f, NightIntensity = 0.55f;

        public float Level { get; private set; }

        public static DayNightLight Attach(GameObject host, Light sun, Camera cam)
        {
            var d = host.AddComponent<DayNightLight>();
            d._sun = sun;
            d._cam = cam;
            d._sunDay = WorldKit.Pal("sun", "#FFF4E0");
            d._sunNight = WorldKit.Pal("moon", "#9DB8FF");
            d._ambDay = WorldKit.Pal("ambient", "#9DB4C8");
            d._ambNight = WorldKit.Pal("ambient_night", "#4F6390");
            d._skyDay = WorldKit.Pal("sky", "#2E7FB8");
            d._skyNight = WorldKit.Pal("sky_night", "#16365A");
            d.Apply(0);
            return d;
        }

        /// <summary>Nối với đồng hồ máy chủ và độ dài pha (<c>biology_rules.day_night_seconds</c>).</summary>
        public void Bind(DayNightCycle cycle, Func<long> now)
        {
            _cycle = cycle;
            _now = now;
        }

        void LateUpdate()
        {
            float lv = Forced ?? (_cycle != null && _now != null ? _cycle.NightLevel(_now()) : 0f);
            Apply(lv);
        }

        void Apply(float lv)
        {
            Level = lv;
            NightBorder.Level = lv;
            if (_sun != null)
            {
                _sun.color = Color.Lerp(_sunDay, _sunNight, lv);
                _sun.intensity = Mathf.Lerp(DayIntensity, NightIntensity, lv);
            }
            RenderSettings.ambientLight = Color.Lerp(_ambDay, _ambNight, lv);
            if (_cam != null) _cam.backgroundColor = Color.Lerp(_skyDay, _skyNight, lv);
            MeshKit.SetNight(lv);
            WorldKit.SetShadowNight(lv);
        }
    }
}
