using System;
using System.Linq;

namespace WingsToLight.Core.Network
{
    // Explicit disposable Editor capability. This is not a general endpoint
    // dispatcher and is never implemented by the Android transport.
    public enum LocalP1Action { CollectBuilding, CreateBuilding, UpgradeBuilding, ClaimQuest, FeedDragon, CollectAll,
        HatchPreview, HatchStart, HatchClaim }
    public enum LocalP1Block { None, Unavailable, NeedTutorial, NotReady, StaleCheckpoint, MissingTarget, InvalidInput, NotClaimable, BusyTarget,
        InvalidFoodQuantity, FoodUnavailable, InsufficientFood, DragonBusy }

    [Serializable]
    public sealed class LocalP1Command
    {
        public LocalP1Action Action;
        public string Uid, TargetId, DefinitionId, PeriodId;
        public string PreviewId = "", SlotId = "";
        public long Epoch, ConfigVersion, Revision, AsOfMilliseconds;
        public long FoodQuantity;
        public int X, Y, Rotation;
        public LocalP1Command Copy() => (LocalP1Command)MemberwiseClone();
        public bool IsHatch => Action == LocalP1Action.HatchPreview || Action == LocalP1Action.HatchStart ||
            Action == LocalP1Action.HatchClaim;

        public string Endpoint => Action switch
        {
            LocalP1Action.CollectBuilding => "building.collect",
            LocalP1Action.CollectAll => "building.collect_all",
            LocalP1Action.CreateBuilding => "building.create",
            LocalP1Action.UpgradeBuilding => "building.upgrade",
            LocalP1Action.ClaimQuest => "quest.claim",
            LocalP1Action.FeedDragon => "dragon.feed",
            LocalP1Action.HatchPreview => "egg.hatch_preview",
            LocalP1Action.HatchStart => "egg.hatch_start",
            LocalP1Action.HatchClaim => "egg.hatch_claim",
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
            LocalP1Action.HatchPreview => "UI_hatch_preview",
            LocalP1Action.HatchStart => "UI_hatch_start",
            LocalP1Action.HatchClaim => "UI_hatch_claim",
            _ => null
        };

        public static LocalP1Command At(SliceSnapshot shown, LocalP1Action action, string targetId = null)
        {
            if (shown == null) throw new ArgumentNullException(nameof(shown));
            return new LocalP1Command { Action = action, Uid = shown.Uid, Epoch = shown.Epoch,
                ConfigVersion = shown.ConfigVersion, Revision = shown.Revision, AsOfMilliseconds = shown.AsOfMilliseconds,
                TargetId = targetId };
        }

