using System;
using System.Collections.Generic;
using System.Globalization;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Roads the player lays cell by cell (D03-Detail §3): gold for each new cell, no builder, done at once. A removed cell is
    /// kept and laid again for free; an older material becomes the one of the current era at half the price.
    /// They open once the first journey has taught paving, and take over its five cells.
    /// </summary>
    public sealed partial class Roads
    {
        public const string PlaceEndpoint = JourneyPresenter.Road, RemoveEndpoint = "island.remove_road";
        public const int MaxCells = 64;

        /// <summary>Era of the material under "x:y".</summary>
        public readonly Dictionary<string, int> Tiles = new Dictionary<string, int>();
        /// <summary>Removed cells by era of their material, first era first.</summary>
        public readonly int[] Stored = new int[Prices.Length];

        internal bool IsDefault
        {
            get
            {
                if (Tiles.Count != 0) return false;
                foreach (int n in Stored) if (n != 0) return false;
                return true;
            }
        }

        internal static string Key(int x, int y) => FormattableString.Invariant($"{x}:{y}");

        public bool Covers(int x, int y) => Tiles.Count != 0 && Tiles.ContainsKey(Key(x, y));

        internal string Execute(IslandState s, string endpoint, string payload)
        {
            // Rocks and roads open together; the save of the roads comes after theirs.
            if (!s.Account.TutorialDone || s.Wild.NextSpawnAt == 0) return "FEATURE_LOCKED";
            var cells = Parse(payload);
            if (cells == null) return "TARGET_INVALID";
            AdoptStarterPath(s);
            return endpoint == RemoveEndpoint ? Remove(cells) : Place(s, cells);
        }

        string Place(IslandState s, List<(int X, int Y)> cells)
        {
            int era = ResearchState.Era(s.Account.HqLevel), added = 0, renewed = 0;
            foreach (var (x, y) in cells)
                if (Tiles.TryGetValue(Key(x, y), out int old))
                {
                    if (old >= era) return "CELL_OCCUPIED";
                    renewed++;
                }
                else if (CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, 1, x, y, Core.Text.Lang.Vi) != null) return "CELL_OCCUPIED";
                else added++;
            int kept = 0;
            foreach (int n in Stored) kept += n;
            long gold = ((long)Math.Max(0, added - kept) * 2 + renewed) * Prices[era - 1] / 2;
            if (s.Balance("gold") < gold) return "INSUFFICIENT";
            s.Balances["gold"] = s.Balance("gold") - gold;
            foreach (var (x, y) in cells)
            {
                string key = Key(x, y);
                int material = era;
                if (!Tiles.ContainsKey(key))
                {
                    int best = Array.FindLastIndex(Stored, n => n > 0);
                    if (best >= 0) { Stored[best]--; material = best + 1; }
                }
                Tiles[key] = material;
            }
            return null;
        }

        string Remove(List<(int X, int Y)> cells)
        {
            foreach (var (x, y) in cells)
                if (!Covers(x, y)) return "NOT_OWNED";
            foreach (var (x, y) in cells)
            {
                string key = Key(x, y);
                Stored[Tiles[key] - 1]++;
                Tiles.Remove(key);
            }
            return null;
        }

        /// <summary>The five cells of the first journey were saved as flags. From here on they are like any other.</summary>
        internal void AdoptStarterPath(IslandState s)
        {
            var flags = new List<string>();
            foreach (string flag in s.Account.TutorialFlags)
                if (flag.StartsWith("road:", StringComparison.Ordinal)) flags.Add(flag);
            foreach (string flag in flags)
            {
                Tiles[flag.Substring(5)] = 1;
                s.Account.TutorialFlags.Remove(flag);
            }
        }

        /// <summary>"x,y;x,y": 1 to 64 different cells, or null.</summary>
        internal static List<(int X, int Y)> Parse(string payload)
        {
            string[] parts = (payload ?? "").Split(';');
            if (parts.Length > MaxCells) return null;
            var cells = new List<(int X, int Y)>();
            foreach (string part in parts)
            {
                string[] pair = part.Split(',');
                if (pair.Length != 2 || !Number(pair[0], out int x) || !Number(pair[1], out int y) || cells.Contains((x, y))) return null;
                cells.Add((x, y));
            }
            return cells;
        }

        static bool Number(string text, out int n) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n < BuildingCatalog.IslandSize;

        internal void Check()
        {
            foreach (int n in Stored) IslandSnapshotCodec.Check(n >= 0);
            foreach (var (key, era) in Tiles)
            {
                string[] pair = key.Split(':');
                IslandSnapshotCodec.Check(era >= 1 && era <= Prices.Length && pair.Length == 2 &&
                    Number(pair[0], out int x) && Number(pair[1], out int y) && key == Key(x, y));
            }
        }
    }
}
