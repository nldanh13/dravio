using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    public enum LocalQuoteBlock { None, InvalidSelection, UnsupportedVersion, UnknownDefinition, Prebuilt,
        HqRequired, InstanceLimit, UnpublishedConstruction, LevelUnavailable }

    // Inspect the next step without creating a new route to the transport.
    // At an HQ gate show the prerequisite, never an actionable price.
    public sealed class LocalUpgradePreview
    {
        public int RequiredHq { get; private set; }
        public long Seconds { get; private set; }
        public LocalBuildingQuote Quote { get; private set; }
        public string[] Changes { get; private set; } = Array.Empty<string>();

        public static LocalUpgradePreview Build(SliceSnapshot shown, LocalP1Command command, Lang lang)
        {
            if (command?.Action != LocalP1Action.UpgradeBuilding || shown?.ConfigVersion != 1 ||
                string.IsNullOrEmpty(command.TargetId) || command.Check(shown, true) != LocalP1Block.None)
                return null;
            var row = shown.Buildings.First(b => b.Id == command.TargetId);
            if (string.IsNullOrEmpty(row.DefinitionId)) return null;
            var def = BuildingCatalog.P1.Get(row.DefinitionId);
            if (def == null || row.Level >= def.MaxLevel ||
                (def.TypeId == BuildingCatalog.Hq && row.Level != shown.HqLevel)) return null;
            var next = def.Level((int)row.Level + 1);
            if (next == null || next.Steps != 1 || next.SecondsEachStep < 0) return null;
            if (!LocalBuildingQuote.TryGet(shown, command, out var quote, out var block))
                return block == LocalQuoteBlock.HqRequired ? new LocalUpgradePreview { RequiredHq = next.MinHq } : null;

            var result = new LocalUpgradePreview { Quote = quote, Seconds = next.SecondsEachStep };
            // VS1 publishes production buffers. Do not promise other gameplay
            // effects (for example warehouse protection) from the demo model.
            if (LocalProductionPresentation.Build(shown, row) != null)
            {
                var comparison = new List<CompareRowVM>();
                BuildingPresenter.BuildCompare(comparison, def.Level((int)row.Level), next, lang);
                result.Changes = comparison.Select(r => BuildingPresenter.EffectLine(r, lang)).ToArray();
            }
            return result;
        }
    }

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
            => TryGet(shown, command, out quote, out _);

        public static bool TryGet(SliceSnapshot shown, LocalP1Command command, out LocalBuildingQuote quote, out LocalQuoteBlock block)
        {
            quote = null;
            block = LocalQuoteBlock.InvalidSelection;
            if (shown == null || command == null || command.Check(shown, true) != LocalP1Block.None) return false;
            if (shown.ConfigVersion != 1) { block = LocalQuoteBlock.UnsupportedVersion; return false; }
            BuildingDef def;
            long target;
            IReadOnlyList<(string res, long amount)> cost;
            if (command.Action == LocalP1Action.CreateBuilding)
            {
                // Snapshot jobs do not include the definition of an unfinished
                // new structure. Do not quote a first-instance price while an
                // unseen instance could change that price at admission.
                if (shown.Jobs.Any(j => j.Kind == "build" && !shown.Buildings.Any(b => b.Id == j.TargetId)))
                { block = LocalQuoteBlock.UnpublishedConstruction; return false; }
                def = BuildingCatalog.P1.Get(command.DefinitionId);
                if (def == null) { block = LocalQuoteBlock.UnknownDefinition; return false; }
                if (def.Prebuilt) { block = LocalQuoteBlock.Prebuilt; return false; }
                if (def.UnlockHq > shown.HqLevel) { block = LocalQuoteBlock.HqRequired; return false; }
                int count = shown.Buildings.Count(b => b.DefinitionId == def.TypeId);
                if (count >= BuildingCatalog.MaxAt(def, shown.HqLevel)) { block = LocalQuoteBlock.InstanceLimit; return false; }
                target = 1;
                var row = def.Level(1);
                if (row == null || row.Steps != 1) { block = LocalQuoteBlock.LevelUnavailable; return false; }
                cost = count == 0 && def.FirstBuildFree ? Array.Empty<(string, long)>() :
                    count == 1 && def.SecondInstanceHq > 0 ? def.SecondInstanceCost : row.CostEachStep;
            }
            else if (command.Action == LocalP1Action.UpgradeBuilding)
            {
                var building = shown.Buildings.Single(b => b.Id == command.TargetId);
                def = BuildingCatalog.P1.Get(building.DefinitionId);
                if (def == null) { block = LocalQuoteBlock.UnknownDefinition; return false; }
                target = building.Level + 1;
                var row = def.Level((int)target);
                if (row == null || row.Steps != 1 || target > def.MaxLevel) { block = LocalQuoteBlock.LevelUnavailable; return false; }
                if (row.MinHq > shown.HqLevel) { block = LocalQuoteBlock.HqRequired; return false; }
                cost = row.CostEachStep;
            }
            else return false;
            quote = new LocalBuildingQuote { Definition = def, TargetLevel = target, Cost = cost };
            block = LocalQuoteBlock.None;
            return true;
        }
    }
}
