using System;
using System.Collections.Generic;
using System.Linq;

namespace Dravio.Core.Network
{
    // Explicit selection, independent of Unity and testable without an Editor.
    public enum EditorLaunchMode { Blocked, Local, Demo }
    public static class EditorLaunchPolicy
    {
        public static EditorLaunchMode Select(string mode, string descriptor)
        {
            // A descriptor always fences off demo, even when invalid or blank.
            if (descriptor != null)
                return string.IsNullOrWhiteSpace(descriptor) || (mode != null && mode != "local")
                    ? EditorLaunchMode.Blocked : EditorLaunchMode.Local;
            return mode == "demo" ? EditorLaunchMode.Demo : EditorLaunchMode.Blocked;
        }
    }

    // Field-only transfer envelope for Unity JsonUtility. Values originate
    // exclusively in the reviewed TutorialReadView; no inferred P1 fields.
    [Serializable]
    public sealed class SliceSnapshot
    {
        public string Uid;
        public long Epoch, ConfigVersion, Revision, AsOfMilliseconds;
        public bool ServerReady;
        public int HqLevel, OwnedCount, PreservedCount;
        public string[] CompletedSteps;
        public WalletRow[] Wallet;
        public BuildingRow[] Buildings;
        public DragonRow[] ActiveDragons;
        public EggRow[] Eggs;
        public JobRow[] Jobs;
        public QuestRow[] Quests;
        public TutorialRow TutorialState;

        [Serializable] public sealed class WalletRow { public string Id; public long Amount, Reserved; internal WalletRow Copy() => (WalletRow)MemberwiseClone(); }
        [Serializable] public sealed class BuildingRow
        {
            public string Id, DefinitionId, BufferResource;
            public long Level, BufferAmount;
            public int X, Y, Rotation;
            internal BuildingRow Copy() => (BuildingRow)MemberwiseClone();
        }
        [Serializable] public sealed class DragonRow
        {
            public string Id, SpeciesId, Age, Activity;
            public long Level;
            public int SatietyMilli, EnergyMilli, HealthMilli;
            public string[] EquippedSkillIds;
            internal DragonRow Copy()
            {
                var c = (DragonRow)MemberwiseClone();
                c.EquippedSkillIds = (string[])EquippedSkillIds.Clone();
                return c;
            }
        }
        [Serializable] public sealed class EggRow { public string Id, SpeciesId; internal EggRow Copy() => (EggRow)MemberwiseClone(); }
        [Serializable] public sealed class JobRow
        {
            public string Id, Kind, State, TargetId;
            public bool HasEndAt;
            public long EndAtMilliseconds;
            internal JobRow Copy() => (JobRow)MemberwiseClone();
        }
        [Serializable] public sealed class QuestRow
        {
            public string Id, PeriodId;
            public long Progress;
            public bool Claimable, Claimed;
            internal QuestRow Copy() => (QuestRow)MemberwiseClone();
        }
        [Serializable] public sealed class TutorialRow
        {
            public bool HasLeader, HasIntroStartedAt;
            public string LeaderTemplate, LeaderName, StarterEggId, StarterHatchJobId, StarterDragonId, StarterFarmId;
            public long IntroStartedAtMilliseconds;
            internal TutorialRow Copy() => (TutorialRow)MemberwiseClone();
        }

        internal SliceSnapshot Copy()
        {
            var c = (SliceSnapshot)MemberwiseClone();
            c.CompletedSteps = (string[])CompletedSteps.Clone();
            c.Wallet = Wallet.Select(x => x.Copy()).ToArray();
            c.Buildings = Buildings.Select(x => x.Copy()).ToArray();
            c.ActiveDragons = ActiveDragons.Select(x => x.Copy()).ToArray();
            c.Eggs = Eggs.Select(x => x.Copy()).ToArray();
            c.Jobs = Jobs.Select(x => x.Copy()).ToArray();
            c.Quests = Quests.Select(x => x.Copy()).ToArray();
            c.TutorialState = TutorialState.Copy();
            return c;
        }
    }

