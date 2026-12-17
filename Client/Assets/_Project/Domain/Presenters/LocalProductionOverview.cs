using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // Facts for the island's producer picker. D06.41 and D11.47 exclude
    // forecasts and automatic recommendations. The VS1 read exposes whole
    // stored units, but no production clock, assignment or dragon modifier.
    public sealed class LocalProductionOverview
    {
        public SliceSnapshot.BuildingRow Row { get; }
        public LocalProductionPresentation Production { get; }
        public long Room => Production.Capacity - Production.Amount;
        public bool HasStoredUnits => Production.Amount > 0;
        public bool Upgrading { get; }

        LocalProductionOverview(SliceSnapshot.BuildingRow row, LocalProductionPresentation production, bool upgrading)
        {
            Row = row;
            Production = production;
            Upgrading = upgrading;
        }

        public static LocalProductionOverview[] Build(SliceSnapshot snapshot, string resource = null)
        {
            if (snapshot?.Buildings == null || snapshot.Jobs == null || snapshot.Wallet == null ||
                snapshot.Wallet.Any(w => w == null) || snapshot.Jobs.Any(j => j == null))
                return Array.Empty<LocalProductionOverview>();

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var choices = new List<LocalProductionOverview>();
            foreach (var row in snapshot.Buildings)
            {
                if (row == null || string.IsNullOrWhiteSpace(row.Id) || !seen.Add(row.Id))
                    return Array.Empty<LocalProductionOverview>();
                if (resource != null && row.BufferResource != resource) continue;
                var production = LocalProductionPresentation.Build(snapshot, row);
                if (production == null) continue;

                // An upgrade keeps the current level and buffer until the
                // server publishes the change, even after the displayed timer.
                bool upgrading = snapshot.Jobs.Any(j => j.Kind == "build" && j.TargetId == row.Id &&
                    (j.State == "started" || j.State == "ready"));
                choices.Add(new LocalProductionOverview(row, production, upgrading));
            }
            return choices.OrderByDescending(c => (decimal)c.Production.Amount / c.Production.Capacity)
                .ThenBy(c => c.Row.Id, StringComparer.Ordinal).ToArray();
        }
    }
}
