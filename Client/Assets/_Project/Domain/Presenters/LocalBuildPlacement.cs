using System;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Inverse of the local island's visual mapping. The view draws each
    // signed anchor as a single point, independent of footprint or orientation.
    // A point inside the scene does not imply a free or unlocked cell.
    public static class LocalBuildPlacement
    {
        public static bool TryAnchor(double worldX, double worldZ, out int x, out int y)
        {
            x = y = 0;
            const int size = BuildingCatalog.IslandSize;
            if (!(worldX >= 0 && worldX < size && worldZ >= 0 && worldZ < size)) return false;
            x = Math.Min((int)Math.Floor(worldX + 0.5), size - 1) - size / 2;
            y = Math.Min((int)Math.Floor(worldZ + 0.5), size - 1) - size / 2;
            return true;
        }
    }
}
