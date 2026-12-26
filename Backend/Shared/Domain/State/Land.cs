using System;

namespace WingsToLight.Domain.State
{
    public sealed class LandStep
    {
        public readonly int Grid, Hq, Seconds, ObstacleCells;
        public readonly (string res, long amount)[] Cost;

        public LandStep(int grid, int hq, int seconds, int obstacleCells, params (string, long)[] cost)
        {
            Grid = grid; Hq = hq; Seconds = seconds; ObstacleCells = obstacleCells; Cost = cost;
        }
    }

    /// <summary>
    /// The open part of the island, a square around the middle (D03-Detail §1). Each step needs a main hall level, resources
    /// and one builder. What already stands keeps its place, and the new land opens by itself when the time is up.
    /// </summary>
    public sealed partial class Land
    {
        public const string Endpoint = "island.expand";

        /// <summary>Steps finished so far.</summary>
        public int Step;
        /// <summary>When the running step ends, or 0.</summary>
        public long EndAt;

        internal bool IsDefault => Step == 0 && EndAt == 0;
        public int Grid => Steps[Step].Grid;
        public int Min => (BuildingCatalog.IslandSize - Grid) / 2;
        /// <summary>First cell past the open land.</summary>
        public int Max => Min + Grid;
        public LandStep Next => Step + 1 < Steps.Length ? Steps[Step + 1] : null;

        internal string Expand(IslandState s, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (EndAt != 0) return "BUSY";
            var next = Next;
            if (next == null) return "LEVEL_INVALID";
            if (s.Account.HqLevel < next.Hq) return "HQ_LOCKED";
            if (s.BusyBuilders >= s.Account.BuildersOwned) return "NO_BUILDER";
            if (!Array.TrueForAll(next.Cost, c => s.Balance(c.res) >= c.amount)) return "INSUFFICIENT";
            foreach (var (res, amount) in next.Cost) s.Balances[res] = s.Balance(res) - amount;
            EndAt = now + next.Seconds;
            return null;
        }

        internal bool Advance(IslandState s, long at)
        {
            if (EndAt == 0 || EndAt > at) return false;
            EndAt = 0;
            Step++;
            s.Wild.Settle(s, Steps[Step - 1].Grid);
            return true;
        }

        internal void Check() => IslandSnapshotCodec.Check(Step >= 0 && Step < Steps.Length && EndAt >= 0 && (EndAt == 0 || Next != null));
    }
}