    // Presentation-only projection of a validated committed receipt.
    // Never applied to Wallet. The next verified checkpoint owns all balances.
    [Serializable]
    public sealed class RewardReceipt
    {
        public string RequestId, Endpoint;
        public long Revision;
        public Entry[] Entries;
        [Serializable] public sealed class Entry
        {
            public string Kind, Id;
            public long Amount;
            public string BuildingId = ""; // Source on a collection receipt, never a wallet key.
        }
        // Domain transport must copy the verified receipt across the Core asmdef boundary.
        // Copy the entries too; callers cannot alias the transport's grant array.
        public RewardReceipt Copy() => new RewardReceipt
        {
            RequestId = RequestId, Endpoint = Endpoint, Revision = Revision,
            Entries = Entries.Select(e => new Entry { Kind = e.Kind, Id = e.Id, Amount = e.Amount, BuildingId = e.BuildingId }).ToArray()
        };
    }

    [Serializable]
    public sealed class LocalTransportFrame
    {
        public SliceSnapshot Snapshot;
        public RewardReceipt Rewards;
        public LocalActionReceipt ActionReceipt;
        public bool HasSnapshot, CanStart, Pending, StorageBlocked, TakeoverRequired, CanRecoverTakeover;
        // Absent on older disposable servers, regardless of protocol_version.
        public bool SupportsCollectAll;
        public bool SupportsHatch;
#nullable enable annotations
        public LocalHatchPreview? HatchPreview;
#nullable restore annotations
        // Optional presentation clock from an accepted read envelope, not snapshot.as_of.
        // Sample changes only after another verified read in this bridge instance.
        public bool HasServerTime;
        public long ServerTimeMilliseconds, ServerTimeSample;
        public LocalConnectionReason ConnectionReason;
        // Human-readable redacted diagnostic; never parsed to determine authority.
        public string Status;
        // Disposable Editor PvE only. Projection of the bridge's battle flow
        // and the last verified battle receipt; never a client prediction.
        public bool HasBattle;
        public LocalBattleFrame Battle;
    }

    [Serializable]
    public sealed class LocalBattleFrame
    {
        public string Phase, BattleId, Outcome, ErrorCode, Reason, StageId;
        public bool Pending, CanStart;
        public long RetryRemainingMs, Ticks, ReplayBytes;
        // replay_v1 bytes as fetched from the fixture replay read, base64; empty
        // until the player asks for the replay of a committed battle.
        public string ReplayBase64;
        public LocalBattleFrame Copy() => (LocalBattleFrame)MemberwiseClone();
    }

    public enum LocalOperation { Connect, Refresh, Reconnect, NewSession, ConfirmTakeover, RetryPending, CheckStaleSession, LoseFeedReceipt }

    // Absolute, atomic replacement of the *entire* materialized checkpoint.
    // A delta is first reconstructed/validated by ReadCheckpoint, never by
    // receipt arithmetic here. UI callers receive copies, not mutable backing data.
    public sealed class GameState
    {
        SliceSnapshot _snapshot;
        readonly HashSet<string> _presentedReceipts = new HashSet<string>(StringComparer.Ordinal);
        readonly Queue<RewardReceipt> _rewards = new Queue<RewardReceipt>();
        LocalActionReceipt _lastAction;
        public LocalActionReceipt LastAction => _lastAction?.Copy();
        public RewardReceipt TakeReward() => _rewards.Count == 0 ? null : _rewards.Dequeue();
        public SliceSnapshot Snapshot => _snapshot?.Copy();
        public bool CanWrite { get; private set; }
        public bool CanCollectAll { get; private set; }
        public bool CanHatch { get; private set; }
#nullable enable annotations
        LocalHatchPreview? _hatchPreview;
        public LocalHatchPreview? HatchPreview => _hatchPreview?.Copy();
#nullable restore annotations
        public bool Pending { get; private set; }
        public bool StorageBlocked { get; private set; }
        public bool TakeoverRequired { get; private set; }
        public bool CanRecoverTakeover { get; private set; }
        public bool HasServerTime { get; private set; }
        public long ServerTimeMilliseconds { get; private set; }
        public long ServerTimeSample { get; private set; }
        public LocalConnectionReason ConnectionReason { get; private set; }
        public string Status { get; private set; } = "Not connected";
        public bool HasSnapshot => _snapshot != null;
        public int StepCount => _snapshot?.CompletedSteps.Length ?? 0;
        static readonly string[] Endpoints = {
            "region.profile_confirm", "intro.complete_or_skip", "leader.create", "tutorial.find_egg",
            "tutorial.place_egg", "tutorial.hatch_complete", "tutorial.dragon_seen", "tutorial.build_farm",
            "building.collect", "tutorial.feed", "tutorial.complete"
        };
        public string NextEndpoint => _snapshot != null && StepCount < Endpoints.Length ? Endpoints[StepCount] : null;
        public bool Allows(string endpoint) => CanWrite && endpoint != null && endpoint == NextEndpoint;

