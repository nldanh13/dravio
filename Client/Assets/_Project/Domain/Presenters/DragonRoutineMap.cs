using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum DragonRoutine { Wander, Tend, SeekFood, Socialize, Shelter }

    /// <summary>Presentation-only walks. Carries geometry, never orders, balances or claimable deliveries.</summary>
    public sealed class DragonRoutineMap
    {
        const int Side = LocalBuildPlacement.GridSize, Margin = (BuildingCatalog.IslandSize - Side) / 2;
        readonly bool[] _blocked = new bool[Side * Side];
        readonly List<(string type, int x, int z, int size, bool ready)> _sites =
            new List<(string, int, int, int, bool)>();
        readonly List<int> _producers = new List<int>();
        readonly bool _valid = true;
        // Each island owns its scratch space. Returned walks own their waypoints.
        readonly int[] _parents = new int[Side * Side];
        readonly Queue<int> _frontier = new Queue<int>(Side * 4);

        public DragonRoutineMap(IslandState state, BuildingCatalog catalog)
        {
            foreach (var b in state.Buildings)
            {
                var def = catalog.Get(b.TypeId);
                int size = def?.Footprint ?? 0;
                bool ready = b.Level > 0 && state.BuildJobOn(b.Id) == null;
                if (ready && def?.Produces != null) _producers.Add(_sites.Count);
                _sites.Add((b.TypeId, b.X, b.Y, size, ready));
                if (size <= 0 || b.X < Margin || b.Y < Margin ||
                    b.X > Margin + Side - size || b.Y > Margin + Side - size)
                {
                    _valid = false;
                    continue;
                }
                // Leave room for tails and wings on both sides of a turn.
                for (int z = Math.Max(Margin, b.Y - 1); z <= Math.Min(Margin + Side - 1, b.Y + size); z++)
                for (int x = Math.Max(Margin, b.X - 1); x <= Math.Min(Margin + Side - 1, b.X + size); x++)
                    _blocked[Cell(x, z)] = true;
            }
        }

        public bool Matches(IslandState state)
        {
            if (_sites.Count != state.Buildings.Count) return false;
            for (int i = 0; i < _sites.Count; i++)
            {
                var b = state.Buildings[i];
                var site = _sites[i];
                if (site.type != b.TypeId || site.x != b.X || site.z != b.Y ||
                    site.ready != (b.Level > 0 && state.BuildJobOn(b.Id) == null)) return false;
            }
            return true;
        }

        static int Cell(int x, int z) => (z - Margin) * Side + x - Margin;

        /// <summary>Choose an unoccupied stop and retrace the same route home. Called at decision time only.</summary>
        public LocalDragonVisit Plan(V3 home, DragonRoutine activity, int turn, V3 friend, IReadOnlyList<V3> occupied)
        {
            if (!_valid || !(home.X >= Margin && home.Z >= Margin &&
                home.X < Margin + Side && home.Z < Margin + Side)) return null;
            int start = Cell((int)home.X, (int)home.Z);
            if (_blocked[start]) return null;
            var parent = LocalBuilderRoute.FromCell(start, _blocked, _parents, _frontier);
            int best = -1, cost = int.MaxValue;
            V3 look = home;
            void Consider(int x, int z, V3 focus)
            {
                if (x < Margin || z < Margin || x >= Margin + Side || z >= Margin + Side) return;
                int goal = Cell(x, z);
                if (goal == start || parent[goal] < 0) return;
                var stop = LocalBuilderRoute.Center(goal);
                for (int i = 0; i < occupied.Count; i++)
                    if ((stop - occupied[i]).Length < 1.8f) return;
                int steps = 0;
                for (int c = goal; c != start; c = parent[c])
                    if (++steps >= cost || steps > 22) return;
                cost = steps;
                best = goal;
                look = focus;
            }

            if (activity == DragonRoutine.Wander)
            {
                // Vary the starting direction each walk. Try another side if a building blocks this one.
                for (int i = 0; i < 8 && best < 0; i++)
                {
                    double angle = (turn + i) * Math.PI / 4;
                    Consider((int)(home.X + 2.5 * Math.Cos(angle)), (int)(home.Z + 2.5 * Math.Sin(angle)), home);
                }
            }
            else if (activity == DragonRoutine.Socialize)
            {
                for (int i = 0; i < 4; i++)
                {
                    double angle = i * Math.PI / 2;
                    Consider((int)(friend.X + 2.5 * Math.Cos(angle)), (int)(friend.Z + 2.5 * Math.Sin(angle)), friend);
                }
            }
            else
            {
                int chosen = _producers.Count > 0 ? turn % _producers.Count : -1;
                for (int i = 0; i < _sites.Count; i++)
                {
                    var site = _sites[i];
                    if (!site.ready) continue;
                    if (activity == DragonRoutine.Tend && (chosen < 0 || i != _producers[chosen])) continue;
                    if (activity == DragonRoutine.SeekFood && site.type != TutorialPresenter.FarmType) continue;
                    if (activity == DragonRoutine.Shelter && site.type != BuildingCatalog.Hq &&
                        site.type != TutorialPresenter.NestType) continue;
                    int x = site.x, z = site.z, w = site.size;
                    var center = new V3(x + w * .5f, 0, z + w * .5f);
                    for (int j = 0; j < w; j++)
                    {
                        Consider(x + j, z - 2, center);
                        Consider(x - 2, z + j, center);
                        Consider(x + j, z + w + 1, center);
                        Consider(x + w + 1, z + j, center);
                    }
                }
            }
            if (best < 0) return null;
            var first = LocalBuilderRoute.Center(start);
            bool connector = (home - first).Length > .0001f;
            var path = new V3[cost + (connector ? 2 : 1)];
            int cursor = path.Length;
            for (int c = best; c != start; c = parent[c]) path[--cursor] = LocalBuilderRoute.Center(c);
            if (connector) path[1] = first;
            path[0] = home;
            return new LocalDragonVisit(path, look);
        }
    }
}
