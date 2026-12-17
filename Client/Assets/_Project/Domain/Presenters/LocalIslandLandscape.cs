using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    // An Editor garden sketch. Neither stones nor foliage are road tiles,
    // obstacles or owned decorations. Only decorative rehearsals read the foliage positions.
    public sealed class LocalIslandLandscape
    {
        const int Side = LocalBuildPlacement.GridSize, Half = Side / 2;
        const int Origin = BuildingCatalog.IslandSize / 2;
        public const int MaxStones = 96;
        readonly List<V3> _stones = new List<V3>();
        readonly List<NatureItem> _plants = new List<NatureItem>();
        readonly List<V3> _meadows = new List<V3>();
        public IReadOnlyList<V3> Stones => _stones;
        public IReadOnlyList<NatureItem> Plants => _plants;
        public IReadOnlyList<V3> Meadows => _meadows;

        public bool SameLayout(LocalIslandLandscape other) => other != null &&
            _stones.SequenceEqual(other._stones) && _plants.SequenceEqual(other._plants) &&
            _meadows.SequenceEqual(other._meadows);

        // Mesh fronts face -Z before server rotation. If a door abuts another
        // building or the boundary, prefer the nearest reachable side.
        static IEnumerable<int> Entrances(SliceSnapshot.BuildingRow row)
        {
            LocalBuildPlacement.TryFootprint(row.DefinitionId, out int size);
            float x = row.X + Origin + size * .5f, z = row.Y + Origin + size * .5f;
            float front = (size + 1) * .5f;
            switch (row.Rotation)
            {
                case 90: x -= front; break;
                case 180: z += front; break;
                case 270: x += front; break;
                default: z -= front; break;
            }
            return LocalBuilderRoute.Perimeter(row).OrderBy(cell =>
            {
                var p = LocalBuilderRoute.Center(cell);
                return Math.Abs(p.X - x) + Math.Abs(p.Z - z);
            });
        }

        public static LocalIslandLandscape Plan(SliceSnapshot snapshot, IReadOnlyList<SceneDragonVM> dragons)
        {
            if (snapshot?.CompletedSteps?.Length != 11 || dragons == null ||
                LocalBuildPlacement.MapState(snapshot, BuildingCatalog.Hq, 0) != LocalPlacementState.Clear) return null;

            var taken = new bool[Side * Side];
            SliceSnapshot.BuildingRow hall = null;
            foreach (var b in snapshot.Buildings)
            {
                if (b.Level < 1 || b.Level > 25) return null;
                if (b.DefinitionId == BuildingCatalog.Hq)
                {
                    if (hall != null) return null;
                    hall = b;
                }
                // Also reserve published structures without a mesh, including the hut.
                LocalBuildPlacement.TryFootprint(b.DefinitionId, out int size);
                for (int z = b.Y; z < b.Y + size; z++)
                for (int x = b.X; x < b.X + size; x++)
                {
                    int c = LocalBuilderRoute.Cell(x, z);
                    if (taken[c]) return null;
                    taken[c] = true;
                }
            }
            if (hall == null) return null;

            // Keep the same three metres as the idle dragon rest area, including
            // custom homes. Reserve whole intersecting cells, even for a thin stone.
            foreach (var d in dragons)
            {
                if (d == null || !(d.X >= Origin - Half && d.X < Origin + Half &&
                                   d.Z >= Origin - Half && d.Z < Origin + Half)) return null;
                for (int cell = 0; cell < taken.Length; cell++)
                {
                    var p = LocalBuilderRoute.Center(cell);
                    if (Math.Abs(p.X - d.X) < 3.5f && Math.Abs(p.Z - d.Z) < 3.5f) taken[cell] = true;
                }
            }

            var garden = new LocalIslandLandscape();
            // The union of paths shares a single trunk. Never truncate a
            // connection midway when it would exceed the rendering budget.
            var parents = LocalBuilderRoute.Reachable(snapshot, Entrances(hall), taken);
            var branch = new List<int>();
            foreach (var b in snapshot.Buildings.OrderBy(b => b.Id, StringComparer.Ordinal))
            {
                if (b == hall || !BuildingShapes.Types.Contains(b.DefinitionId)) continue;
                foreach (int end in Entrances(b))
                {
                    if (parents[end] < 0) continue;
                    branch.Clear();
                    for (int c = end; !taken[c]; c = parents[c])
                    {
                        branch.Add(c);
                        if (parents[c] == c) break;
                    }
                    if (garden._stones.Count + branch.Count <= MaxStones)
                        foreach (int c in branch)
                        {
                            taken[c] = true;
                            garden._stones.Add(LocalBuilderRoute.Center(c));
                        }
                    break;
                }
            }
            // A worker may share stepping stones, never a tree or a rock.
            var workers = LocalBuilderRoute.Plan(null, snapshot);
            if (workers != null)
                foreach (var walk in workers.Values)
                    foreach (int c in walk.Cells) taken[c] = true;
            garden.AddGroves(taken);
            // Last pass only. Low flowers never enter the obstacle list read by
            // the dragon visit preview or the published placement grid.
            foreach (var (x, z) in Clearings)
                if (Reserve(taken, x - 1, z - 1, 2))
                    garden._meadows.Add(new V3(Origin + x, 0, Origin + z));
            return garden;
        }

        static bool Reserve(bool[] taken, int x, int z, int size)
        {
            if (x < -Half || x + size > Half || z < -Half || z + size > Half) return false;
            for (int j = z; j < z + size; j++)
            for (int k = x; k < x + size; k++)
                if (taken[LocalBuilderRoute.Cell(k, j)]) return false;
            for (int j = z; j < z + size; j++)
            for (int k = x; k < x + size; k++)
                taken[LocalBuilderRoute.Cell(k, j)] = true;
            return true;
        }

        // Fixed asymmetrical groups stay put across refreshes. Drop an entire
        // group if its 5x5 envelope would touch a path, home or footprint.
        static readonly (int x, int z)[] Groves = {
            (-12, 4), (-9, -8), (3, 8), (8, -6), (-2, -10), (11, 2),
            (-12, 11), (9, 12), (13, -12), (-5, 13), (-14, -3), (3, -4)
        };

        // Lattice corners, inner clearings first for the small flight detail.
        static readonly (int x, int z)[] Clearings = {
            (-4, -3), (-2, 5), (2, 3), (-7, 4), (5, 5), (-8, -2), (7, -2), (0, -5),
            (0, 9), (-4, 9), (9, 7), (-8, 11), (14, 8), (14, 14), (4, 14), (0, 13),
            (-9, 15), (-15, 8), (-8, 7), (-15, 1), (-13, -8), (-11, -12), (-15, -14), (-6, -12),
            (-3, -14), (3, -13), (7, -10), (9, -14), (14, -5), (12, -8), (15, -1), (-5, -6)
        };

        void AddGroves(bool[] taken)
        {
            for (int i = 0; i < Groves.Length; i++)
            {
                var (x, z) = Groves[i];
                if (!Reserve(taken, x - 2, z - 2, 5)) continue;
                float sign = i % 2 == 0 ? 1 : -1;
                int member = 0;
                void Add(NatureKind kind, float dx, float dz, float scale) => _plants.Add(new NatureItem {
                    X = Origin + x + .5f + dx * sign, Z = Origin + z + .5f + dz,
                    Kind = kind, Scale = scale, Yaw = (i * 137 + member++ * 53) % 360
                });
                Add(i % 3 == 0 ? NatureKind.RoundTree : NatureKind.Pine, 0, .35f, .87f + .09f * (i % 4));
                Add(i % 3 == 1 ? NatureKind.Pine : NatureKind.Bush, 1.07f, -.34f, .72f);
                Add(NatureKind.Rock, -.92f, -.46f, .82f + .12f * (i % 3));
                if (i % 2 == 0) Add(NatureKind.Flowers, .05f, -1.04f, .84f);
            }
        }

        // Faceted grass skirts visually ground each cluster. Even the largest
        // skirt stays inside the reserved square at any yaw.
        static void Turf(ProcMesh m, float radius)
        {
            V3 Edge(int i)
            {
                double angle = i * Math.PI / 5;
                float r = radius * (i % 3 == 0 ? 1f : .78f);
                return new V3((float)Math.Cos(angle) * r, .014f, (float)Math.Sin(angle) * r * .76f);
            }
            var previous = Edge(9);
            for (int i = 0; i < 10; i++)
            {
                var next = Edge(i);
                m.Tri(i < 4 ? "turfSun" : "turf", V3.Up * .035f, next, previous);
                previous = next;
            }
        }

        static void Blossom(ProcMesh m, V3 root, float scale, string petals)
        {
            var tip = root + V3.Up * (.21f * scale);
            var axis = new V3(scale, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var side = V3.Cross(V3.Up, axis);
                var leaf = root + axis * .25f + V3.Up * .13f;
                m.Tri("leaf2", tip, leaf, root + side * .12f);
                m.Tri("bush", tip, root - side * .12f, leaf);
                var rim = tip + axis * .15f + V3.Up * .048f;
                m.Tri(petals, tip, rim - side * .072f, rim + side * .072f);
                m.Tri("pollen", tip + V3.Up * .065f, tip + axis * .06f, tip + side * .06f);
                axis = side;
            }
        }

        public ProcMesh BuildMesh()
        {
            var m = NatureShapes.Build(_plants);
            foreach (var item in _plants)
            {
                if (item.Kind != NatureKind.RoundTree && item.Kind != NatureKind.Pine) continue;
                m.Offset = new V3(item.X, 0, item.Z);
                m.YawDeg = item.Yaw;
                Turf(m, 1.88f * item.Scale);
            }
            foreach (var p in _meadows)
            {
                int seed = (int)p.X * 37 + (int)p.Z * 61;
                m.Offset = p;
                m.YawDeg = seed % 360;
                Turf(m, .79f + .05f * (seed % 4));
                Blossom(m, new V3(-.26f, 0, -.12f), 1.12f, seed % 3 == 0 ? "flower2" : "flower");
                Blossom(m, new V3(.24f, 0, -.2f), .87f, "daisy");
                Blossom(m, new V3(.09f, 0, .21f), .96f, seed % 2 == 0 ? "flower" : "flower2");
            }
            m.YawDeg = 0;
            foreach (var center in _stones)
            {
                // Leave grass between low, worn stones. Jitter and radius
                // together stay below half a cell and use no global RNG.
                int n = ((int)center.X * 37 + (int)center.Z * 61) % 101;
                m.Offset = center + new V3((n % 5 - 2) * .038f, 0, (n % 7 - 3) * .025f);
                float r = .33f + (n % 4) * .026f;
                m.Segment(n % 3 == 0 ? "slate" : "sandstone", V3.Zero, V3.Up * .052f,
                    r, r - .045f, 6 + n % 2, n * 13);
            }
            return m;
        }
    }
}
