using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Dravio.Domain.State
{
    /// <summary>One upgrade step waiting for a builder. Its price has already left the balance.</summary>
    public sealed class BuildOrder
    {
        public string BuildingId;
        /// <summary>Level this step leads to, and the steps of that level finished before it starts.</summary>
        public int Level, Step;
        public (string res, long amount)[] Cost;
    }

    /// <summary>
    /// D04-Detail §4: shared upgrade queue. A step is reserved in full when it is queued (D04.35) and returned in
    /// full when it is taken out before it starts. A free builder takes the first step that can start (D04.36).
    /// </summary>
    public sealed class BuildQueue
    {
        public const string Prefix = "build.", QueueEndpoint = "build.queue", UnqueueEndpoint = "build.unqueue",
            RaiseEndpoint = "build.raise";
        public const int BaseCapacity = 2, CapacityLimit = 5;

        public readonly List<BuildOrder> Orders = new List<BuildOrder>();

        public static int Capacity(IslandState s) =>
            Math.Min(CapacityLimit, BaseCapacity + s.Research.Total("build_queue_slots"));

        public bool Has(string buildingId) => Orders.Exists(o => o.BuildingId == buildingId);

        /// <summary>The step after the running one and all queued ones, null at the top level.</summary>
        static (BuildingLevelDef level, int step)? Next(IslandState s, BuildingState b)
        {
            var def = BuildingCatalog.P1.Get(b.TypeId);
            int level = b.Level, step = b.Step;
            int pending = (s.BuildJobOn(b.Id) != null ? 1 : 0) + s.Builds.Orders.FindAll(o => o.BuildingId == b.Id).Count;
            for (; pending > 0 && level < def.MaxLevel; pending--)
                if (++step >= def.Level(level + 1).Steps)
                {
                    level++;
                    step = 0;
                }
            return level < def.MaxLevel ? (def.Level(level + 1), step) : ((BuildingLevelDef, int)?)null;
        }

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (endpoint == QueueEndpoint)
            {
                // The queue belongs to the research feature. Without it, only what is already waiting goes on.
                if (!s.Research.Enabled) return "FEATURE_LOCKED";
                var b = s.Building(target);
                if (b == null) return "NOT_OWNED";
                if (Orders.Count >= Capacity(s)) return "QUEUE_FULL";
                var next = Next(s, b);
                if (next == null) return "LEVEL_INVALID";
                var (level, step) = next.Value;
                if (s.Account.HqLevel < level.MinHq) return "HQ_LOCKED";
                var cost = level.CostEachStep.ToArray();
                if (!Array.TrueForAll(cost, c => s.Balance(c.res) >= c.amount)) return "INSUFFICIENT";
                foreach (var (res, amount) in cost) s.Balances[res] = s.Balance(res) - amount;
                Orders.Add(new BuildOrder
                {
                    BuildingId = b.Id, Level = level.Level, Step = step, Cost = cost,
                });
                Advance(s, now);
                return null;
            }
            // The position alone could point at another step after a builder took one.
            const string key = "index=";
            if (payload == null || !payload.StartsWith(key, StringComparison.Ordinal) ||
                !int.TryParse(payload.Substring(key.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int index) ||
                index >= Orders.Count || Orders[index].BuildingId != target) return "TARGET_INVALID";
            switch (endpoint)
            {
                case UnqueueEndpoint:
                    // Later steps of the same building cannot happen without this one.
                    for (int i = Orders.Count - 1; i >= index; i--)
                        if (Orders[i].BuildingId == target) Drop(s, i);
                    Advance(s, now);
                    return null;
                case RaiseEndpoint:
                    if (index == 0 || Orders[index - 1].BuildingId == target) return "TARGET_INVALID";
                    (Orders[index - 1], Orders[index]) = (Orders[index], Orders[index - 1]);
                    return null;
                default:
                    return "FEATURE_LOCKED";
            }
        }

        void Drop(IslandState s, int index)
        {
            foreach (var (res, amount) in Orders[index].Cost) s.Balances[res] = s.Balance(res) + amount;
            Orders.RemoveAt(index);
        }

        /// <summary>When the next builder may become free, or 0 when nothing waits for one.</summary>
        internal long NextEnd(IslandState s)
        {
            long next = 0;
            if (Orders.Count == 0) return 0;
            foreach (var j in s.Jobs)
                if ((j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade) && (next == 0 || j.EndAt < next)) next = j.EndAt;
            return next;
        }

        /// <summary>
        /// Gives free builders the first steps that can start at <paramref name="at"/>. Call it with the exact time a
        /// builder became free, so time away is used. Returns whether anything changed.
        /// </summary>
        internal bool Advance(IslandState s, long at)
        {
            bool changed = false;
            for (int i = 0; i < Orders.Count;)
            {
                var o = Orders[i];
                var b = s.Building(o.BuildingId);
                // Steps of one building wait for its running step and for each other.
                if (b != null && (s.BuildJobOn(b.Id) != null || Orders.FindIndex(x => x.BuildingId == b.Id) < i)) { i++; continue; }
                // A cancelled job or a removed building leaves a step that can no longer follow.
                if (b == null || b.Level + 1 != o.Level || b.Step != o.Step)
                {
                    Drop(s, i);
                    changed = true;
                    continue;
                }
                // The island core needs the main hall while it is tended.
                if (s.BuildJobCount >= s.Account.BuildersOwned ||
                    b.TypeId == BuildingCatalog.Hq && s.Core.TendEndsAt != 0) { i++; continue; }
                var def = BuildingCatalog.P1.Get(b.TypeId);
                s.Jobs.Add(new JobState
                {
                    Id = "JOB_Q" + Guid.NewGuid().ToString("N"), Kind = JobKind.Upgrade, TargetId = b.Id,
                    BuildingName = def.Name, TargetLevel = o.Level, StartAt = at,
                    EndAt = at + s.Research.BuildSeconds(def.Level(o.Level).SecondsEachStep), Cost = o.Cost,
                });
                Orders.RemoveAt(i);
                changed = true;
            }
            return changed;
        }

        internal void Check(IslandState s)
        {
            IslandSnapshotCodec.Check(Orders.Count <= CapacityLimit);
            foreach (var o in Orders)
            {
                var def = BuildingCatalog.P1.Get(s.Building(o.BuildingId)?.TypeId);
                IslandSnapshotCodec.Check(def != null && o.Level >= 1 && o.Level <= def.MaxLevel && o.Step >= 0 &&
                    o.Step < def.Level(o.Level).Steps && o.Cost != null && Array.TrueForAll(o.Cost, c => c.res != null && c.amount >= 0));
            }
        }
    }
}