        // Some JSON readers turn a null resource into "". A genuine producer may
        // have a zero buffer here and accrue more before the server collects.
        public static bool HasProductionBuffer(SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
            => !string.IsNullOrWhiteSpace(row?.BufferResource) &&
                row.BufferAmount >= 0 && row.BufferAmount <= SessionBarrier.MaxWireInteger &&
                snapshot?.Wallet?.Any(w => w.Id == row.BufferResource) == true;

        // Only validates facts actually present in the checkpoint and the wire
        // shape. Server rules decide costs, free builders, footprint, HQ and gates.
#nullable enable annotations
        public LocalP1Block Check(SliceSnapshot current, bool canWrite, LocalHatchPreview? preview = null,
            long serverTimeMilliseconds = 0)
#nullable restore annotations
        {
            if (Endpoint == null) return LocalP1Block.InvalidInput;
            if (current == null || !current.ServerReady || !canWrite) return LocalP1Block.NotReady;
            if (current.CompletedSteps?.Length != 11) return LocalP1Block.NeedTutorial;
            if (Uid != current.Uid || Epoch != current.Epoch || ConfigVersion != current.ConfigVersion ||
                Revision != current.Revision || AsOfMilliseconds != current.AsOfMilliseconds)
                return LocalP1Block.StaleCheckpoint;
            if (Action != LocalP1Action.HatchStart && (!string.IsNullOrEmpty(PreviewId) || !string.IsNullOrEmpty(SlotId)))
                return LocalP1Block.InvalidInput;
            if (IsHatch)
            {
                if (current.ConfigVersion != 1 || serverTimeMilliseconds <= 0 ||
                    serverTimeMilliseconds < current.AsOfMilliseconds) return LocalP1Block.NotReady;
                if (string.IsNullOrWhiteSpace(TargetId) || !string.IsNullOrEmpty(DefinitionId) ||
                    !string.IsNullOrEmpty(PeriodId) || X != 0 || Y != 0 || Rotation != 0 || FoodQuantity != 0)
                    return LocalP1Block.InvalidInput;
                if (Action == LocalP1Action.HatchClaim)
                {
                    var job = current.Jobs?.FirstOrDefault(j => j.Id == TargetId && LocalHatchPreview.IsHatchJob(current, j));
                    if (job == null) return LocalP1Block.MissingTarget;
                    return serverTimeMilliseconds >= job.EndAtMilliseconds ? LocalP1Block.None : LocalP1Block.NotReady;
                }
                if (current.Eggs?.Any(e => e.Id == TargetId) != true ||
                    current.TutorialState?.StarterEggId == TargetId) return LocalP1Block.MissingTarget;
                if (Action == LocalP1Action.HatchPreview) return LocalP1Block.None;
                return preview != null && preview.Eligible && preview.Matches(current, serverTimeMilliseconds) &&
                    preview.EggId == TargetId && preview.PreviewId == PreviewId && preview.SlotIds.Contains(SlotId)
                    ? LocalP1Block.None : LocalP1Block.NotClaimable;
            }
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
        public LocalHatchResult? Hatch;
        public LocalBuildConfirmation? Build;
#nullable restore annotations
        public LocalActionReceipt Copy()
        {
            var copy = (LocalActionReceipt)MemberwiseClone();
            copy.Feed = Feed?.Copy();
            copy.Hatch = Hatch?.Copy();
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
            (Committed && Endpoint == "dragon.feed" ? Feed != null && Feed.IsValid() : Feed == null) &&
            (Committed && SessionBarrier.IsHatchMutation(Endpoint) ?
                Hatch != null && Hatch.Matches(s, Endpoint, Revision) : Hatch == null);
    }

    // Preview data is transient. It can only authorize the displayed egg and
    // a server-offered slot in the same verified session and read.
    [Serializable]
    public sealed class LocalHatchPreview
    {
        public string Uid = "", EggId = "", PreviewId = "";
#nullable enable annotations
        public string? ErrorCode;
#nullable restore annotations
        public long Epoch, Revision, ConfigVersion, AsOfMilliseconds;
        public bool Eligible;
        public long ServerTimeMilliseconds, ExpiresAtMilliseconds, DurationSeconds;
        public long Active, ActiveCap, Owned, OwnedCap, PendingHatch;
        public string[] SlotIds = Array.Empty<string>(), Requirements = Array.Empty<string>();
        public LocalHatchPreview Copy()
        {
            var c = (LocalHatchPreview)MemberwiseClone();
            c.SlotIds = (string[])SlotIds.Clone();
            c.Requirements = (string[])Requirements.Clone();
            return c;
        }

        public static bool IsHatchJob(SliceSnapshot s, SliceSnapshot.JobRow job) =>
            s != null && job?.Kind == "hatch" && !string.IsNullOrWhiteSpace(job.Id) && job.Id != s.TutorialState?.StarterHatchJobId &&
            !string.IsNullOrWhiteSpace(job.TargetId) && job.TargetId != s.TutorialState?.StarterEggId &&
            (job.State == "started" || job.State == "ready") && job.HasEndAt && job.EndAtMilliseconds > 0;

        public bool Matches(SliceSnapshot s, long readTime)
        {
            if (s == null || s.ActiveDragons == null || s.Jobs == null || s.CompletedSteps?.Length != 11 ||
                s.Uid != Uid || s.Epoch != Epoch || s.ConfigVersion != ConfigVersion ||
                s.Revision != Revision || s.AsOfMilliseconds != AsOfMilliseconds ||
                ServerTimeMilliseconds < readTime || readTime <= 0 || s.Eggs?.Any(e => e.Id == EggId) != true ||
                s.TutorialState?.StarterEggId == EggId || SlotIds == null || Requirements == null) return false;
            if (!string.IsNullOrEmpty(ErrorCode))
                return !Eligible && (ErrorCode == "FEATURE_LOCKED" || ErrorCode == "NOT_OWNED");
            return !string.IsNullOrWhiteSpace(PreviewId) && ExpiresAtMilliseconds > ServerTimeMilliseconds &&
                DurationSeconds >= 0 && Active == s.ActiveDragons.Length && Owned == s.OwnedCount &&
                ActiveCap > 0 && OwnedCap > 0 && PendingHatch == s.Jobs.Count(j => IsHatchJob(s, j)) &&
                SlotIds.Length <= 3 && SlotIds.All(id => !string.IsNullOrWhiteSpace(id)) &&
                SlotIds.Distinct().Count() == SlotIds.Length &&
                (!Eligible || (Requirements.Length == 0 && SlotIds.Length > 0 && PendingHatch == 0 && Owned < OwnedCap));
        }
    }

    // A hatch receipt confirms a transition. It never creates a job or a
    // dragon locally. A preserved newborn isn't in the active roster read.
    [Serializable]
    public sealed class LocalHatchResult
    {
        public string JobId = "", EggId = "", DragonId = "", SpeciesId = "", Destination = "";
        public long ReadyAtMilliseconds, Active, Owned, PendingHatch;
        public LocalHatchResult Copy() => (LocalHatchResult)MemberwiseClone();
        internal bool Matches(SliceSnapshot s, string endpoint, long revision)
        {
            if (s.Jobs == null || s.ActiveDragons == null || s.CompletedSteps?.Length != 11 || string.IsNullOrWhiteSpace(JobId) ||
                JobId == s.TutorialState?.StarterHatchJobId) return false;
            if (endpoint == "egg.hatch_start")
                return s.Jobs.Any(j => LocalHatchPreview.IsHatchJob(s, j) && j.Id == JobId && j.TargetId == EggId &&
                    j.EndAtMilliseconds == ReadyAtMilliseconds);
            if (string.IsNullOrWhiteSpace(DragonId) || string.IsNullOrWhiteSpace(SpeciesId) ||
                s.Jobs.Any(j => j.Id == JobId) || DragonId == s.TutorialState?.StarterDragonId) return false;
            if (revision == s.Revision && (Owned != s.OwnedCount || Active != s.ActiveDragons.Length ||
                PendingHatch != s.Jobs.Count(j => LocalHatchPreview.IsHatchJob(s, j)))) return false;
            return Destination == "active" ? s.ActiveDragons.Any(d => d.Id == DragonId && d.SpeciesId == SpeciesId) :
                Destination == "preserved" && s.PreservedCount > 0 && !s.ActiveDragons.Any(d => d.Id == DragonId);
        }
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
