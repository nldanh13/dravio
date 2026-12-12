using System;
using Dravio.Core;
using Dravio.UI.Kit;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>Existing server-derived day/night visual clock. Authoritative
    /// preview remains neutral daylight until its real clock is bound.</summary>
    public sealed class DayNightLight : MonoBehaviour
    {
        public static float? Forced;
        DayNightCycle _cycle;
        Func<long> _now;
        IslandAtmosphere _atmosphere;
        public float Level { get; private set; }

        public static DayNightLight Attach(GameObject host, IslandAtmosphere atmosphere)
        {
            var d = host.AddComponent<DayNightLight>();
            d._atmosphere = atmosphere;
            d.Apply(0);
            return d;
        }
        public void Bind(DayNightCycle cycle, Func<long> now) { _cycle = cycle; _now = now; }
        void LateUpdate() => Apply(Forced ?? (_cycle != null && _now != null ? _cycle.NightLevel(_now()) : 0f));
        void Apply(float lv)
        {
            Level = lv;
            NightBorder.Level = lv;
            if (_atmosphere != null) _atmosphere.SetNight(lv);
            MeshKit.SetNight(lv);
        }
    }
}
