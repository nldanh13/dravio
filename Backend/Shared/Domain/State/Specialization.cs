using System;
using System.Collections.Generic;
using System.Linq;

namespace WingsToLight.Domain.State
{
    /// <summary>One of the two ways a building can specialise (D04-Detail §5). Values are for era II–III and IV–V.</summary>
    public sealed class SpecializationDef
    {
        public string Id, TypeId, Effect;
        public int[] Values;
    }

    /// <summary>What one building does now and, while it is changing, what it does next.</summary>
    public sealed class BuildingSpec
    {
        public string Id, NextId;
        public long StartAt, EndAt;
        public (string res, long amount)[] Cost = Array.Empty<(string, long)>();
    }

    /// <summary>Limits shared by building and research (D04-Detail §3.1): below them the rest of the wait is free.</summary>
    public static partial class FreeFinish
    {
        public const string BuildEndpoint = "building.finish_free";

        public static int Seconds(int hq) => ByEra[ResearchState.Era(hq) - 1];

        /// <summary>Ends the running step of this building now. The session then settles it like any other step.</summary>
        internal static string Execute(IslandState s, string target, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (s.Building(target) == null) return "NOT_OWNED";
            var job = s.BuildJobOn(target);
            if (job == null) return "JOB_FINISHED";
            if (job.EndAt - now > Seconds(s.Account.HqLevel)) return "NOT_READY";
            job.EndAt = Math.Max(job.StartAt, Math.Min(job.EndAt, now));
            return null;
        }
    }

    /// <summary>
    /// D04.31–33. The first choice is free and works at once (S23 §7); a change costs a fifth of the current upgrade
    /// price and some hours, and the old one keeps working until then. No builder is needed.
    /// </summary>
    public sealed partial class Specializations
    {
        public const string Endpoint = "building.specialize", CancelEndpoint = "building.specialize_cancel";

        public readonly Dictionary<string, BuildingSpec> Items = new Dictionary<string, BuildingSpec>(StringComparer.Ordinal);

        public static SpecializationDef Get(string id) => Array.Find(Rows, r => r.Id == id);

        /// <summary>The total of one effect on one building.</summary>
        public int Value(IslandState s, string buildingId, string effect)
        {
            if (buildingId == null || !Items.TryGetValue(buildingId, out var item)) return 0;
            var def = Get(item.Id);
            return def?.Effect == effect ? def.Values[ResearchState.Era(s.Account.HqLevel) >= SecondTierEra ? 1 : 0] : 0;
        }

        /// <summary>Same, for building types the island has only once.</summary>
        public int ValueOf(IslandState s, string typeId, string effect)
        {
            // Read every second by the egg mail, so without a closure.
            if (Items.Count != 0)
                foreach (var b in s.Buildings)
                    if (b.TypeId == typeId) return Value(s, b.Id, effect);
            return 0;
        }

        /// <summary>A fifth of what the next level costs, or of the last level once there is none left.</summary>
        public static (string res, long amount)[] ChangeCost(BuildingState b)
        {
            var def = BuildingCatalog.P1.Get(b.TypeId);
            var level = def.Level(Math.Min(b.Level + 1, def.MaxLevel));
            return level.CostEachStep.Select(c => (c.res, (c.amount * level.Steps * CostPercent + 99) / 100)).ToArray();
        }

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone || !s.Research.Enabled) return "FEATURE_LOCKED";
            var b = s.Building(target);
            if (b == null) return "NOT_OWNED";
            Items.TryGetValue(b.Id, out var item);
            if (endpoint == CancelEndpoint)
            {
                if (item?.NextId == null) return "NOT_READY";
                foreach (var (res, amount) in item.Cost) s.Balances[res] = s.Balance(res) + amount / 2;
                s.History.Refund(now, EconomyHistory.Specialize, item.NextId, 0, System.Linq.Enumerable.Select(item.Cost, c => (c.res, (long)c.amount / 2)));
                Stop(item);
                return null;
            }
            if (endpoint != Endpoint || s.Research.Total("building_specialization") == 0) return "FEATURE_LOCKED";
            const string key = "spec=";
            var def = payload != null && payload.StartsWith(key, StringComparison.Ordinal) ? Get(payload.Substring(key.Length)) : null;
            if (def == null || def.TypeId != b.TypeId || item?.Id == def.Id) return "TARGET_INVALID";
            if (b.Level < 1) return "NOT_READY";
            if (item == null)
            {
                ResearchState.Settle(b, now); // what is in the buffer was made at the old rate
                Items[b.Id] = new BuildingSpec { Id = def.Id };
                s.Research.Refresh(s);
                return null;
            }
            if (item.NextId != null) return "BUSY";
            var cost = ChangeCost(b);
            if (!Array.TrueForAll(cost, c => s.Balance(c.res) >= c.amount)) return "INSUFFICIENT";
            foreach (var (res, amount) in cost) s.Balances[res] = s.Balance(res) - amount;
            item.NextId = def.Id;
            item.Cost = cost;
            item.StartAt = now;
            item.EndAt = now + ChangeSeconds[ResearchState.Era(s.Account.HqLevel) - 1];
            return null;
        }

        static void Stop(BuildingSpec item)
        {
            item.NextId = null;
            item.StartAt = item.EndAt = 0;
            item.Cost = Array.Empty<(string, long)>();
        }

        /// <summary>
        /// When rates may change next, or 0: a change that ends, or a main hall that may open the second tier.
        /// </summary>
        internal long NextEnd(IslandState s)
        {
            long next = 0;
            foreach (var item in Items.Values)
                if (item.NextId != null && (next == 0 || item.EndAt < next)) next = item.EndAt;
            if (Items.Count == 0) return 0;
            foreach (var j in s.Jobs)
                if (j.Kind == JobKind.Upgrade && s.Building(j.TargetId)?.TypeId == BuildingCatalog.Hq &&
                    (next == 0 || j.EndAt < next)) next = j.EndAt;
            return next;
        }

        /// <summary>Finishes changes due at <paramref name="at"/>. The caller refreshes the rates afterwards.</summary>
        internal bool Advance(IslandState s, long at)
        {
            bool changed = false;
            foreach (var pair in Items)
            {
                var item = pair.Value;
                if (item.NextId == null || item.EndAt > at) continue;
                ResearchState.Settle(s.Building(pair.Key), item.EndAt);
                item.Id = item.NextId;
                Stop(item);
                changed = true;
            }
            return changed;
        }

        internal void Check(IslandState s)
        {
            foreach (var pair in Items)
            {
                var item = pair.Value;
                var type = s.Building(pair.Key)?.TypeId;
                IslandSnapshotCodec.Check(type != null && Get(item.Id)?.TypeId == type && item.Cost != null &&
                    Array.TrueForAll(item.Cost, c => c.res != null && c.amount >= 0));
                IslandSnapshotCodec.Check(item.NextId == null
                    ? item.StartAt == 0 && item.EndAt == 0
                    : Get(item.NextId)?.TypeId == type && item.NextId != item.Id && item.StartAt > 0 && item.EndAt > item.StartAt);
            }
        }
    }
}
