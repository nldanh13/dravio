using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // A catalogue never estimates occupancy or reserves resources. Placement,
    // review and the server still revalidate the command on their own checkpoint.
    public sealed class LocalBuildCard
    {
        public BuildingDef Definition { get; private set; }
        public LocalBuildingQuote Quote { get; private set; }
        public LocalQuoteBlock Block { get; private set; }
        public SliceSnapshot.BuildingRow[] Existing { get; private set; }
        public int Limit { get; private set; }
        public int RequiredHq { get; private set; }
        public bool Affordable { get; private set; }
        public long Seconds => Definition.Level(1).SecondsEachStep;

        public static LocalBuildCard[] Build(SliceSnapshot read)
        {
            if (read?.ServerReady != true || read.ConfigVersion != 1 || read.CompletedSteps?.Length != 11 ||
                read.HqLevel < 1 || read.Buildings == null || read.Jobs == null || read.Wallet == null ||
                read.Jobs.Any(j => j == null) || read.Wallet.Any(w => w == null) ||
                read.Wallet.Select(w => w.Id).Distinct().Count() != read.Wallet.Length ||
                read.Buildings.Any(b => string.IsNullOrWhiteSpace(b?.Id) || string.IsNullOrWhiteSpace(b.DefinitionId)) ||
                read.Buildings.Select(b => b.Id).Distinct().Count() != read.Buildings.Length)
                return Array.Empty<LocalBuildCard>();

            return BuildingCatalog.P1.All.Where(d => !d.Prebuilt).Select(d =>
            {
                var existing = read.Buildings.Where(b => b.DefinitionId == d.TypeId)
                    .OrderBy(b => b.Id, StringComparer.Ordinal).ToArray();
                var command = LocalP1Command.At(read, LocalP1Action.CreateBuilding);
                command.DefinitionId = d.TypeId;
                LocalBuildingQuote.TryGet(read, command, out var quote, out var block);
                int required = block == LocalQuoteBlock.HqRequired ? d.UnlockHq :
                    block == LocalQuoteBlock.InstanceLimit && existing.Length < d.MaxInstances &&
                    d.SecondInstanceHq > read.HqLevel ? d.SecondInstanceHq : 0;
                return new LocalBuildCard
                {
                    Definition = d, Existing = existing, Limit = BuildingCatalog.MaxAt(d, read.HqLevel),
                    Quote = quote, Block = block, RequiredHq = required,
                    Affordable = LocalConstructionPresentation.CanAfford(read, quote)
                };
            }).OrderBy(c => c.Affordable ? 0 : c.Quote != null ? 1 : c.Existing.Length > 0 ? 2 : 3)
              .ThenBy(c => c.Definition.TypeId, StringComparer.Ordinal).ToArray();
        }
    }
}
