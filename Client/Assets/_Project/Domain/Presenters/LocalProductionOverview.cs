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

    // Schedule a read for the first whole unit after an empty store. Neither
    // this timer nor a dragon arriving can create stock on the client.
    public sealed class LocalStockRefresh
    {
        string _uid;
        long _epoch, _config, _revision, _asOf, _sample, _due;

        public bool TakeDue(SliceSnapshot read, long sample, long sampledAt, long now)
        {
            if (read == null || !read.ServerReady || read.CompletedSteps?.Length != 11 ||
                sample <= 0 || sampledAt <= 0 || sampledAt < read.AsOfMilliseconds ||
                now < sampledAt || now > ReadPresentationClock.MaxUnixMilliseconds) return false;

            if (_uid != read.Uid || _epoch != read.Epoch || _config != read.ConfigVersion ||
                _revision != read.Revision || _asOf != read.AsOfMilliseconds || _sample != sample)
            {
                _uid = read.Uid;
                _epoch = read.Epoch;
                _config = read.ConfigVersion;
                _revision = read.Revision;
                _asOf = read.AsOfMilliseconds;
                _sample = sample;
                _due = 0;
                foreach (var site in LocalProductionOverview.Build(read))
                {
                    if (site.HasStoredUnits || site.Upgrading) continue;
                    long rate = site.Production.BasePerHour;
                    // Coalesce empty producers. Bound reads for high rates on
                    // upgraded sites, independent of the rendered frame rate.
                    long deadline = sampledAt + Math.Max(10000L, (3600000L + rate - 1) / rate);
                    if (_due == 0 || deadline < _due) _due = deadline;
                }
            }
            if (_due == 0 || now < _due) return false;
            _due = 0;
            return true;
        }
    }
}
