using System;
using System.Collections.Generic;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Presenters
{
    // The server supplies the ordered path and progress. Never take a shortcut
    // over land or use time spent in the gathering phase as flight time.
    public sealed class WorldFlightPath
    {
        readonly WorldPoi[] _points;
        readonly double[] _lengths;

        public WorldFlightPath(WorldCatalog map, IReadOnlyList<string> path)
        {
            if (path == null || path.Count < 2) throw new ArgumentException(nameof(path));
            _points = new WorldPoi[path.Count];
            _lengths = new double[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                _points[i] = map.Get(path[i]) ?? throw new ArgumentException(nameof(path));
                if (i == 0) continue;
                var r = map.Routes.Find(e => e.From == path[i - 1] && e.To == path[i] ||
                                             e.From == path[i] && e.To == path[i - 1]);
                if (r == null || r.Tiles <= 0) throw new ArgumentException(nameof(path));
                _lengths[i] = _lengths[i - 1] + r.Tiles;
            }
        }

        public (float x, float y) Sample(float progress)
        {
            int last = _points.Length - 1;
            double d = Math.Max(0, Math.Min(1, progress)) * _lengths[last];
            int k = 1;
            while (k < last && d > _lengths[k]) k++;
            float f = (float)((d - _lengths[k - 1]) / (_lengths[k] - _lengths[k - 1]));
            WorldPoi a = _points[k - 1], b = _points[k];
            return (a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
        }

        public bool Uses(WorldRoute route)
        {
            for (int i = 1; i < _points.Length; i++)
            {
                string a = _points[i - 1].Id, b = _points[i].Id;
                if (a == route.From && b == route.To || a == route.To && b == route.From) return true;
            }
            return false;
        }
    }
}
