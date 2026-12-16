using System;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // SQL settle_producer and the starter farm both use the release building_levels
    // capacity and base rate. Only the server publishes the amount actually stored.
    public sealed class LocalProductionPresentation
    {
        public long Amount { get; }
        public long Capacity { get; }
        public long BasePerHour { get; }
        public bool Full => Amount == Capacity;
        public float Fill01 => Amount / (float)Capacity;

        LocalProductionPresentation(long amount, BuildingLevelDef level)
        {
            Amount = amount;
            Capacity = level.Capacity;
            BasePerHour = (long)level.RatePerHour;
        }

        // The caller can still show the reported amount without a meter or
        // rate when the current level isn't in the audited client subset.
        public static LocalProductionPresentation Build(SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
        {
            if (snapshot == null || !snapshot.ServerReady || snapshot.ConfigVersion != 1 ||
                snapshot.CompletedSteps?.Length != 11 || snapshot.Buildings == null ||
                string.IsNullOrWhiteSpace(row?.Id) || Array.IndexOf(snapshot.Buildings, row) < 0 ||
                !LocalConstructionPresentation.IsProducer(snapshot, row)) return null;

            var definition = BuildingCatalog.P1.Get(row.DefinitionId);
            if (row.Level < 1 || row.Level > definition.MaxLevel) return null;
            var level = definition.Level((int)row.Level);
            if (level == null || level.Level != row.Level || level.Capacity <= 0 || row.BufferAmount > level.Capacity ||
                level.RatePerHour <= 0 || level.RatePerHour > int.MaxValue || level.RatePerHour % 1 != 0) return null;
            return new LocalProductionPresentation(row.BufferAmount, level);
        }
    }
}
