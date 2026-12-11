using Dravio.Core.Network;

namespace Dravio.LocalEditorBridge
{
    // A synchronized read can still be storage-blocked while deleting a known
    // terminal command. Keep presentation receipts until the same frame is
    // actually writable, and consume them only after serialization succeeds.
    public sealed class EditorReceiptOutbox
    {
        RewardReceipt? reward;
        LocalActionReceipt? action;
        public void RecordReward(RewardReceipt value) => reward = value.Copy();
        public void RecordAction(LocalActionReceipt value) => action = value.Copy();

        public string Export(LocalTransportFrame frame)
        {
            bool ready = frame.HasSnapshot && frame.Snapshot?.ServerReady == true && frame.CanStart &&
                !frame.Pending && !frame.StorageBlocked && !frame.TakeoverRequired && !frame.CanRecoverTakeover;
            var visibleReward = ready && reward != null && frame.Snapshot!.Revision >= reward.Revision ? reward : null;
            var visibleAction = ready && action != null && frame.Snapshot!.Revision >= action.Revision ? action : null;
            frame.Rewards = visibleReward;
            frame.ActionReceipt = visibleAction;
            string raw = EditorSnapshotMapper.Serialize(frame);
            if (visibleReward != null) reward = null;
            if (visibleAction != null) action = null;
            return raw;
        }
    }
}
