using System;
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
            if (s == null || s.ConfigVersion != 1 || row == null || string.IsNullOrEmpty(row.DefinitionId) ||
                row.X < -32 || row.X > 31 || row.Y < -32 || row.Y > 31 ||
                (row.Rotation != 0 && row.Rotation != 90 && row.Rotation != 180 && row.Rotation != 270) ||
                row.Level < 1 || row.Level > 25) return false;
            var def = BuildingCatalog.P1.Get(row.DefinitionId);
            if (def == null || !BuildingShapes.Types.Contains(row.DefinitionId)) return false; // No generic substitute.
            model = new SceneBuildingVM {
                BuildingId = row.Id, TypeId = row.DefinitionId, NameText = def.Name.Get(lang),
                LevelText = row.Level.ToString(System.Globalization.CultureInfo.InvariantCulture),
                X = row.X + BuildingCatalog.IslandSize / 2, Y = row.Y + BuildingCatalog.IslandSize / 2,
                Footprint = def.Footprint, ServerAnchor = true, ServerRotation = row.Rotation
            };
            // No busy scaffold, buffer-percent bubble, production, or job progress:
            // they require a reviewed scene/occupancy mapping and capacity fields.
            return true;
        }

        public static bool TryDragonPreview(SliceSnapshot s, SliceSnapshot.DragonRow row, out SceneDragonVM model)
        {
            model = null;
            if (s == null || s.ConfigVersion != 1 || row == null) return false;
            var def = SpeciesCatalog.P1.Get(row.SpeciesId);
            if (def == null || string.IsNullOrEmpty(def.FamilyId) || string.IsNullOrEmpty(def.Element)) return false;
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
