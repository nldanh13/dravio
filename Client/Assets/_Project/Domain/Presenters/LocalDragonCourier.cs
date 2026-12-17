using System.Linq;
using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // A player orders one pickup. Only the island animator signals arrival.
    // Once dispatched, retries and recovery belong to the existing session.
    public sealed class LocalDragonCourier
    {
        enum Phase { Outbound, AwaitingReceipt, Returning, Cancelled }

        readonly LocalP1Command _pickup;
        readonly SliceSnapshot _shown;
        readonly (string Definition, long Level, int X, int Y, int Rotation) _site;
        Phase _phase;

        public string DragonId { get; }
        public string BuildingId => _pickup.TargetId;
        public string Resource { get; }
        public long Amount { get; private set; }
        public bool Outbound => _phase == Phase.Outbound;
        public bool AwaitingReceipt => _phase == Phase.AwaitingReceipt;
        public bool Returning => _phase == Phase.Returning;

        LocalDragonCourier(SliceSnapshot read, string dragonId, SliceSnapshot.BuildingRow row)
        {
            // GameState.Snapshot is detached. Keep this read for the same
            // grant validation as a player tapping the building directly.
            _shown = read;
            _pickup = LocalP1Command.At(read, LocalP1Action.CollectBuilding, row.Id);
            _site = (row.DefinitionId, row.Level, row.X, row.Y, row.Rotation);
            DragonId = dragonId;
            Resource = row.BufferResource;
        }

        public static LocalDragonCourier Begin(SliceSnapshot read, string dragonId, string buildingId)
        {
            var row = LocalDragonVisit.Target(read, dragonId, buildingId, true);
            return row == null ? null : new LocalDragonCourier(read, dragonId, row);
        }

        public bool Matches(SliceSnapshot current)
        {
            var row = LocalDragonVisit.Target(current, DragonId, BuildingId, true);
            return row != null && _pickup.Check(current, true) == LocalP1Block.None &&
                row.BufferResource == Resource && _site == (row.DefinitionId, row.Level, row.X, row.Y, row.Rotation);
        }

        public bool Cancel()
        {
            if (!Outbound) return false;
            _phase = Phase.Cancelled;
            return true;
        }

        public LocalP1Command Dispatch(SliceSnapshot current, bool canWrite = true)
        {
            if (!Outbound) return null;
            if (!canWrite || !Matches(current))
            {
                Cancel();
                return null;
            }
            _phase = Phase.AwaitingReceipt;
            return _pickup.Copy();
        }

        public bool Accept(SliceSnapshot current, LocalActionReceipt action, RewardReceipt reward)
        {
            if (!AwaitingReceipt || !LocalHarvestPresentation.Matches(_pickup, _shown, current, action, reward) ||
                reward.Entries[0].Id != Resource ||
                current.ActiveDragons?.Any(d => d?.Id == DragonId && d.Activity == "idle") != true) return false;
            Amount = reward.Entries[0].Amount;
            _phase = Phase.Returning;
            return true;
        }
    }
}
