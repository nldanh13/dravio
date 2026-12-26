using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>One research slot (D12-Detail §5): a running level and at most one reserved node behind it.</summary>
    public sealed class ResearchSlot
    {
        public string TechId, QueuedId;
        public int Level, QueuedLevel;
        public long StartAt, EndAt;
        internal bool Idle => TechId == null && QueuedId == null;
    }

    /// <summary>
    /// D12 on the server. Costs are taken when a level starts, never when it is reserved. Time and price are
    /// pinned at the start. Effects are derived from Levels, so no bonus is ever stored twice.
    /// </summary>
    public sealed class ResearchState
    {
        public const string Prefix = "research.", StartEndpoint = "research.start", QueueEndpoint = "research.queue",
            CancelEndpoint = "research.cancel", UnqueueEndpoint = "research.unqueue", FinishEndpoint = "research.finish";
        public const int SlotLimit = 2;
        static readonly int[] EraHq = { 1, 5, 10, 18, 25 };

        public bool Enabled { get; internal set; }
        public readonly Dictionary<string, int> Levels = new Dictionary<string, int>(StringComparer.Ordinal);
        public readonly List<ResearchSlot> Slots = new List<ResearchSlot>();
        internal bool HasData => Levels.Count != 0 || Slots.Exists(s => !s.Idle);

        static ResearchCatalog Catalog => ResearchCatalog.P2;
        public int LevelOf(string id) => Levels.TryGetValue(id, out int level) ? level : 0;
        public int SlotCount => Math.Min(SlotLimit, 1 + Total("research_slots"));

        /// <summary>Sum of every finished node of this stat, within its research cap.</summary>
        public int Total(string stat)
        {
            int sum = 0, cap = 0;
            foreach (var pair in Levels)
            {
                var tech = Catalog.Get(pair.Key);
                if (tech == null || pair.Value < 1) continue;
                foreach (var e in tech.Effects)
                {
                    if (e.Stat != stat) continue;
                    sum += e.Values[pair.Value - 1];
                    cap = Math.Max(cap, e.Cap);
                }
            }
            return cap > 0 ? Math.Min(sum, cap) : sum;
        }

        public long BuildSeconds(long seconds)
        {
            int speed = Total("build_speed");
            return speed == 0 ? seconds : (seconds * 100 + 99 + speed) / (100 + speed);
        }

        /// <summary>Eggs already in a nest keep the time they started with.</summary>
        public long HatchSeconds(long seconds, int nestSpeed = 0)
        {
            int speed = Total("hatch_speed") + nestSpeed;
            return speed == 0 ? seconds : (seconds * 100 + 99 + speed) / (100 + speed);
        }

        public static int Era(int hq)
        {
            int era = 1;
            while (era < EraHq.Length && hq >= EraHq[era]) era++;
            return era;
        }

        /// <summary>D12-Detail §3.2: 2% per academy level above 1 (at most 30), 50 for an older era, special for the academy's own specialization and an event, at most 70 together.</summary>
        public static int TimeCut(ResearchTech tech, int academy, int hq, int special = 0) =>
            Math.Min(70, Math.Min(30, 2 * Math.Max(0, academy - 1)) + (tech.Era < Era(hq) ? 50 : 0) + special);

        public static long Seconds(ResearchTech tech, int level, int academy, int hq, int special = 0)
        {
            long scaled = (long)tech.Levels[level - 1].seconds * (100 - TimeCut(tech, academy, hq, special));
            return (scaled + 5999) / 6000 * 60; // rounded up to a whole minute
        }

        /// <summary>A level with this much time left, or less, may be finished for free.</summary>
        public static int FreeSeconds(IslandState s) => FreeFinish.Seconds(s.Account.HqLevel) +
            60 * s.Specs.ValueOf(s, ResearchCatalog.AcademyType, "research_free_finish_minutes");

        /// <summary>The running slot a speedup names as "research.TEC_002", so it can never hit the node that follows.</summary>
        internal ResearchSlot Running(string target) => target != null && target.StartsWith(Prefix, StringComparison.Ordinal)
            ? Slots.Find(slot => slot.TechId != null && slot.TechId == target.Substring(Prefix.Length)) : null;

        static int Academy(IslandState s) => s.Buildings.Find(b => b.TypeId == ResearchCatalog.AcademyType)?.Level ?? 0;

        internal string Execute(IslandState s, string endpoint, string payload, long now)
        {
            if (!Enabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string pair in (payload ?? "").Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0) args[pair.Substring(0, eq)] = pair.Substring(eq + 1);
            }
            if (!Number(args, "slot", out int index) || index < 0 || index >= SlotCount) return "TARGET_INVALID";
            while (Slots.Count <= index) Slots.Add(new ResearchSlot());
            var slot = Slots[index];
            switch (endpoint)
            {
                case CancelEndpoint:
                    if (slot.TechId == null) return "NOT_READY";
                    foreach (var (res, amount) in Cost(slot.TechId, slot.Level)) s.Balances[res] = s.Balance(res) + amount / 2;
                    s.History.Refund(now, EconomyHistory.Research, slot.TechId, slot.Level, System.Linq.Enumerable.Select(Cost(slot.TechId, slot.Level), c => (c.res, (long)c.amount / 2)));
                    Clear(slot);
                    // The reserved node may have been waiting for the level just cancelled.
                    foreach (var other in Slots)
                        if (other.QueuedId != null && Missing(s, other.QueuedId, other.QueuedLevel, other) != null) Unqueue(other);
                    Advance(s, now);
                    return null;
                case FinishEndpoint:
                    if (slot.TechId == null) return "JOB_FINISHED";
                    if (slot.EndAt - now > FreeSeconds(s)) return "NOT_READY";
                    slot.EndAt = Math.Max(slot.StartAt, Math.Min(slot.EndAt, now));
                    Advance(s, now);
                    return null;
                case UnqueueEndpoint:
                    if (slot.QueuedId == null) return "NOT_READY";
                    Unqueue(slot);
                    return null;
                case StartEndpoint:
                case QueueEndpoint:
                    break;
                default:
                    return "FEATURE_LOCKED";
            }
            args.TryGetValue("tech", out string id);
            var tech = Catalog.Get(id);
            if (tech == null) return "TARGET_INVALID";
            if (!tech.Playable) return "FEATURE_LOCKED";
            // Expedition research is worth nothing on a server where nobody can fly out.
            if (!s.World.Enabled && Array.Exists(tech.Effects, e => e.Stat == "gather_speed" || e.Stat == Expeditions.ScanStat || e.Stat.StartsWith("expedition_", StringComparison.Ordinal)) ||
                !s.Genome.Enabled && Array.Exists(tech.Effects, e => e.Stat is Genome.Stat or Genome.AllStat or Genome.ForecastStat or Genome.FullStat) ||
                !s.Evolution.Enabled && Array.Exists(tech.Effects, e => e.Stat == Evolution.QueueStat))
                return "FEATURE_LOCKED";
            if (!Number(args, "level", out int level)) return "LEVEL_INVALID";
            bool queue = endpoint == QueueEndpoint;
            if (queue ? slot.QueuedId != null : !slot.Idle) return queue ? "QUEUE_FULL" : "SLOT_BUSY";
            if (queue && slot.TechId == null) return "NOT_READY";
            if (Slots.Exists(other => other.QueuedId == id || other.TechId == id && !(queue && other == slot))) return "BUSY";
            string error = Missing(s, id, level, queue ? slot : null);
            if (error != null) return error;
            if (queue)
            {
                slot.QueuedId = id;
                slot.QueuedLevel = level;
                return null;
            }
            if (!CanPay(s, id, level)) return "INSUFFICIENT";
            Begin(s, slot, id, level, now);
            Advance(s, now);
            return null;
        }

        // running: the level in this slot counts as finished, because the checked node starts after it.
        string Missing(IslandState s, string id, int level, ResearchSlot running)
        {
            int Known(string tech) => running?.TechId == tech ? running.Level : LevelOf(tech);
            var t = Catalog.Get(id);
            if (Academy(s) < 1) return "REQ_MISSING";
            if (s.Account.HqLevel < t.UnlockHq) return "HQ_LOCKED";
            if (level != Known(id) + 1 || level > t.Levels.Length) return "LEVEL_INVALID";
            foreach (var (need, at) in t.Prerequisites)
                if (Known(need) < at) return "PREREQ_MISSING";
            return null;
        }

        static (string res, long amount)[] Cost(string id, int level) => Catalog.Get(id).Levels[level - 1].cost;

        static bool CanPay(IslandState s, string id, int level) =>
            Array.TrueForAll(Cost(id, level), c => s.Balance(c.res) >= c.amount);

        static void Begin(IslandState s, ResearchSlot slot, string id, int level, long at)
        {
            foreach (var (res, amount) in Cost(id, level)) s.Balances[res] = s.Balance(res) - amount;
            slot.TechId = id;
            slot.Level = level;
            slot.StartAt = at;
            slot.EndAt = at + Seconds(Catalog.Get(id), level, Academy(s), s.Account.HqLevel,
                s.Specs.ValueOf(s, ResearchCatalog.AcademyType, "research_duration_reduction_pct") + ResearchWeekend.Cut(s, at));
        }

        static void Clear(ResearchSlot slot)
        {
            slot.TechId = null;
            slot.Level = 0;
            slot.StartAt = slot.EndAt = 0;
        }

        static void Unqueue(ResearchSlot slot)
        {
            slot.QueuedId = null;
            slot.QueuedLevel = 0;
        }

        /// <summary>Next finish time, or 0. The session settles everything else up to it first, so offline order is kept.</summary>
        internal long NextEnd()
        {
            long next = 0;
            foreach (var slot in Slots)
                if (slot.TechId != null && (next == 0 || slot.EndAt < next)) next = slot.EndAt;
            return next;
        }

        /// <summary>
        /// Finishes every level due at <paramref name="at"/> and starts reserved nodes that can be paid for.
        /// Called with at = the finish time itself. Returns how many levels finished, or -1 when only a start happened.
        /// </summary>
        internal int Advance(IslandState s, long at)
        {
            int finished = 0;
            bool started = false;
            for (int i = 0; i < Slots.Count; i++)
            {
                var slot = Slots[i];
                while (true)
                {
                    if (slot.TechId != null)
                    {
                        if (slot.EndAt > at) break;
                        // The buffer up to this moment was made at the old rate.
                        foreach (var b in s.Buildings) Settle(b, slot.EndAt);
                        Levels[slot.TechId] = slot.Level;
                        Clear(slot);
                        Refresh(s);
                        finished++;
                    }
                    if (slot.QueuedId == null || !CanPay(s, slot.QueuedId, slot.QueuedLevel)) break;
                    string id = slot.QueuedId;
                    int level = slot.QueuedLevel;
                    Unqueue(slot);
                    Begin(s, slot, id, level, at);
                    started = true;
                }
            }
            return finished > 0 ? finished : started ? -1 : 0;
        }

        internal static void Settle(BuildingState b, long at)
        {
            if (b.RatePerHourMilli <= 0 || at <= b.LastSettledAt) return;
            b.CarryMilli = Math.Min(BuildingPresenter.AccruedMilli(b, at), b.BufferCap * 1000);
            b.LastSettledAt = at;
        }

        /// <summary>Rewrites nests, rate and buffer from the building level plus research and specialization. Safe to repeat; building level-ups write the plain values.</summary>
        internal void Refresh(IslandState s)
        {
            if (Levels.Count == 0 && s.Work.Posts.Count == 0) return;
            s.HatchSlots = SpeciesCatalog.HatchSlotsP1 + Total("hatch_slots");
            int hours = Total("production_buffer");
            foreach (var b in s.Buildings)
            {
                var def = BuildingCatalog.P1.Get(b.TypeId);
                var level = def?.Level(b.Level);
                if (def?.Produces == null || level == null || level.RatePerHour <= 0) continue;
                b.RatePerHourMilli = RateOf(s, b);
                long longer = level.Capacity +
                    (long)(level.RatePerHour * (hours + 3600 * s.Specs.Value(s, b.Id, "buffer_hours")) / 3600);
                b.BufferCap = Math.Max(level.Capacity, Math.Min(longer, (long)level.RatePerHour * ResearchCatalog.MaxBufferHours));
            }
        }

        /// <summary>What a producing building makes with research, specialization and a helping dragon.</summary>
        internal long RateOf(IslandState s, BuildingState b)
        {
            var def = BuildingCatalog.P1.Get(b.TypeId);
            // D24.15: every source together adds at most as much again.
            int bonus = Math.Min(10000, 100 * (Total(def.Produces + "_production") + s.Specs.Value(s, b.Id, "production_pct")) + s.Work.Bonus(b.Id));
            return (long)Math.Round(def.Level(b.Level).RatePerHour * 1000) * (10000 + bonus) / 10000;
        }

        static bool Number(Dictionary<string, string> args, string key, out int value)
        {
            value = 0;
            return args.TryGetValue(key, out string text) &&
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        internal void Transfer(IslandSnapshotCodec archive, IslandState s, bool view)
        {
            // Server configuration is sent to the player but never trusted on restore.
            if (view) Enabled = archive.Flag(Enabled);
            archive.Map(Levels, archive.Field);
            int count = archive.Int(Slots.Count);
            IslandSnapshotCodec.Check(count >= 0 && count <= SlotLimit);
            for (int i = 0; i < count; i++)
            {
                if (archive.Reading) Slots.Add(new ResearchSlot());
                var slot = Slots[i];
                archive.Field(ref slot.TechId); archive.Field(ref slot.Level);
                archive.Field(ref slot.StartAt); archive.Field(ref slot.EndAt);
                archive.Field(ref slot.QueuedId); archive.Field(ref slot.QueuedLevel);
                IslandSnapshotCodec.Check(slot.TechId == null
                    ? slot.Level == 0 && slot.StartAt == 0 && slot.EndAt == 0
                    : Valid(slot.TechId, slot.Level) && slot.Level == LevelOf(slot.TechId) + 1 &&
                        slot.StartAt > 0 && slot.EndAt >= slot.StartAt);
                IslandSnapshotCodec.Check(slot.QueuedId == null ? slot.QueuedLevel == 0 : Valid(slot.QueuedId, slot.QueuedLevel));
            }
            foreach (var pair in Levels) IslandSnapshotCodec.Check(Valid(pair.Key, pair.Value));
        }

        static bool Valid(string id, int level)
        {
            var tech = Catalog.Get(id);
            return tech != null && level >= 1 && level <= tech.Levels.Length;
        }
    }
}
