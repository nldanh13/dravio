using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Cosmetic paths only. Never infer a worker allocation, completion, or a
    // construction site for a new building from the animation.
    public sealed class LocalBuilderRoute
    {
        const int Side = LocalBuildPlacement.GridSize, Half = Side / 2;
        const int Free = -1, Blocked = -2;
        const float Speed = 2f, MaxSeconds = 3f;

        readonly int[] _path;
        internal IReadOnlyList<int> Cells => _path;
        readonly string _job, _uid;
        readonly long _epoch;
        readonly int _rotation;
        public bool Depart { get; }
        public float Seconds => Math.Min(MaxSeconds, (_path.Length - 1) / Speed);
        public V3 Destination => Center(_path[_path.Length - 1]);

        LocalBuilderRoute(SliceSnapshot read, string job, int rotation, int[] path, bool depart)
        {
            _job = job;
            _uid = read.Uid;
            _epoch = read.Epoch;
            _rotation = rotation;
            _path = path;
            Depart = depart && path.Length > 1;
        }

        public bool SameWalk(LocalBuilderRoute other) =>
            other != null && _uid == other._uid && _epoch == other._epoch &&
            _job == other._job && _rotation == other._rotation && _path.SequenceEqual(other._path);

        internal static int Cell(int x, int y) => (y + Half) * Side + x + Half;
        internal static V3 Center(int cell)
        {
            const float offset = BuildingCatalog.IslandSize / 2 - Half + .5f;
            return new V3(cell % Side + offset, 0, cell / Side + offset);
        }

        // Prefer the camera-facing edges. Endpoints are outside both footprints,
        // even at the map boundary or beside a rotated or meshless building.
        internal static IEnumerable<int> Perimeter(SliceSnapshot.BuildingRow row)
        {
            LocalBuildPlacement.TryFootprint(row.DefinitionId, out int size);
            for (int i = 0; i < size; i++)
            {
                if (row.Y > -Half) yield return Cell(row.X + i, row.Y - 1);
                if (row.X > -Half) yield return Cell(row.X - 1, row.Y + i);
            }
            for (int i = 0; i < size; i++)
            {
                if (row.X + size < Half) yield return Cell(row.X + size, row.Y + i);
                if (row.Y + size < Half) yield return Cell(row.X + i, row.Y + size);
            }
        }

        // One bounded four-way search. The builder always starts at the hut.
        // The independent scenery pass can supply its own entrance and exclusions.
        internal static int[] Reachable(SliceSnapshot snapshot, IEnumerable<int> entrances, bool[] excluded = null)
        {
            var parent = new int[Side * Side];
            Array.Fill(parent, Free);
            if (excluded != null)
                for (int i = 0; i < parent.Length; i++) if (excluded[i]) parent[i] = Blocked;
            foreach (var b in snapshot.Buildings)
            {
                LocalBuildPlacement.TryFootprint(b.DefinitionId, out int size);
                for (int y = b.Y; y < b.Y + size; y++)
                for (int x = b.X; x < b.X + size; x++)
                    parent[Cell(x, y)] = Blocked;
            }
            return Flood(entrances, parent);
        }

        internal static int[] FromCell(int start, bool[] blocked) =>
            FromCell(start, blocked, new int[Side * Side], new Queue<int>());

        internal static int[] FromCell(int start, bool[] blocked, int[] parent, Queue<int> queue)
        {
            queue.Clear();
            for (int i = 0; i < parent.Length; i++) parent[i] = blocked[i] ? Blocked : Free;
            if (!blocked[start])
            {
                parent[start] = start;
                queue.Enqueue(start);
            }
            return Flood(queue, parent);
        }

        static int[] Flood(IEnumerable<int> entrances, int[] parent)
        {
            var queue = new Queue<int>();
            foreach (int door in entrances)
            {
                if (parent[door] != Free) continue;
                parent[door] = door;
                queue.Enqueue(door);
                break;
            }
            return Flood(queue, parent);
        }

        static int[] Flood(Queue<int> queue, int[] parent)
        {
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                void Visit(int next)
                {
                    if (parent[next] != Free) return;
                    parent[next] = c;
                    queue.Enqueue(next);
                }
                if (c % Side > 0) Visit(c - 1);
                if (c % Side < Side - 1) Visit(c + 1);
                if (c >= Side) Visit(c - Side);
                if (c < parent.Length - Side) Visit(c + Side);
            }
            return parent;
        }

        public static IReadOnlyDictionary<string, LocalBuilderRoute> Plan(SliceSnapshot previous, SliceSnapshot next)
        {
            if (next?.CompletedSteps?.Length != 11 || next.Jobs == null ||
                !next.Jobs.Any(j => j?.Kind == "build") ||
                LocalBuildPlacement.MapState(next, "BLD_002", 0) != LocalPlacementState.Clear) return null;
            var huts = next.Buildings.Where(b => b.DefinitionId == "BLD_002").ToArray();
            if (huts.Length != 1) return null;

            var routes = new Dictionary<string, LocalBuilderRoute>(StringComparer.Ordinal);
            int[] parent = Reachable(next, Perimeter(huts[0]));
            var stations = new HashSet<int>();
            bool continuous = previous != null && previous.ServerReady && previous.ConfigVersion == next.ConfigVersion &&
                previous.CompletedSteps?.Length == 11 && previous.Jobs != null && previous.Buildings != null &&
                !string.IsNullOrEmpty(next.Uid) && previous.Uid == next.Uid && previous.Epoch == next.Epoch &&
                previous.Revision < next.Revision;
            foreach (var job in next.Jobs.Where(j => j.Kind == "build").OrderBy(j => j.Id, StringComparer.Ordinal))
            {
                var target = Array.Find(next.Buildings, b => b.Id == job.TargetId);
                if (target == null || target == huts[0] || routes.ContainsKey(target.Id)) continue;
                foreach (int end in Perimeter(target))
                {
                    if (parent[end] < 0 || !stations.Add(end)) continue;
                    var path = new List<int> { end };
                    for (int c = end; parent[c] != c; c = parent[c]) path.Add(parent[c]);
                    path.Reverse();
                    // A bootstrap or a repaint should find the worker already on site.
                    bool depart = continuous && !previous.Jobs.Any(j => j?.Id == job.Id) &&
                        previous.Buildings.Any(b => b?.Id == target.Id && b.DefinitionId == target.DefinitionId);
                    routes.Add(target.Id, new LocalBuilderRoute(next, job.Id, target.Rotation, path.ToArray(), depart));
                    break;
                }
            }
            return routes;
        }

        // Keep a natural pace. On long routes briefly scale out and back in
        // over the skipped middle, never cutting diagonally through a building.
        public float Sample(float seconds, out V3 point, out V3 direction)
        {
            float t = Math.Max(0, Math.Min(seconds, Seconds));
            float distance = t * Speed;
            float extra = _path.Length - 1 - MaxSeconds * Speed;
            float scale = 1;
            if (extra > 0)
            {
                float middle = t - MaxSeconds * .5f;
                scale = Math.Min(1, Math.Abs(middle) / .18f);
                if (middle >= 0) distance += extra;
            }
            int i = Math.Min((int)distance, _path.Length - 1);
            var start = Center(_path[i]);
            var end = Center(_path[Math.Min(i + 1, _path.Length - 1)]);
            point = V3.Lerp(start, end, distance - i);
            direction = end - start;
            return scale;
        }
    }
}
