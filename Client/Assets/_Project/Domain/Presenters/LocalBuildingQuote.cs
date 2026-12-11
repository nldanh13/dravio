using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Display-only cost for the pinned config-1 Editor fixture. A quote never
    // reserves currency, predicts builder availability or approves occupancy.
    // Missing rows/version are blocked rather than extrapolated beyond the
    // checked-in release table. The server recomputes every admission and cost.
    public sealed class LocalBuildingQuote
    {
        public BuildingDef Definition { get; private set; }
        public long TargetLevel { get; private set; }
        public IReadOnlyList<(string res, long amount)> Cost { get; private set; }

        public static bool TryGet(SliceSnapshot shown, LocalP1Command command, out LocalBuildingQuote quote)
        {
            quote = null;
            if (shown == null || command == null || shown.ConfigVersion != 1 ||
                command.Check(shown, true) != LocalP1Block.None) return false;
            BuildingDef def;
            long target;
            IReadOnlyList<(string res, long amount)> cost;
            if (command.Action == LocalP1Action.CreateBuilding)
            {
                // Snapshot jobs do not include the definition of an unfinished
                // new structure. Do not quote a first-instance price while an
                // unseen instance could change that price at admission.
                if (shown.Jobs.Any(j => j.Kind == "build" && !shown.Buildings.Any(b => b.Id == j.TargetId))) return false;
                def = BuildingCatalog.P1.Get(command.DefinitionId);
                if (def == null || def.Prebuilt || def.UnlockHq > shown.HqLevel) return false;
                int count = shown.Buildings.Count(b => b.DefinitionId == def.TypeId);
                if (count >= BuildingCatalog.MaxAt(def, shown.HqLevel)) return false;
                target = 1;
                var row = def.Level(1);
                if (row == null || row.Steps != 1) return false;
                cost = count == 0 && def.FirstBuildFree ? Array.Empty<(string, long)>() :
                    count == 1 && def.SecondInstanceHq > 0 ? def.SecondInstanceCost : row.CostEachStep;
            }
            else if (command.Action == LocalP1Action.UpgradeBuilding)
            {
                var building = shown.Buildings.Single(b => b.Id == command.TargetId);
                def = BuildingCatalog.P1.Get(building.DefinitionId);
                target = building.Level + 1;
                var row = def?.Level((int)target);
                if (row == null || row.Steps != 1 || row.MinHq > shown.HqLevel || target > def.MaxLevel) return false;
                cost = row.CostEachStep;
            }
            else return false;
            quote = new LocalBuildingQuote { Definition = def, TargetLevel = target, Cost = cost };
            return true;
        }
    }
}
