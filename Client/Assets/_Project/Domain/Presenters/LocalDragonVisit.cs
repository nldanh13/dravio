using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    // Both trips use the same collision-free path. Travel time never sets a payout.
    public sealed class LocalDragonVisit
    {
        const int Side = LocalBuildPlacement.GridSize, Half = Side / 2;
        const int Origin = BuildingCatalog.IslandSize / 2;
        public const float Speed = 2.8f;
        readonly float _firstLeg; // Rest spots can be between grid vertices.
        readonly V3[] _points;
        public V3 Destination => _points[_points.Length - 1];
        public float WalkSeconds { get; }
        public V3 LookAt { get; }

        internal LocalDragonVisit(V3[] points, V3 lookAt)
        {
            _points = points;
            LookAt = lookAt;
            _firstLeg = (points[1] - points[0]).Length;
            WalkSeconds = (_firstLeg + points.Length - 2) / Speed;
        }

        public static LocalDragonVisit Plan(SliceSnapshot snapshot, IReadOnlyList<SceneDragonVM> dragons,
            string dragonId, string buildingId, LocalIslandLandscape scenery = null)
            => Route(snapshot, dragons, dragonId, Target(snapshot, dragonId, buildingId, false), scenery);

        public static LocalDragonVisit PlanCourier(SliceSnapshot snapshot, IReadOnlyList<SceneDragonVM> dragons,
            string dragonId, string buildingId, LocalIslandLandscape scenery = null)
            => Route(snapshot, dragons, dragonId, Target(snapshot, dragonId, buildingId, true), scenery);

        internal static SliceSnapshot.BuildingRow Target(SliceSnapshot snapshot, string dragonId, string buildingId,
            bool courier)
        {
            if (snapshot?.CompletedSteps?.Length != 11 || snapshot.ActiveDragons == null ||
                string.IsNullOrWhiteSpace(dragonId) || string.IsNullOrWhiteSpace(buildingId) ||
                LocalBuildPlacement.MapState(snapshot, BuildingCatalog.Hq, 0) != LocalPlacementState.Clear ||
                snapshot.Jobs.Any(j => j.Kind == "build" && j.TargetId == buildingId)) return null;
            var dragon = Array.Find(snapshot.ActiveDragons, d => d?.Id == dragonId);
            var site = LocalProductionOverview.Build(snapshot).FirstOrDefault(s => s.Row.Id == buildingId);
            var block = LocalDragonWork.Inspect(snapshot, dragon)?.At(site);
            // A full store prevents production support but is ready for pickup.
            if (block != WorkPreviewBlock.None && !(courier && block == WorkPreviewBlock.Full)) return null;
            return courier && !site.HasStoredUnits ? null : site.Row;
        }

        static LocalDragonVisit Route(SliceSnapshot snapshot, IReadOnlyList<SceneDragonVM> dragons,
            string dragonId, SliceSnapshot.BuildingRow target, LocalIslandLandscape scenery)
        {
            if (target == null || dragons == null) return null;
            var blocked = new bool[Side * Side];
            var occupied = new HashSet<int>();
            foreach (var b in snapshot.Buildings)
            {
                LocalBuildPlacement.TryFootprint(b.DefinitionId, out int size);
                // Leave a one-cell shoulder, including the meshless workshop.
                for (int z = Math.Max(-Half, b.Y - 1); z <= Math.Min(Half - 1, b.Y + size); z++)
                for (int x = Math.Max(-Half, b.X - 1); x <= Math.Min(Half - 1, b.X + size); x++)
                {
                    int c = LocalBuilderRoute.Cell(x, z);
                    if (x >= b.X && x < b.X + size && z >= b.Y && z < b.Y + size && !occupied.Add(c)) return null;
                    blocked[c] = true;
                }
            }

            void Reserve(float x, float z, float radius)
            {
                for (int c = 0; c < blocked.Length; c++)
                {
                    var p = LocalBuilderRoute.Center(c);
                    if (Math.Abs(p.X - x) < radius && Math.Abs(p.Z - z) < radius) blocked[c] = true;
                }
            }
            SceneDragonVM actor = null;
            foreach (var d in dragons)
            {
                if (d == null || !(d.X >= Origin - Half + 3 && d.X <= Origin + Half - 3 &&
                    d.Z >= Origin - Half + 3 && d.Z <= Origin + Half - 3)) return null;
                if (d.DragonId != dragonId) Reserve(d.X, d.Z, 3);
                else if (actor != null || d.Working || d.X % 1 != 0 || d.Z % 1 != 0) return null;
                else actor = d;
            }
            if (actor == null) return null;
            if (scenery != null)
                foreach (var item in scenery.Plants)
                    if (item.Kind != NatureKind.Flowers) Reserve(item.X, item.Z, 1.6f);
            var workers = LocalBuilderRoute.Plan(null, snapshot);
            if (workers != null)
                foreach (var worker in workers.Values) Reserve(worker.Destination.X, worker.Destination.Z, 1.2f);

            int home = LocalBuilderRoute.Cell((int)actor.X - Origin, (int)actor.Z - Origin);
            var starts = new[] { home, home - 1, home - Side, home - Side - 1 };
            // An improvised starting point inside an obstacle cannot be walked out of safely.
            if (starts.Any(c => blocked[c])) return null;
            var parent = LocalBuilderRoute.Reachable(snapshot, starts, blocked);
            LocalBuildPlacement.TryFootprint(target.DefinitionId, out int width);
            var centre = new V3(Origin + target.X + width * .5f, 0, Origin + target.Y + width * .5f);
            // Prefer a visible landing on a camera-facing side, then try the far edges.
            foreach (int edge in LocalBuilderRoute.Perimeter(target))
            {
                var p = LocalBuilderRoute.Center(edge);
                int x = (int)p.X - Origin, z = (int)p.Z - Origin;
                if (x < target.X) x--; else if (x >= target.X + width) x++;
                if (z < target.Y) z--; else if (z >= target.Y + width) z++;
                if (x < -Half || x >= Half || z < -Half || z >= Half) continue;
                int end = LocalBuilderRoute.Cell(x, z);
                if (parent[end] < 0) continue;
                var path = new List<V3> { LocalBuilderRoute.Center(end) };
                for (int c = end; c != parent[c]; c = parent[c]) path.Add(LocalBuilderRoute.Center(parent[c]));
                path.Add(new V3(actor.X, 0, actor.Z));
                path.Reverse();
                return new LocalDragonVisit(path.ToArray(), centre);
            }
            return null;
        }

        // Run the very same curve backwards to return. Do not shortcut corners.
        public V3 Sample(float seconds, out V3 heading)
        {
            float distance = Speed * Math.Max(0, Math.Min(WalkSeconds, seconds));
            float step = distance < _firstLeg ? distance / _firstLeg : distance - _firstLeg + 1;
            int i = Math.Min((int)step, _points.Length - 2);
            heading = _points[i + 1] - _points[i];
            return seconds >= WalkSeconds ? Destination : V3.Lerp(_points[i], _points[i + 1], step - i);
        }
    }
}
