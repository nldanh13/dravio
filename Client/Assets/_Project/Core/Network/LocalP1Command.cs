using System;
using System.Linq;

namespace Dravio.Core.Network
{
    // Explicit disposable Editor capability. This is not a general endpoint
    // dispatcher and is never implemented by the Android transport.
    public enum LocalP1Action { CollectBuilding, CreateBuilding, UpgradeBuilding, ClaimQuest, FeedDragon, CollectAll }
    public enum LocalP1Block { None, Unavailable, NeedTutorial, NotReady, StaleCheckpoint, MissingTarget, InvalidInput, NotClaimable, BusyTarget,
        InvalidFoodQuantity, FoodUnavailable, InsufficientFood, DragonBusy }

    [Serializable]
    public sealed class LocalP1Command
    {
        public LocalP1Action Action;
        public string Uid, TargetId, DefinitionId, PeriodId;
        public long Epoch, ConfigVersion, Revision, AsOfMilliseconds;
        public long FoodQuantity;
        public int X, Y, Rotation;
        public LocalP1Command Copy() => (LocalP1Command)MemberwiseClone();

        public string Endpoint => Action switch
        {
            LocalP1Action.CollectBuilding => "building.collect",
            LocalP1Action.CollectAll => "building.collect_all",
            LocalP1Action.CreateBuilding => "building.create",
            LocalP1Action.UpgradeBuilding => "building.upgrade",
            LocalP1Action.ClaimQuest => "quest.claim",
            LocalP1Action.FeedDragon => "dragon.feed",
            _ => null
        };
        public string ActionId => Action switch
        {
            LocalP1Action.CollectBuilding => "UI_building_collect",
            LocalP1Action.CollectAll => "UI_island_harvest_all",
            LocalP1Action.CreateBuilding => "UI_building_build",
            LocalP1Action.UpgradeBuilding => "UI_building_upgrade",
            LocalP1Action.ClaimQuest => "UI_quest_claim",
            LocalP1Action.FeedDragon => "UI_dragon_profile_feed",
            _ => null
        };

        public static LocalP1Command At(SliceSnapshot shown, LocalP1Action action, string targetId = null)
        {
            if (shown == null) throw new ArgumentNullException(nameof(shown));
            return new LocalP1Command { Action = action, Uid = shown.Uid, Epoch = shown.Epoch,
                ConfigVersion = shown.ConfigVersion, Revision = shown.Revision, AsOfMilliseconds = shown.AsOfMilliseconds,
                TargetId = targetId };
        }

        // Unity can deserialize a null resource as "". A genuine producer may
        // have a zero buffer here and accrue more before the server collects.
        public static bool HasProductionBuffer(SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
            => !string.IsNullOrWhiteSpace(row?.BufferResource) &&
                row.BufferAmount >= 0 && row.BufferAmount <= SessionBarrier.MaxWireInteger &&
                snapshot?.Wallet?.Any(w => w.Id == row.BufferResource) == true;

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
            if (Action == LocalP1Action.CollectAll)
            {
                // The user selects a verified read, never a target list or payout.
                if (current.ConfigVersion != 1) return LocalP1Block.Unavailable;
                if (!string.IsNullOrEmpty(TargetId) || !string.IsNullOrEmpty(DefinitionId) ||
                    !string.IsNullOrEmpty(PeriodId) || X != 0 || Y != 0 || Rotation != 0 || FoodQuantity != 0)
                    return LocalP1Block.InvalidInput;
                return current.Buildings?.Any(row => HasProductionBuffer(current, row) && row.BufferAmount > 0) == true
                    ? LocalP1Block.None : LocalP1Block.MissingTarget;
            }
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
            if (Action == LocalP1Action.FeedDragon)
            {
                if (FoodQuantity < 1 || FoodQuantity > SessionBarrier.MaxWireInteger) return LocalP1Block.InvalidFoodQuantity;
                var dragon = current.ActiveDragons?.FirstOrDefault(d => d.Id == TargetId);
                if (dragon == null) return LocalP1Block.MissingTarget;
                if (dragon.Activity != "idle") return LocalP1Block.DragonBusy;
                var food = current.Wallet?.FirstOrDefault(w => w.Id == "food");
                if (food == null || food.Amount < 0 || food.Amount > SessionBarrier.MaxWireInteger ||
                    food.Reserved < 0 || food.Reserved > food.Amount) return LocalP1Block.FoodUnavailable;
                return food.Amount - food.Reserved >= FoodQuantity ? LocalP1Block.None : LocalP1Block.InsufficientFood;
            }
            var b = current.Buildings?.FirstOrDefault(x => x.Id == TargetId);
            if (b == null) return LocalP1Block.MissingTarget;
            if (Action == LocalP1Action.CollectBuilding)
                return HasProductionBuffer(current, b) ? LocalP1Block.None : LocalP1Block.InvalidInput;
            if (b.Level < 1 || b.Level >= 25) return LocalP1Block.InvalidInput;
            if (current.Jobs?.Any(j => j.TargetId == b.Id && (j.State == "started" || j.State == "ready")) == true)
                return LocalP1Block.BusyTarget;
            return LocalP1Block.None;
        }
    }

