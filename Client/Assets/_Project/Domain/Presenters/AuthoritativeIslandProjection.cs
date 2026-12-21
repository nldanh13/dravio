using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    public enum IslandActionBlock { None, NotReady, Finished, MissingTarget, SelectTarget, WaitRead }

    // View-only projection. The signed server point is translated to the
    // existing 64-unit scene; this is a visual anchor, NOT an occupancy/placement rule.
    // Catalog version 1 is the reviewed disposable fixture; catalog data here is
    // used for model appearance only, never for balances, prices, or capacity.
    public static class AuthoritativeIslandProjection
    {
        public static bool TryBuilding(SliceSnapshot s, SliceSnapshot.BuildingRow row, Lang lang, out SceneBuildingVM model)
        {
            model = null;
            if (s == null || s.ConfigVersion != 1 || row == null || string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrEmpty(row.DefinitionId) ||
                row.X < -32 || row.X > 31 || row.Y < -32 || row.Y > 31 ||
                (row.Rotation != 0 && row.Rotation != 90 && row.Rotation != 180 && row.Rotation != 270) ||
                row.Level < 1 || row.Level > 25) return false;
            // The starter builder's hut is published without a catalog entry;
            // its footprint and name come from the same reviewed helpers as placement.
            // Every other type still needs a catalog record. No generic substitute.
            if (!BuildingShapes.Types.Contains(row.DefinitionId) ||
                (row.DefinitionId != "BLD_002" && BuildingCatalog.P1.Get(row.DefinitionId) == null) ||
                !LocalBuildPlacement.TryFootprint(row.DefinitionId, out int footprint)) return false;
            model = new SceneBuildingVM {
                BuildingId = row.Id, TypeId = row.DefinitionId, NameText = AuthoritativeIslandPresentation.BuildingName(s, row, lang),
                LevelText = row.Level.ToString(System.Globalization.CultureInfo.InvariantCulture),
                X = row.X + BuildingCatalog.IslandSize / 2, Y = row.Y + BuildingCatalog.IslandSize / 2,
                Footprint = footprint, ServerAnchor = true, ServerRotation = row.Rotation,
                // Only upgrades have an existing building to attach a worker to.
                // A deadline never ends the animation without a server update.
                Busy = s.ServerReady && s.CompletedSteps?.Length == 11 &&
                    s.Jobs?.Any(j => j?.Kind == "build" && j.State == "started" &&
                        !string.IsNullOrWhiteSpace(j.Id) && j.TargetId == row.Id) == true
            };
            return true;
        }

        public static bool TryDragonPreview(SliceSnapshot s, SliceSnapshot.DragonRow row, out SceneDragonVM model)
        {
            model = null;
            if (s == null || s.ConfigVersion != 1 || row == null) return false;
            var def = SpeciesCatalog.P1.Get(row.SpeciesId);
            if (def == null || !DragonShapes.Families.Contains(def.FamilyId) || string.IsNullOrEmpty(def.Element)) return false;
            AgeSize size;
            switch (row.Age)
            {
                case "baby": size = AgeSize.Small; break;
                case "juvenile": size = AgeSize.Medium; break;
                case "adult": size = AgeSize.Large; break;
                default: return false;
            }
            // Zero is the origin of a separate display stage, not a world coordinate.
            model = new SceneDragonVM { DragonId = row.Id, FamilyId = def.FamilyId, ElementId = def.Element,
                Size = size, X = 0, Z = 0 };
            return true;
        }

        // A decorative home exists only in the view-model. Preferences are
        // world points, never building anchors, navigation rules or commands.
        public static List<SceneDragonVM> IslandDragons(SliceSnapshot snapshot, List<SceneBuildingVM> buildings, Lang lang,
            IReadOnlyDictionary<string, (int X, int Z)> preferred = null)
        {
            var models = new List<SceneDragonVM>();
            var hq = RestArea(snapshot, buildings);
            if (hq == null) return models;

            // Reserve valid choices first so an automatic spot cannot displace
            // another dragon's home. Ordinal ID breaks ties on conflicting saves.
            var obstacles = Obstacles(snapshot, buildings);
            foreach (var row in snapshot.ActiveDragons.OrderBy(d => d?.Id, StringComparer.Ordinal))
            {
                if (!TryIdleDragon(snapshot, row, out var vm)) continue;
                if (preferred != null && preferred.TryGetValue(row.Id, out var point) &&
                    Clear(obstacles, models, row.Id, point.X, point.Z))
                    (vm.X, vm.Z) = point;

                // H04 §1, using the last verified values at full milli precision.
                var rules = P1Rules.Default;
                if (row.HealthMilli < rules.HealthLowBelow * 1000) vm.Badge = DragonBadge.Sick;
                else if (row.SatietyMilli < rules.HungerNormalMin * 1000) vm.Badge = DragonBadge.Hungry;
                else if (row.EnergyMilli == 0) vm.Badge = DragonBadge.Tired;
                // AN02–03 use the work-stop threshold for tired motion. H04
                // reserves the tired badge for zero energy. Neither ticks biology.
                vm.IdleStyle = vm.Badge == DragonBadge.Sick || row.EnergyMilli < rules.EnergyStopBelow * 1000 ||
                    row.SatietyMilli < (rules.HungerStarvingMax + 1) * 1000 ? DragonIdleStyle.Rest :
                    vm.Badge == DragonBadge.Hungry ? DragonIdleStyle.Hungry : DragonIdleStyle.Playful;
                var key = DragonPresenter.BadgeKey(vm.Badge);
                if (key != null) vm.BadgeText = Loc.Get(key, lang);
                models.Add(vm);
            }
            // Unassigned previews still have their stage origin (0,0). Reserve
            // a free spot for each or leave it available in the roster only.
            using var homes = RestSpots(hq).GetEnumerator();
            foreach (var vm in models)
            {
                if (vm.X != 0) continue;
                while (homes.MoveNext())
                {
                    var p = homes.Current;
                    if (!Clear(obstacles, models, vm.DragonId, p.X, p.Z)) continue;
                    (vm.X, vm.Z) = p;
                    break;
                }
            }
            models.RemoveAll(vm => vm.X == 0);
            return models;
        }

        public static bool CanRestAt(SliceSnapshot snapshot, List<SceneBuildingVM> buildings, List<SceneDragonVM> dragons,
            string dragonId, int x, int z)
        {
            if (RestArea(snapshot, buildings) == null || dragons == null || string.IsNullOrWhiteSpace(dragonId) ||
                !dragons.Any(d => d?.DragonId == dragonId) ||
                !TryIdleDragon(snapshot, snapshot.ActiveDragons.FirstOrDefault(d => d?.Id == dragonId), out _)) return false;
            return Clear(Obstacles(snapshot, buildings), dragons, dragonId, x, z);
        }

        static SceneBuildingVM RestArea(SliceSnapshot snapshot, List<SceneBuildingVM> buildings)
        {
            if (snapshot == null || !snapshot.ServerReady || snapshot.ConfigVersion != 1 ||
                snapshot.CompletedSteps?.Length != 11 || snapshot.ActiveDragons == null || snapshot.Buildings == null)
                return null;
            return buildings?.Find(b => b != null && b.ServerAnchor && b.TypeId == BuildingCatalog.Hq);
        }

        static bool TryIdleDragon(SliceSnapshot snapshot, SliceSnapshot.DragonRow row, out SceneDragonVM vm)
        {
            vm = null;
            return row?.Activity == "idle" && !string.IsNullOrWhiteSpace(row.Id) &&
                row.HealthMilli >= 0 && row.HealthMilli <= 100000 && row.SatietyMilli >= 0 && row.SatietyMilli <= 100000 &&
                row.EnergyMilli >= 0 && row.EnergyMilli <= 100000 && TryDragonPreview(snapshot, row, out vm);
        }

        // Keep 3 m for the 1.2 m wander radius plus the adult silhouette.
        const int Margin = 3, Spacing = 2 * Margin;
        const int Origin = BuildingCatalog.IslandSize / 2;
        const int MinHome = Origin - LocalBuildPlacement.GridSize / 2 + Margin;
        const int MaxHome = Origin + LocalBuildPlacement.GridSize / 2 - Margin;

        static HashSet<(int X, int Z, int Size)> Obstacles(SliceSnapshot snapshot, List<SceneBuildingVM> buildings)
        {
            var occupied = new HashSet<(int X, int Z, int Size)>();
            foreach (var b in buildings)
                if (b != null) occupied.Add((b.X, b.Y, b.Footprint));
            // Even a structure without a 3D mesh (e.g. BLD_002) occupies land.
            foreach (var row in snapshot.Buildings)
                if (row != null && LocalBuildPlacement.TryFootprint(row.DefinitionId, out int size))
                    occupied.Add((row.X + Origin, row.Y + Origin, size));
            return occupied;
        }

        static bool Clear(HashSet<(int X, int Z, int Size)> obstacles, List<SceneDragonVM> dragons, string id, int x, int z)
        {
            if (x < MinHome || x > MaxHome || z < MinHome || z > MaxHome) return false;
            // Both server and scene anchors are lower-left corners.
            foreach (var b in obstacles)
                if (x > b.X - Margin && x < b.X + b.Size + Margin &&
                    z > b.Z - Margin && z < b.Z + b.Size + Margin) return false;
            foreach (var d in dragons)
                if (d != null && d.DragonId != id && Math.Abs(x - d.X) < Spacing && Math.Abs(z - d.Z) < Spacing) return false;
            return true;
        }

        static IEnumerable<(int X, int Z)> RestSpots(SceneBuildingVM hq)
        {
            // Keep the small HQ-aligned lattice first. Only search the gaps
            // if custom homes or dense construction have exhausted that lattice.
            var spots = new List<(int X, int Z)>();
            for (int pass = 0; pass < 2; pass++)
            {
                spots.Clear();
                for (int z = MinHome; z <= MaxHome; z++)
                    for (int x = MinHome; x <= MaxHome; x++)
                    {
                        bool aligned = (x - hq.X) % Spacing == 0 && (z - hq.Y) % Spacing == 0;
                        if (aligned == (pass == 0)) spots.Add((x, z));
                    }
                foreach (var p in spots.OrderBy(p => (p.X - hq.X) * (p.X - hq.X) + (p.Z - hq.Y) * (p.Z - hq.Y)))
                    yield return p;
            }
        }

        public static bool HasSelection(SliceSnapshot s, string kind, string id)
        {
            if (s == null || string.IsNullOrEmpty(id)) return false;
            switch (kind)
            {
                case "building": return s.Buildings.Any(b => b.Id == id);
                case "dragon": return s.ActiveDragons.Any(d => d.Id == id);
                case "job": return s.Jobs.Any(j => j.Id == id);
                default: return false;
            }
        }

        // The rendered step must still describe the exact current checkpoint.
        // A coroutine may publish a new frame after the last presentation update.
        public static IslandActionBlock PresentedAction(GameState state, SliceSnapshot shown, string kind, string id)
        {
            var current = state?.Snapshot;
            if (current == null || shown == null || shown.Uid != current.Uid ||
                shown.Epoch != current.Epoch || shown.Revision != current.Revision ||
                shown.AsOfMilliseconds != current.AsOfMilliseconds || shown.ConfigVersion != current.ConfigVersion ||
                shown.CompletedSteps.Length != current.CompletedSteps.Length) return IslandActionBlock.NotReady;
            return Action(state, kind, id);
        }

        // Only the current step and exact checkpoint target can be submitted.
        // Missing target is distinct from a selected wrong target.
        public static IslandActionBlock Action(GameState state, string kind, string id)
        {
            if (state == null || !state.CanWrite || state.Pending || state.StorageBlocked ||
                state.TakeoverRequired || state.CanRecoverTakeover) return IslandActionBlock.NotReady;
            var s = state.Snapshot;
            if (s == null || !s.ServerReady || s.ConfigVersion != 1) return IslandActionBlock.NotReady;
            if (state.NextEndpoint == null) return IslandActionBlock.Finished;
            var t = s.TutorialState;
            string expectedKind = null, target = null;
            switch (state.NextEndpoint)
            {
                case "region.profile_confirm":
                case "leader.create":
                case "tutorial.find_egg":
                case "tutorial.build_farm":
                case "tutorial.complete": break;
                case "intro.complete_or_skip":
                    // An empty delta preserves snapshot.as_of; it is not the current server clock.
                    // Explicit attempts remain subject to the server's timer and NOT_READY receipt.
                    if (!t.HasIntroStartedAt) return IslandActionBlock.MissingTarget;
                    break;
                case "tutorial.place_egg":
                    var nests = s.Buildings.Where(b => b.DefinitionId == "BLD_003").ToArray();
                    if (nests.Length != 1 || string.IsNullOrEmpty(t.StarterEggId) ||
                        !s.Eggs.Any(e => e.Id == t.StarterEggId)) return IslandActionBlock.MissingTarget;
                    expectedKind = "building"; target = nests[0].Id; break;
                case "tutorial.hatch_complete":
                    var job = s.Jobs.FirstOrDefault(j => j.Id == t.StarterHatchJobId && j.Kind == "hatch");
                    if (job == null) return IslandActionBlock.MissingTarget;
                    // The local hatch projection stays started until the completion command.
                    // A known timed job can be submitted explicitly; the server checks its deadline.
                    if (job.State != "ready" && (job.State != "started" || !job.HasEndAt))
                        return IslandActionBlock.WaitRead;
                    expectedKind = "job"; target = job.Id; break;
                case "tutorial.dragon_seen":
                case "tutorial.feed":
                    expectedKind = "dragon"; target = t.StarterDragonId; break;
                case "building.collect":
                    expectedKind = "building"; target = t.StarterFarmId;
                    if (!s.Buildings.Any(b => b.Id == target && b.DefinitionId == "BLD_004"))
                        return IslandActionBlock.MissingTarget;
                    break;
                default: return IslandActionBlock.NotReady;
            }
            if (expectedKind != null)
            {
                if (!HasSelection(s, expectedKind, target)) return IslandActionBlock.MissingTarget;
                if (kind != expectedKind || id != target) return IslandActionBlock.SelectTarget;
            }
            return state.Allows(state.NextEndpoint) ? IslandActionBlock.None : IslandActionBlock.NotReady;
        }
    }
}
