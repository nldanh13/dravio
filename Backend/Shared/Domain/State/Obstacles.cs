using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    public sealed class ObstacleDef
    {
        public readonly string Id, Resource;
        public readonly int Size, Gold, Seconds, Amount, Initial;

        public ObstacleDef(string id, int size, int gold, int seconds, string resource, int amount, int initial)
        {
            Id = id; Size = size; Gold = gold; Seconds = seconds; Resource = resource; Amount = amount; Initial = initial;
        }
    }

    public static partial class ObstacleCatalog
    {
        /// <summary>Share of each kind among those that grow back, in percent (D03-Detail §2.2), in the order of <see cref="All"/>.</summary>
        internal static readonly int[] Weights = { 35, 35, 12, 12, 6 };

        public static ObstacleDef Get(string id) => Array.Find(All, d => d.Id == id);
    }

    public sealed class Obstacle
    {
        public string TypeId;
        public int X, Y;
        /// <summary>When the clearing ends, or 0 while nobody clears it.</summary>
        public long ClearAt;
        /// <summary>What the clearing brings, fixed when it starts.</summary>
        public long Reward;
    }

    /// <summary>
    /// Bushes, fallen trees and rocks on free land (D03-Detail §2). Clearing costs gold and time but no builder, and one grows
    /// back every 12 to 48 hours up to 3% of the land. They appear once the first journey has taught clearing.
    /// </summary>
    public sealed class Obstacles
    {
        public const string OpenFlag = "road_and_obstacle";
        const int Tries = 60;

        public readonly Dictionary<string, Obstacle> Items = new Dictionary<string, Obstacle>();
        /// <summary>0 until the first ones have appeared.</summary>
        public long NextSpawnAt;
        /// <summary>The dice, saved with the island: an absence and many visits throw the same.</summary>
        internal long Dice;
        internal int Count;

        internal long NextEnd()
        {
            long next = NextSpawnAt;
            if (next == 0) return 0;
            foreach (var o in Items.Values)
                if (o.ClearAt != 0 && o.ClearAt < next) next = o.ClearAt;
            return next;
        }

        internal bool Advance(IslandState s, long now)
        {
            bool changed = false;
            if (NextSpawnAt == 0)
            {
                if (!s.Account.TutorialDone || !s.Account.TutorialFlags.Contains(OpenFlag)) return false;
                foreach (char c in s.Account.Uid ?? "") Dice = unchecked(Dice * 31 + c);
                // The tree of the first journey was one of the fallen trees.
                foreach (var def in ObstacleCatalog.All)
                    for (int i = def.Id == "OBS_002" ? 1 : 0; i < def.Initial; i++) Grow(s, def);
                NextSpawnAt = now + Wait();
                changed = true;
            }
            List<string> cleared = null;
            foreach (var pair in Items)
                if (pair.Value.ClearAt != 0 && pair.Value.ClearAt <= now) (cleared ??= new List<string>()).Add(pair.Key);
            if (cleared != null)
                foreach (string id in cleared)
                {
                    string resource = ObstacleCatalog.Get(Items[id].TypeId).Resource;
                    s.Balances[resource] = s.Balance(resource) + Items[id].Reward;
                    Items.Remove(id);
                    changed = true;
                }
            while (NextSpawnAt <= now)
            {
                Grow(s, Roll());
                NextSpawnAt += Wait();
                changed = true;
            }
            return changed;
        }

        ObstacleDef Roll()
        {
            int roll = Next(100), kind = 0;
            while (roll >= ObstacleCatalog.Weights[kind]) roll -= ObstacleCatalog.Weights[kind++];
            return ObstacleCatalog.All[kind];
        }

        int Cells
        {
            get
            {
                int cells = 0;
                foreach (var o in Items.Values)
                {
                    int size = ObstacleCatalog.Get(o.TypeId).Size;
                    cells += size * size;
                }
                return cells;
            }
        }

        /// <summary>New land around the old square of <paramref name="inner"/> cells brings obstacles up to half the limit (D03-Detail §2.2).</summary>
        internal void Settle(IslandState s, int inner)
        {
            if (NextSpawnAt == 0) return;
            for (int i = 0; i < Tries && Cells < Land.Steps[s.Land.Step].ObstacleCells / 2; i++) Grow(s, Roll(), inner);
        }

        internal string Clear(IslandState s, string target, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (string.IsNullOrEmpty(target) || !Items.TryGetValue(target, out var o)) return "NOT_OWNED";
            if (o.ClearAt != 0) return "BUSY";
            var def = ObstacleCatalog.Get(o.TypeId);
            double era = ObstacleCatalog.EraMultiplier[ResearchState.Era(s.Account.HqLevel) - 1];
            long gold = (long)(def.Gold * era);
            if (s.Balance("gold") < gold) return "INSUFFICIENT";
            s.Balances["gold"] = s.Balance("gold") - gold;
            o.Reward = (long)(def.Amount * era);
            o.ClearAt = now + def.Seconds;
            return null;
        }

        public bool Covers(int x, int y, int size)
        {
            foreach (var o in Items.Values)
                if (Touches(o.X, o.Y, ObstacleCatalog.Get(o.TypeId).Size, x, y, size)) return true;
            return false;
        }

        static bool Touches(int ax, int ay, int a, int bx, int by, int b) => ax < bx + b && bx < ax + a && ay < by + b && by < ay + a;

        /// <summary>Puts one on a free spot at least a cell away from buildings and roads, if the 3% limit allows it.</summary>
        void Grow(IslandState s, ObstacleDef def, int inner = 0)
        {
            int cells = Cells + def.Size * def.Size;
            if (cells > Land.Steps[s.Land.Step].ObstacleCells) return;
            var nest = s.Buildings.Find(b => b.TypeId == TutorialPresenter.NestType);
            for (int i = 0; i < Tries; i++)
            {
                // One free cell on every side also keeps it off the edge of the land.
                int room = s.Land.Grid - def.Size - 1;
                int x = s.Land.Min + 1 + Next(room), y = s.Land.Min + 1 + Next(room);
                if (inner != 0 && Touches((BuildingCatalog.IslandSize - inner) / 2, (BuildingCatalog.IslandSize - inner) / 2, inner, x, y, def.Size)) continue;
                // The herd lives left of its nest.
                if (nest != null && Touches(nest.X - 6, nest.Y - 1, 6, x, y, def.Size)) continue;
                if (CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, def.Size + 2, x - 1, y - 1, Core.Text.Lang.Vi) != null) continue;
                Items["OB" + ++Count] = new Obstacle { TypeId = def.Id, X = x, Y = y };
                return;
            }
        }

        long Wait() => ObstacleCatalog.RegrowMin + Next(ObstacleCatalog.RegrowMax - ObstacleCatalog.RegrowMin + 1);

        int Next(int sides)
        {
            ulong z = unchecked((ulong)(Dice += (long)0x9E3779B97F4A7C15UL));
            z = unchecked((z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL);
            z = unchecked((z ^ (z >> 27)) * 0x94D049BB133111EBUL);
            return (int)((z ^ (z >> 31)) % (ulong)sides);
        }

        internal void Check()
        {
            IslandSnapshotCodec.Check(NextSpawnAt > 0 ? Count >= Items.Count : NextSpawnAt == 0 && Count == 0 && Items.Count == 0);
            foreach (var o in Items.Values)
                IslandSnapshotCodec.Check(o != null && ObstacleCatalog.Get(o.TypeId) is { } def && o.Reward >= 0 && o.ClearAt >= 0 &&
                    o.X >= 0 && o.Y >= 0 && o.X + def.Size <= BuildingCatalog.IslandSize && o.Y + def.Size <= BuildingCatalog.IslandSize);
        }
    }
}
