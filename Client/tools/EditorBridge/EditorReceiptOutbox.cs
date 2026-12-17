using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;

namespace Dravio.LocalEditorBridge
{
    // A synchronized read can still be storage-blocked while deleting a known
    // terminal command. Keep presentation receipts until the same frame is
    // actually writable, and consume them only after serialization succeeds.
    public sealed class EditorReceiptOutbox
    {
        RewardReceipt? reward;
        LocalActionReceipt? rewardOwner;
        LocalActionReceipt? action;
        readonly HashSet<string> deliveredActions = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> deliveredRewards = new HashSet<string>(StringComparer.Ordinal);
        static string Identity(LocalActionReceipt owner) => owner.Uid + ":" + owner.RequestId;
        public void RecordReward(RewardReceipt value, LocalActionReceipt owner)
        {
            if (owner == null || !owner.Committed || value.RequestId != owner.RequestId ||
                value.Endpoint != owner.Endpoint || value.Revision != owner.Revision)
                throw new ArgumentException("Reward ownership must match its terminal action");
            if (deliveredRewards.Contains(Identity(owner))) return;
            reward = value.Copy(); rewardOwner = owner.Copy();
        }
        public void RecordAction(LocalActionReceipt value)
        {
            if (!deliveredActions.Contains(Identity(value))) action = value.Copy();
        }

        public string Export(LocalTransportFrame frame)
        {
            bool ready = frame.HasSnapshot && frame.Snapshot?.ServerReady == true && frame.CanStart &&
                !frame.Pending && !frame.StorageBlocked && !frame.TakeoverRequired && !frame.CanRecoverTakeover;
            var visibleReward = ready && reward != null && rewardOwner?.Matches(frame.Snapshot) == true ? reward : null;
            var visibleAction = ready && action?.Matches(frame.Snapshot) == true ? action : null;
            // A producer can finish construction during settlement. Release the
            // bulk event only after all its sources exist in the verified read.
            if (visibleReward?.Endpoint == "building.collect_all" &&
                (!frame.SupportsCollectAll || visibleAction?.RequestId != visibleReward.RequestId ||
                 !visibleReward.Entries.All(e => frame.Snapshot.Buildings.Any(b =>
                     b.Id == e.BuildingId && b.BufferResource == e.Id))))
            {
                if (visibleAction?.RequestId == visibleReward.RequestId) visibleAction = null;
                visibleReward = null;
            }
            frame.Rewards = visibleReward;
            frame.ActionReceipt = visibleAction;
            string raw = EditorSnapshotMapper.Serialize(frame);
            if (visibleReward != null) { deliveredRewards.Add(Identity(rewardOwner!)); reward = null; rewardOwner = null; }
            if (visibleAction != null) { deliveredActions.Add(Identity(visibleAction)); action = null; }
            return raw;
        }
    }
}
