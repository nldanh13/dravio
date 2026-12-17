using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    // A trip is only an intent to collect a particular producer. It owns no
    // resources. Opening another surface or changing the island cancels it.
    public sealed class IslandDelivery
    {
        public readonly string Building, Dragon, Resource;
        public readonly LocalDragonVisit Route;
        readonly string _uid;
        readonly long _revision, _settled, _epoch;

        IslandDelivery(IslandState state, BuildingState site, DragonState actor, string resource, LocalDragonVisit route)
        {
            _uid = state.Account.Uid;
            _revision = state.Revision;
            _epoch = state.SessionEpoch;
            _settled = site.LastSettledAt;
            Building = site.Id;
            Dragon = actor.Id;
            Resource = resource;
            Route = route;
        }

        static bool Ready(IslandState s, BuildingState site, long now) =>
            s?.Account?.TutorialDone == true && s.Online && !s.Syncing && s.Pending.Count == 0 &&
            site != null && site.Level > 0 && s.BuildJobOn(site.Id) == null &&
            BuildingPresenter.IsProducer(site) && BuildingPresenter.BufferNow(site, now) > 0;

        static bool Available(DragonState d, P1Rules rules, long now) =>
            d != null && !d.Evolving && (d.Task == null || d.Task.EndAt <= now) &&
            d.Energy >= rules.EnergyStopBelow && d.Satiety >= rules.HungerNormalMin &&
            LocalProductionAptitude.TryGet(d.SpeciesId, d.Age == AgeStage.Baby ? "baby" :
                d.Age == AgeStage.Juvenile ? "juvenile" : "adult", out _, out _);

        public bool Current(IslandState s, long now, P1Rules rules)
        {
            var site = s?.Building(Building);
            return Ready(s, site, now) && _uid == s.Account.Uid && _epoch == s.SessionEpoch &&
                _revision == s.Revision && _settled == site.LastSettledAt &&
                rules.Buildings.Get(site.TypeId)?.Produces == Resource && Available(s.Dragon(Dragon), rules, now);
        }

        public static IslandDelivery Plan(IslandState s, string id, long now, P1Rules rules,
            IReadOnlyList<SceneDragonVM> dragons)
        {
            var site = s?.Building(id);
            if (!Ready(s, site, now) || dragons == null || rules == null) return null;
            var def = rules.Buildings.Get(site.TypeId);
            if (string.IsNullOrEmpty(def?.Produces)) return null;
            const int side = BuildingCatalog.UnlockedGrid, margin = (BuildingCatalog.IslandSize - side) / 2;
            const int end = side + margin;
            int Cell(int x, int z) => (z - margin) * side + x - margin;
            var obstacles = new bool[side * side];
            foreach (var b in s.Buildings)
            {
                int size = rules.Buildings.Get(b.TypeId)?.Footprint ?? -1;
                if (size < 1 || b.X < margin || b.Y < margin || b.X > end - size || b.Y > end - size)
                    return null;
                for (int z = Math.Max(margin, b.Y - 1); z < Math.Min(end, b.Y + size + 1); z++)
                for (int x = Math.Max(margin, b.X - 1); x < Math.Min(end, b.X + size + 1); x++)
                    obstacles[Cell(x, z)] = true;
            }

            foreach (var model in dragons)
            {
                var dragon = s.Dragon(model.DragonId);
                if (model.Working || !Available(dragon, rules, now) ||
                    !(model.X >= margin && model.X < end && model.Z >= margin && model.Z < end)) continue;
                var blocked = (bool[])obstacles.Clone();
                foreach (var other in dragons)
                {
                    if (other == model) continue;
                    for (int i = 0; i < blocked.Length; i++)
                    {
                        var p = LocalBuilderRoute.Center(i);
                        if (Math.Abs(p.X - other.X) < 1.5f && Math.Abs(p.Z - other.Z) < 1.5f) blocked[i] = true;
                    }
                }
                int start = Cell((int)model.X, (int)model.Z);
                if (blocked[start]) continue;
                var parents = LocalBuilderRoute.FromCell(start, blocked);
                int width = def.Footprint;
                var center = new V3(site.X + width * .5f, 0, site.Y + width * .5f);
                for (int i = 0; i < width; i++)
                foreach (var (x, z) in new[] { (site.X + i, site.Y - 2), (site.X - 2, site.Y + i),
                    (site.X + i, site.Y + width + 1), (site.X + width + 1, site.Y + i) })
                {
                    if (x < margin || z < margin || x >= end || z >= end) continue;
                    int goal = Cell(x, z);
                    if (parents[goal] < 0 || goal == start) continue;
                    var path = new List<V3>();
                    for (int c = goal; c != start; c = parents[c]) path.Add(LocalBuilderRoute.Center(c));
                    var home = new V3(model.X, 0, model.Z);
                    var first = LocalBuilderRoute.Center(start);
                    if ((home - first).Length > 0) path.Add(first);
                    path.Add(home);
                    path.Reverse();
                    return new IslandDelivery(s, site, dragon, def.Produces, new LocalDragonVisit(path.ToArray(), center));
                }
            }
            return null;
        }
    }
}