        public void BlockWrites(string status, LocalConnectionReason reason = LocalConnectionReason.None)
        {
            CanWrite = false;
            CanCollectAll = false;
            CanHatch = false;
            _hatchPreview = null;
            HasServerTime = false;
            _lastAction = null;
            Status = status;
            ConnectionReason = System.Enum.IsDefined(typeof(LocalConnectionReason), reason)
                ? reason : LocalConnectionReason.UnknownFailure;
        }

        static bool Unique<T>(T[] items, Func<T, string> key)
        {
            if (items == null) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item == null || string.IsNullOrEmpty(key(item)) || !ids.Add(key(item))) return false;
            }
            return true;
        }

        static bool Valid(SliceSnapshot s)
        {
            if (s == null || !Guid.TryParseExact(s.Uid, "D", out var uid) || uid == Guid.Empty ||
                uid.ToString("D") != s.Uid || s.Epoch < 1 || s.ConfigVersion < 1 || s.Revision < 0 ||
                s.Epoch > SessionBarrier.MaxWireInteger || s.ConfigVersion > SessionBarrier.MaxWireInteger ||
                s.Revision > SessionBarrier.MaxWireInteger ||
                s.HqLevel < 1 || s.HqLevel > 25 || s.CompletedSteps == null || s.CompletedSteps.Length > 11 ||
                s.Wallet == null || s.Wallet.Length != 6 || !Unique(s.Wallet, w => w.Id) ||
                !new HashSet<string>(s.Wallet.Select(w => w.Id), StringComparer.Ordinal)
                    .SetEquals(new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }) ||
                s.Wallet.Any(w => w.Amount < 0 || w.Amount > SessionBarrier.MaxWireInteger || w.Reserved < 0 || w.Reserved > w.Amount) ||
                !Unique(s.Buildings, b => b.Id) || !Unique(s.ActiveDragons, d => d.Id) ||
                !Unique(s.Eggs, e => e.Id) || !Unique(s.Jobs, j => j.Id) ||
                !Unique(s.Quests, q => string.IsNullOrEmpty(q.Id) || string.IsNullOrEmpty(q.PeriodId) ? null : q.Id.Length + ":" + q.Id + q.PeriodId) ||
                s.PreservedCount < 0 || s.OwnedCount != s.ActiveDragons.Length + s.PreservedCount ||
                s.TutorialState == null || s.ActiveDragons.Any(d => d.EquippedSkillIds == null))
                return false;
            for (int i = 0; i < s.CompletedSteps.Length; i++)
                if (s.CompletedSteps[i] != "TUT_" + (i + 1).ToString("D3", System.Globalization.CultureInfo.InvariantCulture)) return false;
            return true;
        }

        // An all-island receipt can include a newly settled construction. Match
        // every grant against the resulting read, not the pre-command site list.
        // Keep distinct sources even when several farms yielded the same food.
        static bool MatchesHarvest(RewardReceipt receipt, LocalActionReceipt action, SliceSnapshot next)
        {
            if (action == null || !action.Committed || action.Endpoint != receipt.Endpoint ||
                action.RequestId != receipt.RequestId || action.Revision != receipt.Revision ||
                receipt.Entries.Length > next.Buildings.Length) return false;
            var sites = new HashSet<string>(StringComparer.Ordinal);
            var totals = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var entry in receipt.Entries)
            {
                if (entry.Kind != "resource" || string.IsNullOrWhiteSpace(entry.BuildingId) ||
                    !sites.Add(entry.BuildingId) || !next.Buildings.Any(b => b.Id == entry.BuildingId &&
                        b.BufferResource == entry.Id && LocalP1Command.HasProductionBuffer(next, b))) return false;
                totals.TryGetValue(entry.Id, out long total);
                if (entry.Amount > SessionBarrier.MaxWireInteger - total) return false;
                totals[entry.Id] = total + entry.Amount;
            }
            return true;
        }

        public bool Apply(LocalTransportFrame frame)
        {
            // First fence existing permission; on malformed/old frame retain
            // previous read-only snapshot and never open writes.
            BlockWrites("Invalid or unavailable local checkpoint", LocalConnectionReason.InvalidResponse);
            if (frame == null || !System.Enum.IsDefined(typeof(LocalConnectionReason), frame.ConnectionReason) ||
                (frame.CanStart && frame.ConnectionReason != LocalConnectionReason.None)) return false;
            if (!frame.HasSnapshot)
            {
                if (frame.CanStart || frame.HasServerTime) return false;
                Pending = frame.Pending;
                StorageBlocked = frame.StorageBlocked;
                TakeoverRequired = frame.TakeoverRequired;
                CanRecoverTakeover = frame.CanRecoverTakeover;
                Status = frame.Status;
                ConnectionReason = frame.ConnectionReason;
                return true;
            }
            var candidate = frame.Snapshot;
            if (!Valid(candidate) || (_snapshot != null &&
                (candidate.Uid != _snapshot.Uid || candidate.Epoch < _snapshot.Epoch ||
                 candidate.Revision < _snapshot.Revision || candidate.AsOfMilliseconds < _snapshot.AsOfMilliseconds ||
                 candidate.CompletedSteps.Length < _snapshot.CompletedSteps.Length ||
                 (candidate.Revision == _snapshot.Revision && candidate.CompletedSteps.Length != _snapshot.CompletedSteps.Length))) ||
                (frame.HasServerTime && (!candidate.ServerReady || frame.ServerTimeSample < 1 ||
                    frame.ServerTimeSample > SessionBarrier.MaxWireInteger || frame.ServerTimeMilliseconds <= 0 ||
                    frame.ServerTimeMilliseconds > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
                    frame.ServerTimeMilliseconds < candidate.AsOfMilliseconds)) ||
                (frame.CanStart && (!candidate.ServerReady || frame.Pending || frame.StorageBlocked ||
                    frame.TakeoverRequired || frame.CanRecoverTakeover))) return false;
            // Copy before publishing; no partial mutation of the old object.
            var next = candidate.Copy();
            _snapshot = next;
            Pending = frame.Pending;
            StorageBlocked = frame.StorageBlocked;
            TakeoverRequired = frame.TakeoverRequired;
            CanRecoverTakeover = frame.CanRecoverTakeover;
            Status = frame.Status;
            ConnectionReason = frame.ConnectionReason;
            CanWrite = frame.CanStart;
            CanCollectAll = CanWrite && frame.SupportsCollectAll && next.ConfigVersion == 1 && next.CompletedSteps.Length == 11;
            HasServerTime = CanWrite && frame.HasServerTime;
            ServerTimeMilliseconds = frame.ServerTimeMilliseconds;
            ServerTimeSample = frame.ServerTimeSample;
            CanHatch = HasServerTime && frame.SupportsHatch && next.ConfigVersion == 1 && next.CompletedSteps.Length == 11;
            if (CanHatch && frame.HatchPreview?.Matches(next, ServerTimeMilliseconds) == true)
                _hatchPreview = frame.HatchPreview.Copy();
            var action = frame.ActionReceipt;
            if (CanWrite && action != null && action.Matches(next) &&
                (!SessionBarrier.IsHatchMutation(action.Endpoint) || CanHatch) &&
                (action.Endpoint != "building.collect_all" || CanCollectAll))
                _lastAction = action.Copy();
            var receipt = frame.Rewards;
            bool bulk = receipt?.Endpoint == "building.collect_all";
            if (CanWrite && receipt != null && !frame.TakeoverRequired && !frame.CanRecoverTakeover &&
                Guid.TryParseExact(receipt.RequestId, "D", out var request) && request != Guid.Empty &&
                request.ToString("D") == receipt.RequestId &&
                receipt.Revision >= 0 && receipt.Revision <= next.Revision &&
                receipt.Entries != null && receipt.Entries.Length > 0 &&
                ((bulk && CanCollectAll) || receipt.Endpoint == "building.collect" || receipt.Endpoint == "battle.resolve" || receipt.Endpoint == "quest.claim") &&
                receipt.Entries.All(e => e != null && !string.IsNullOrWhiteSpace(e.Id) && e.Id.Length <= 128 &&
                    e.Amount > 0 && e.Amount <= SessionBarrier.MaxWireInteger &&
                    (e.Kind == "resource" ? next.Wallet.Any(w => w.Id == e.Id) :
                        !bulk && receipt.Endpoint != "building.collect" && (e.Kind == "item" ||
                        ((e.Kind == "gear" || e.Kind == "entitlement") && e.Amount == 1)))) &&
                (!bulk || MatchesHarvest(receipt, _lastAction, next)) &&
                _presentedReceipts.Add(receipt.RequestId))
                _rewards.Enqueue(receipt.Copy());
            return true;
        }
    }
}