    [Serializable]
    public sealed class LocalActionReceipt
    {
        public string Uid, RequestId, Endpoint, ErrorCode;
        public long Epoch, ConfigVersion, Revision;
        public bool Committed;
        public LocalFeedResult Feed;
#nullable enable annotations
        public LocalBuildConfirmation? Build;
#nullable restore annotations
        public LocalActionReceipt Copy()
        {
            var copy = (LocalActionReceipt)MemberwiseClone();
            copy.Feed = Feed?.Copy();
            copy.Build = Build?.Copy();
            return copy;
        }

        // A verified takeover may reconcile the same account's old terminal
        // receipt. Another UID/configuration or an older epoch may never see it.
        public bool Matches(SliceSnapshot s) => s != null && Uid == s.Uid && Epoch >= 1 && Epoch <= s.Epoch &&
            ConfigVersion == s.ConfigVersion && Revision >= 0 && Revision <= s.Revision &&
            Guid.TryParseExact(RequestId, "D", out var id) && id != Guid.Empty && id.ToString("D") == RequestId &&
            (SessionBarrier.IsTutorialEndpoint(Endpoint) || SessionBarrier.IsLocalP1Endpoint(Endpoint) || Endpoint == "battle.resolve") &&
            (Committed ? ErrorCode == null : !string.IsNullOrWhiteSpace(ErrorCode)) &&
            (Committed && Endpoint == "dragon.feed" ? Feed != null && Feed.IsValid() : Feed == null);
    }

    // Times on a committed build receipt. ConfirmedAt is the receipt timestamp,
    // not the job start. Neither value may be used as a game clock.
    [Serializable]
    public sealed class LocalBuildConfirmation
    {
        public string JobId = "", BuildingId = "", CreatedDefinition = "";
        public long ConfirmedAt, DueAt;
        public LocalBuildConfirmation Copy() => (LocalBuildConfirmation)MemberwiseClone();
    }

    // One confirmed event, never current XP, a prediction, or state to apply.
    [Serializable]
    public sealed class LocalFeedResult
    {
        public string DragonId;
        public long ConsumedFood, XpGranted;
        public int SatietyBeforeMilli, SatietyAfterMilli;
        public LocalFeedResult Copy() => (LocalFeedResult)MemberwiseClone();
        public bool IsValid() => !string.IsNullOrWhiteSpace(DragonId) && DragonId.Length <= 128 &&
            ConsumedFood >= 0 && ConsumedFood <= SessionBarrier.MaxWireInteger &&
            XpGranted == ConsumedFood &&
            SatietyBeforeMilli >= 0 && SatietyBeforeMilli <= 100000 &&
            SatietyAfterMilli >= SatietyBeforeMilli && SatietyAfterMilli <= 100000;
    }
}
