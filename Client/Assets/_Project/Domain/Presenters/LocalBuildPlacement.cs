using System;
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum LocalPlacementState { Unknown, Clear, Occupied, Outside, Unpublished }

    // Geometry only. The server checks prices, builders, limits and the latest
    // reservations again when admitting a reviewed building.create command.
    public static class LocalBuildPlacement
    {
        // Config 1 uses EXP_001 even when the current HQ permits a larger island.
        public const int GridSize = 32;

        public static bool TryFootprint(string definition, out int size)
        {
            size = 0;
            if (string.IsNullOrEmpty(definition)) return false;
            // The starter building BLD_002 is in the published map, but has
            // no demo/catalog model. Both paths are checked against build_defs.
            if (definition == "BLD_002") size = 2;
            else size = BuildingCatalog.P1.Get(definition)?.Footprint ?? 0;
            return size > 0 && size <= GridSize;
        }

        static bool Rotation(int angle) => angle == 0 || angle == 90 || angle == 180 || angle == 270;

        // Half-open rectangles as in 011_local_build.sql. All reviewed
        // footprints are square. Comparing against cap - size avoids overflow.
        static bool Inside(int x, int y, int size)
        {
            const int cap = GridSize / 2;
            return x >= -cap && y >= -cap && x <= cap - size && y <= cap - size;
        }

        public static LocalPlacementState MapState(SliceSnapshot snapshot, string definition, int rotation)
            => ReadMap(snapshot, definition, rotation, out _);

        static LocalPlacementState ReadMap(SliceSnapshot snapshot, string definition, int rotation, out int size)
        {
            size = 0;
            if (snapshot == null || !snapshot.ServerReady || snapshot.ConfigVersion != 1 ||
                snapshot.Buildings == null || snapshot.Jobs == null || !Rotation(rotation) ||
                !TryFootprint(definition, out size)) return LocalPlacementState.Unknown;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in snapshot.Buildings)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) ||
                    !Rotation(row.Rotation) || !TryFootprint(row.DefinitionId, out int width) ||
                    !Inside(row.X, row.Y, width)) return LocalPlacementState.Unknown;
            }

            // An upgrade keeps its published footprint. A new build reserves
            // space but its coordinates remain private until a server read
            // publishes the building. A timer cannot release that space.
            bool unpublished = false;
            foreach (var job in snapshot.Jobs)
            {
                if (job == null || string.IsNullOrWhiteSpace(job.Kind)) return LocalPlacementState.Unknown;
                if (job.Kind != "build") continue;
                if (job.State != "started" || string.IsNullOrWhiteSpace(job.Id) ||
                    string.IsNullOrWhiteSpace(job.TargetId)) return LocalPlacementState.Unknown;
                if (!ids.Contains(job.TargetId)) unpublished = true;
            }
            return unpublished ? LocalPlacementState.Unpublished : LocalPlacementState.Clear;
        }

        static string Blocker(SliceSnapshot snapshot, int x, int y, int size)
        {
            foreach (var row in snapshot.Buildings)
            {
                TryFootprint(row.DefinitionId, out int width); // Validated by ReadMap.
                if (x < row.X + width && y < row.Y + width && row.X < x + size && row.Y < y + size)
                    return row.Id;
            }
            return null;
        }

        public static LocalPlacementState Check(SliceSnapshot snapshot, string definition, int x, int y,
            int rotation, out string blockingId)
        {
            blockingId = null;
            var state = ReadMap(snapshot, definition, rotation, out int size);
            if (state == LocalPlacementState.Unknown) return state;
            if (!Inside(x, y, size)) return LocalPlacementState.Outside;
            blockingId = Blocker(snapshot, x, y, size);
            return blockingId == null ? state : LocalPlacementState.Occupied;
        }

        public static bool TrySuggest(SliceSnapshot snapshot, string definition, int rotation, out int x, out int y)
        {
            x = y = 0;
            if (ReadMap(snapshot, definition, rotation, out int size) != LocalPlacementState.Clear) return false;
            // Prefer space to see the model, then allow touching edges. Score
            // doubled center coordinates so even and odd footprints both fit.
            // Ties favor the right side of the map, away from the build form.
            const int cap = GridSize / 2;
            for (int gap = 1; gap >= 0; gap--)
            {
                int best = int.MaxValue;
                for (int j = -cap + gap; j <= cap - size - gap; j++)
                for (int i = cap - size - gap; i >= -cap + gap; i--)
                {
                    int cx = 2 * i + size, cy = 2 * j + size;
                    int distance = cx * cx + cy * cy;
                    if (distance >= best || Blocker(snapshot, i - gap, j - gap, size + 2 * gap) != null) continue;
                    best = distance;
                    x = i;
                    y = j;
                }
                if (best != int.MaxValue) return true;
            }
            return false;
        }

        // A raw world point can still be used to pick a cell directly.
        public static bool TryAnchor(double worldX, double worldZ, out int x, out int y)
            => TryPoint(worldX, worldZ, 0, out x, out y);

        // Snap the desired mesh center to a signed lower-left anchor. Keep
        // taps outside EXP_001 selectable so a player can see the boundary.
        public static bool TryAnchor(double worldX, double worldZ, int footprint, out int x, out int y)
        {
            x = y = 0;
            return footprint > 0 && footprint <= GridSize &&
                TryPoint(worldX, worldZ, footprint * .5, out x, out y);
        }

        static bool TryPoint(double worldX, double worldZ, double offset, out int x, out int y)
        {
            x = y = 0;
            const int size = BuildingCatalog.IslandSize;
            if (!(worldX >= 0 && worldX < size && worldZ >= 0 && worldZ < size)) return false;
            x = Math.Max(0, Math.Min((int)Math.Floor(worldX - offset + .5), size - 1)) - size / 2;
            y = Math.Max(0, Math.Min((int)Math.Floor(worldZ - offset + .5), size - 1)) - size / 2;
            return true;
        }
    }
}
