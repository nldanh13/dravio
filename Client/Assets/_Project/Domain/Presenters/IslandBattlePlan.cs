using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Draft for the island's local ENGINE_V1 route. No wire payload, receipt or
    // simulated unlock state is retained between battles. Only the server has
    // the previous-win ledger; display Stage.Previous as a requirement.
    public sealed class IslandBattlePlan
    {
        public const int MaxTeam = PveCatalog.TeamMax;
        public static IReadOnlyList<PveStageDef> Stages { get; } = PveCatalog.P1.Stages
            .Where(stage => BattleSelection.IsStage(stage.Id)).ToList().AsReadOnly();
        public static IReadOnlyList<string> Priorities { get; } = Array.AsReadOnly(
            new[] { "nearest", "lowest_hp", "strongest", "protect_ally" });

        readonly (string Id, string Priority)[] _slots = new (string, string)[MaxTeam];
        readonly HashSet<string> _eligible = new HashSet<string>(StringComparer.Ordinal);
        (string Uid, long Epoch, long Revision, long AsOf, int Hq) _shown;
        public PveStageDef Stage { get; private set; } = Stages[0];
        public int Count => _slots.Count(slot => slot.Id != null);

        public static bool Eligible(SliceSnapshot.DragonRow dragon) =>
            BattleSelection.Eligible(dragon) && !string.IsNullOrWhiteSpace(dragon.Id) &&
            dragon.Id.Length <= 128 && dragon.EquippedSkillIds != null;

        public static string IneligibleKey(SliceSnapshot.DragonRow d)
        {
            if (Eligible(d)) return null;
            if (d == null) return "ui.local_pve.ineligible";
            if (d.Activity != "idle") return "ui.prep.reason.busy";
            if (d.Age == "baby") return "ui.prep.reason.age";
            return d.HealthMilli < 40000 ? "ui.prep.reason.health" : "ui.local_pve.ineligible";
        }

        static bool Ready(SliceSnapshot read) =>
            read?.ServerReady == true && !string.IsNullOrEmpty(read.Uid) && read.Epoch > 0 &&
            read.ConfigVersion == 1 && read.CompletedSteps?.Length == 11 &&
            read.HqLevel >= 1 && read.ActiveDragons != null;

        // The caller supplies detached, verified GameState reads. Drop members
        // who left the active roster, without shifting anyone else's position.
        public void Reconcile(SliceSnapshot read)
        {
            _eligible.Clear();
            if (!Ready(read) || read.Uid != _shown.Uid || read.Epoch != _shown.Epoch)
            {
                Array.Clear(_slots, 0, MaxTeam);
                Stage = Stages[0];
                _shown = default;
            }
            if (!Ready(read)) return;
            _shown = (read.Uid, read.Epoch, read.Revision, read.AsOfMilliseconds, read.HqLevel);
            if (Stage.UnlockHq > read.HqLevel) Stage = Stages[0];
            foreach (var dragon in read.ActiveDragons)
                if (Eligible(dragon)) _eligible.Add(dragon.Id);
            for (int i = 0; i < MaxTeam; i++)
                if (!_eligible.Contains(_slots[i].Id)) _slots[i] = default;
        }

        static bool InRange(int slot) => slot >= 0 && slot < MaxTeam;
        public string DragonAt(int slot) => InRange(slot) ? _slots[slot].Id : null;
        public string PriorityAt(int slot) => InRange(slot) ? _slots[slot].Priority : null;
        public int SlotOf(string dragonId) => dragonId == null ? -1 : Array.FindIndex(_slots, s => s.Id == dragonId);

        public bool Choose(string stageId)
        {
            var next = Stages.FirstOrDefault(s => s.Id == stageId);
            if (next == null || next.UnlockHq > _shown.Hq) return false;
            Stage = next;
            return true;
        }

        // A profile link expresses inclusion. An already drafted dragon keeps
        // its slot and tactic. Replacing a full slot needs an explicit choice.
        public bool Include(string dragonId, int? replaceSlot = null)
        {
            if (!_eligible.Contains(dragonId)) return false;
            if (SlotOf(dragonId) >= 0) return !replaceSlot.HasValue;
            int slot = Array.FindIndex(_slots, s => s.Id == null);
            if (replaceSlot.HasValue)
            {
                if (slot >= 0 || !InRange(replaceSlot.Value)) return false;
                slot = replaceSlot.Value;
            }
            if (slot < 0) return false;
            _slots[slot] = (dragonId, Priorities[0]);
            return true;
        }

        public bool Toggle(string dragonId)
        {
            if (!_eligible.Contains(dragonId)) return false;
            int slot = SlotOf(dragonId);
            if (slot < 0) return Include(dragonId);
            _slots[slot] = default;
            return true;
        }

        public bool Move(int from, int to)
        {
            if (DragonAt(from) == null || !InRange(to) || from == to) return false;
            (_slots[from], _slots[to]) = (_slots[to], _slots[from]);
            return true;
        }

        public bool SetPriority(int slot, string priority)
        {
            if (DragonAt(slot) == null || !Priorities.Contains(priority)) return false;
            _slots[slot] = (_slots[slot].Id, priority);
            return true;
        }

        // A late tap must never start a fight with a different checkpoint or
        // a silently shortened team. Bridge submission rechecks the write gate.
        public BattleSelection Build(SliceSnapshot current)
        {
            if (!Ready(current) || Stage.UnlockHq > current.HqLevel ||
                _shown != (current.Uid, current.Epoch, current.Revision, current.AsOfMilliseconds, current.HqLevel) ||
                Count == 0) return null;
            var lineup = new List<BattleSelection.Member>(MaxTeam);
            for (int i = 0; i < MaxTeam; i++)
            {
                var slot = _slots[i];
                if (slot.Id == null) continue;
                if (!current.ActiveDragons.Any(d => d?.Id == slot.Id && Eligible(d))) return null;
                lineup.Add(new BattleSelection.Member { DragonId = slot.Id, Position = i,
                    TargetPriority = slot.Priority, SkillOrder = Array.Empty<string>() });
            }
            return new BattleSelection { StageId = Stage.Id, Team = lineup.ToArray() };
        }

        // Replay availability never decides grants. Any mismatch leaves the
        // caller on the verified report, without opening another battle.
        public static BattleReplayPlayback Decode(LocalBattleFrame frame)
        {
            if (frame == null || frame.Pending || frame.Phase != nameof(BattlePhase.Committed) ||
                !string.IsNullOrEmpty(frame.ErrorCode) || string.IsNullOrWhiteSpace(frame.BattleId) ||
                !BattleSelection.IsStage(frame.StageId) || (frame.Outcome != "win" && frame.Outcome != "loss") ||
                frame.Ticks < 1 || frame.Ticks > BattleReplayV1.MaxTicks ||
                frame.ReplayBytes < 1 || frame.ReplayBytes > BattleReplayV1.MaxBytes ||
                frame.ReplayBase64?.Length != (frame.ReplayBytes + 2) / 3 * 4) return null;
            try
            {
                var bytes = Convert.FromBase64String(frame.ReplayBase64);
                if (bytes.Length != frame.ReplayBytes) return null;
                var replay = BattleReplayV1.Decode(bytes);
                if (replay.BattleId != frame.BattleId || replay.StageId != frame.StageId ||
                    replay.Ticks != frame.Ticks || replay.Win != (frame.Outcome == "win")) return null;
                var positions = new HashSet<(bool Enemy, int Slot)>();
                foreach (var unit in replay.Entities)
                    if (!InRange(unit.Position) || !positions.Add((unit.Enemy, unit.Position))) return null;
                return new BattleReplayPlayback(replay);
            }
            catch (FormatException) { return null; }
        }
    }
}
