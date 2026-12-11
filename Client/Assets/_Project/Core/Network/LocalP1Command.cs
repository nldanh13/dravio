using System;
using System.Linq;

namespace Dravio.Core.Network
{
    // Explicit disposable Editor capability. This is not a general endpoint
    // dispatcher and is never implemented by the Android transport.
    public enum LocalP1Action { CollectBuilding, CreateBuilding, UpgradeBuilding, ClaimQuest }
    public enum LocalP1Block { None, Unavailable, NeedTutorial, NotReady, StaleCheckpoint, MissingTarget, InvalidInput, NotClaimable, BusyTarget }

    [Serializable]
    public sealed class LocalP1Command
    {
        public LocalP1Action Action;
        public string Uid, TargetId, DefinitionId, PeriodId;
        public long Epoch, ConfigVersion, Revision, AsOfMilliseconds;
        public int X, Y, Rotation;
        public LocalP1Command Copy() => (LocalP1Command)MemberwiseClone();

        public string Endpoint => Action switch
        {
            LocalP1Action.CollectBuilding => "building.collect",
            LocalP1Action.CreateBuilding => "building.create",
            LocalP1Action.UpgradeBuilding => "building.upgrade",
            LocalP1Action.ClaimQuest => "quest.claim",
            _ => null
        };
        public string ActionId => Action switch
        {
            LocalP1Action.CollectBuilding => "UI_building_collect",
            LocalP1Action.CreateBuilding => "UI_building_build",
            LocalP1Action.UpgradeBuilding => "UI_building_upgrade",
            LocalP1Action.ClaimQuest => "UI_quest_claim",
            _ => null
        };

        public static LocalP1Command At(SliceSnapshot shown, LocalP1Action action, string targetId = null)
        {
            if (shown == null) throw new ArgumentNullException(nameof(shown));
            return new LocalP1Command { Action = action, Uid = shown.Uid, Epoch = shown.Epoch,
                ConfigVersion = shown.ConfigVersion, Revision = shown.Revision, AsOfMilliseconds = shown.AsOfMilliseconds,
                TargetId = targetId };
        }

        // Only validates facts actually present in the checkpoint and the wire
        // shape. Server rules decide costs, free builders, footprint, HQ and gates.
        public LocalP1Block Check(SliceSnapshot current, bool canWrite)
        {
            if (Endpoint == null) return LocalP1Block.InvalidInput;
            if (current == null || !current.ServerReady || !canWrite) return LocalP1Block.NotReady;
            if (current.CompletedSteps?.Length != 11) return LocalP1Block.NeedTutorial;
            if (Uid != current.Uid || Epoch != current.Epoch || ConfigVersion != current.ConfigVersion ||
                Revision != current.Revision || AsOfMilliseconds != current.AsOfMilliseconds)
                return LocalP1Block.StaleCheckpoint;
            if (Action == LocalP1Action.CreateBuilding)
                return !string.IsNullOrWhiteSpace(DefinitionId) && DefinitionId.Length <= 128 &&
                    X >= -32 && X <= 31 && Y >= -32 && Y <= 31 &&
                    (Rotation == 0 || Rotation == 90 || Rotation == 180 || Rotation == 270)
                    ? LocalP1Block.None : LocalP1Block.InvalidInput;
            if (Action == LocalP1Action.ClaimQuest)
            {
                var q = current.Quests?.FirstOrDefault(x => x.Id == TargetId && x.PeriodId == PeriodId);
                if (q == null) return LocalP1Block.MissingTarget;
                return q.Claimable && !q.Claimed ? LocalP1Block.None : LocalP1Block.NotClaimable;
            }
            var b = current.Buildings?.FirstOrDefault(x => x.Id == TargetId);
            if (b == null) return LocalP1Block.MissingTarget;
            if (Action == LocalP1Action.CollectBuilding)
                return b.BufferResource != null ? LocalP1Block.None : LocalP1Block.InvalidInput;
            if (b.Level < 1 || b.Level >= 25) return LocalP1Block.InvalidInput;
            if (current.Jobs?.Any(j => j.TargetId == b.Id && (j.State == "started" || j.State == "ready")) == true)
                return LocalP1Block.BusyTarget;
            return LocalP1Block.None;
        }
    }

    [Serializable]
    public sealed class LocalActionReceipt
    {
        public string RequestId, Endpoint, ErrorCode;
        public long Revision;
        public bool Committed;
        public LocalActionReceipt Copy() => (LocalActionReceipt)MemberwiseClone();
    }
}
