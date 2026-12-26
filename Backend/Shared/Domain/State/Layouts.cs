using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>Where everything stood when a layout was last in use.</summary>
    public sealed class LayoutPlan
    {
        /// <summary>Building id to the cell of its corner, x * island size + y.</summary>
        public readonly Dictionary<string, int> Buildings = new Dictionary<string, int>();
        /// <summary>Roads packed as base64: x, y, era of the material.</summary>
        public string Roads = "";
        /// <summary>Corner cell, as text, to the type of the decoration on it.</summary>
        public readonly Dictionary<string, string> Decor = new Dictionary<string, string>();
        /// <summary>Building id or decoration cell to its angle, 90, 180 or 270. Those facing the usual way are left out.</summary>
        public readonly Dictionary<string, int> Turns = new Dictionary<string, int>();

        internal bool Rub(string cell)
        {
            Turns.Remove(cell);
            return Decor.Remove(cell);
        }
    }

    /// <summary>
    /// Up to five ways to arrange one island (D03.21–26, D14.35): free, one in use, a day between two switches. The layout in use is
    /// the island itself, so moving a building edits it; the others are only drawings of the same buildings, roads and decorations.
    /// Nothing is ever lost or paid: what a drawing does not know, or what a rock now blocks, finds the nearest free place
    /// (buildings) or goes back to the store (roads, decorations). Without the server flag the drawings are kept but not used.
    /// </summary>
    public sealed partial class Layouts
    {
        public const string SaveEndpoint = "layout.save", ActivateEndpoint = "layout.activate", EditEndpoint = "layout.edit";
        const int Away = -10000, Size = BuildingCatalog.IslandSize;

        /// <summary>Slot number to its drawing. The one in use has none.</summary>
        public readonly Dictionary<string, LayoutPlan> Plans = new Dictionary<string, LayoutPlan>();
        public int Active = 1;
        public long SwitchedAt;
        public bool Enabled { get; internal set; }

        internal bool HasTurns => Plans.Values.Any(plan => plan.Turns.Count != 0);

        internal bool IsDefault => Active == 1 && SwitchedAt == 0 && Plans.Count == 0;

        internal static bool Handles(string endpoint) => endpoint is SaveEndpoint or ActivateEndpoint or EditEndpoint;

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!Enabled || !s.Account.TutorialDone || s.Wild.NextSpawnAt == 0) return "FEATURE_LOCKED";
            int slot = target?.Length == 1 ? target[0] - '0' : 0;
            if (slot < 1 || slot > UnlockHq.Length || slot == Active) return "TARGET_INVALID";
            if (s.Account.HqLevel < UnlockHq[slot - 1]) return "HQ_LOCKED";
            s.Roads.AdoptStarterPath(s);
            if (endpoint == SaveEndpoint)
            {
                Plans[target] = Draw(s);
                return null;
            }
            if (!Plans.TryGetValue(target, out var plan)) return "TARGET_INVALID";
            if (endpoint == EditEndpoint) return Edit(s, plan, payload);
            if (SwitchedAt != 0 && now < SwitchedAt + Cooldown) return "LAYOUT_COOLDOWN";
            var old = Draw(s);
            if (!Arrange(s, plan)) return "CELL_OCCUPIED";
            Plans[Active.ToString(System.Globalization.CultureInfo.InvariantCulture)] = old;
            Plans.Remove(target);
            Active = slot;
            SwitchedAt = now;
            return null;
        }

        /// <summary>
        /// Changes a drawing: free, any time (D03-Detail §3). "building=B&amp;x=1&amp;y=2" moves a building, "road=1,2;1,3&amp;on=1" draws or
        /// rubs out roads, "decor=T&amp;x=1&amp;y=2" draws a decoration and "decor=&amp;x=1&amp;y=2" rubs one out. Never more than the player owns.
        /// </summary>
        static string Edit(IslandState s, LayoutPlan plan, string payload)
        {
            string[] parts = (payload ?? "").Split('&');
            if (parts.Length == 2 && parts[0].StartsWith("road=", StringComparison.Ordinal) && (parts[1] is "on=0" or "on=1"))
                return Pave(s, plan, Roads.Parse(parts[0].Substring("road=".Length)), parts[1] == "on=1");
            if (parts.Length != 3 || !Coordinate(parts[1], "x=", out int x) || !Coordinate(parts[2], "y=", out int y)) return "TARGET_INVALID";
            if (parts[0].StartsWith("decor=", StringComparison.Ordinal)) return Decorate(s, plan, parts[0].Substring("decor=".Length), x, y);
            if (!parts[0].StartsWith("building=", StringComparison.Ordinal)) return "TARGET_INVALID";
            var moved = s.Building(parts[0].Substring("building=".Length));
            if (moved == null) return "NOT_OWNED";
            int size = Footprint(moved);
            if (Blocked(s, plan, size, x, y, moved)) return "CELL_OCCUPIED";

            // Drawn roads and decorations give way; on a switch they are in the store.
            plan.Buildings[moved.Id] = x * Size + y;
            Write(plan, Read(plan).Where(tile => !Overlap(x, y, size, tile.X, tile.Y, 1)));
            foreach (var (key, at, own) in Pieces(plan))
                if (Overlap(x, y, size, at.X, at.Y, own)) plan.Rub(key);
            return null;
        }

        static string Pave(IslandState s, LayoutPlan plan, List<(int X, int Y)> cells, bool on)
        {
            if (cells == null) return "TARGET_INVALID";
            var tiles = Read(plan).ToList();
            foreach (var (x, y) in cells)
            {
                int known = tiles.FindIndex(tile => tile.X == x && tile.Y == y);
                if (on == known >= 0) return on ? "CELL_OCCUPIED" : "NOT_OWNED";
                if (!on)
                {
                    tiles.RemoveAt(known);
                    continue;
                }
                if (Blocked(s, plan, 1, x, y, null) || Pieces(plan).Any(piece => Overlap(x, y, 1, piece.At.X, piece.At.Y, piece.Size))) return "CELL_OCCUPIED";
                int era = Roads.Prices.Length; // the best material not in the drawing yet
                while (era > 0 && s.Roads.Stored[era - 1] + s.Roads.Tiles.Values.Count(e => e == era) <= tiles.Count(tile => tile.Era == era)) era--;
                if (era == 0) return "INSUFFICIENT";
                tiles.Add((x, y, era));
            }
            Write(plan, tiles);
            return null;
        }

        static string Decorate(IslandState s, LayoutPlan plan, string type, int x, int y)
        {
            if (type.Length == 0) return plan.Rub(Roads.Key(x, y)) ? null : "NOT_OWNED";
            int size = Decorations.Get(type)?.Size ?? 0;
            if (size == 0) return "TARGET_INVALID";
            if (Blocked(s, plan, size, x, y, null) || Read(plan).Any(tile => Overlap(x, y, size, tile.X, tile.Y, 1)) ||
                Pieces(plan).Any(piece => Overlap(x, y, size, piece.At.X, piece.At.Y, piece.Size))) return "CELL_OCCUPIED";
            int owned = s.Decor.Stored.GetValueOrDefault(type) + s.Decor.Items.Values.Count(item => item.TypeId == type);
            if (plan.Decor.Values.Count(other => other == type) >= owned) return "INSUFFICIENT";
            plan.Decor[Roads.Key(x, y)] = type;
            return null;
        }

        /// <summary>Off the open land, on a rock or tree, or on a drawn building.</summary>
        static bool Blocked(IslandState s, LayoutPlan plan, int size, int x, int y, BuildingState moved)
        {
            if (x < s.Land.Min || y < s.Land.Min || x + size > s.Land.Max || y + size > s.Land.Max || s.Wild.Covers(x, y, size)) return true;
            foreach (var b in s.Buildings)
                if (b != moved && plan.Buildings.TryGetValue(b.Id, out int cell) && Overlap(x, y, size, cell / Size, cell % Size, Footprint(b))) return true;
            return false;
        }

        static bool Overlap(int x, int y, int size, int left, int top, int side) => x < left + side && left < x + size && y < top + side && top < y + size;

        static IEnumerable<(int X, int Y, int Era)> Read(LayoutPlan plan)
        {
            byte[] road = Convert.FromBase64String(plan.Roads);
            for (int i = 0; i < road.Length; i += 3) yield return (road[i], road[i + 1], road[i + 2]);
        }

        static void Write(LayoutPlan plan, IEnumerable<(int X, int Y, int Era)> tiles) =>
            plan.Roads = Convert.ToBase64String(tiles.SelectMany(tile => new[] { (byte)tile.X, (byte)tile.Y, (byte)tile.Era }).ToArray());

        static List<(string Key, (int X, int Y) At, int Size)> Pieces(LayoutPlan plan) => plan.Decor.Select(piece =>
        {
            string[] cell = piece.Key.Split(':');
            return (piece.Key, (int.Parse(cell[0]), int.Parse(cell[1])), Decorations.Get(piece.Value).Size);
        }).ToList();

        static bool Coordinate(string part, string key, out int value)
        {
            value = 0;
            return part.StartsWith(key, StringComparison.Ordinal) &&
                int.TryParse(part.Substring(key.Length), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out value) && value < Size;
        }

        static LayoutPlan Draw(IslandState s)
        {
            var plan = new LayoutPlan();
            foreach (var b in s.Buildings)
            {
                plan.Buildings[b.Id] = b.X * Size + b.Y;
                if (b.Rotation != 0) plan.Turns[b.Id] = b.Rotation;
            }
            var bytes = new List<byte>(s.Roads.Tiles.Count * 3);
            foreach (var (key, era) in s.Roads.Tiles)
            {
                string[] cell = key.Split(':');
                bytes.Add(byte.Parse(cell[0]));
                bytes.Add(byte.Parse(cell[1]));
                bytes.Add((byte)era);
            }
            plan.Roads = Convert.ToBase64String(bytes.ToArray());
            foreach (var (id, item) in s.Decor.Items)
            {
                string cell = Roads.Key(item.X, item.Y);
                plan.Decor[cell] = item.TypeId;
                if (s.Decor.Turns.TryGetValue(id, out int angle)) plan.Turns[cell] = angle;
            }
            return plan;
        }

        /// <summary>Lays the island out as drawn, or leaves it untouched when a building has nowhere to go.</summary>
        static bool Arrange(IslandState s, LayoutPlan plan)
        {
            var before = s.Buildings.Select(b => (b.X, b.Y)).ToArray();
            var tiles = s.Roads.Tiles.ToArray();
            var items = s.Decor.Items.ToArray();
            s.Roads.Tiles.Clear();
            s.Decor.Items.Clear();
            foreach (var b in s.Buildings) (b.X, b.Y) = (Away, Away);
            var homeless = new List<int>();
            for (int i = 0; i < s.Buildings.Count; i++)
            {
                var b = s.Buildings[i];
                if (!plan.Buildings.TryGetValue(b.Id, out int cell) || !Fits(s, Footprint(b), cell / Size, cell % Size)) homeless.Add(i);
                else (b.X, b.Y) = (cell / Size, cell % Size);
            }
            foreach (int i in homeless)
            {
                var b = s.Buildings[i];
                var (wantX, wantY) = plan.Buildings.TryGetValue(b.Id, out int cell) ? (cell / Size, cell % Size) : before[i];
                if (!CatalogPresenter.NearestFree(s, BuildingCatalog.P1, Footprint(b), wantX, wantY, out int x, out int y))
                {
                    for (int k = 0; k < before.Length; k++) (s.Buildings[k].X, s.Buildings[k].Y) = before[k];
                    foreach (var (key, era) in tiles) s.Roads.Tiles[key] = era;
                    foreach (var (id, item) in items) s.Decor.Items[id] = item;
                    return false;
                }
                (b.X, b.Y) = (x, y);
            }

            foreach (var b in s.Buildings)
                if (plan.Buildings.ContainsKey(b.Id)) b.Rotation = plan.Turns.GetValueOrDefault(b.Id);
            s.Decor.Turns.Clear();

            int[] stored = s.Roads.Stored;
            foreach (var (_, era) in tiles) stored[era - 1]++;
            byte[] road = Convert.FromBase64String(plan.Roads);
            for (int i = 0; i < road.Length; i += 3)
            {
                int era = stored[road[i + 2] - 1] > 0 ? road[i + 2] : Array.FindLastIndex(stored, n => n > 0) + 1;
                if (era == 0) break;
                if (!Fits(s, 1, road[i], road[i + 1])) continue;
                s.Roads.Tiles[Roads.Key(road[i], road[i + 1])] = era;
                stored[era - 1]--;
            }

            var kept = s.Decor.Stored;
            var spare = items.ToLookup(i => i.Value.TypeId, i => i.Key).ToDictionary(g => g.Key, g => new Queue<string>(g));
            foreach (var (_, item) in items) kept[item.TypeId] = kept.GetValueOrDefault(item.TypeId) + 1;
            foreach (var (key, type) in plan.Decor)
            {
                string[] cell = key.Split(':');
                int x = int.Parse(cell[0]), y = int.Parse(cell[1]);
                if (kept.GetValueOrDefault(type) == 0 || !Fits(s, Decorations.Get(type).Size, x, y)) continue;
                string id = spare.TryGetValue(type, out var ids) && ids.Count > 0 ? ids.Dequeue() : "DC" + ++s.Decor.Count;
                s.Decor.Items[id] = new Decoration { TypeId = type, X = x, Y = y };
                s.Decor.Turn(id, plan.Turns.GetValueOrDefault(key));
                if (--kept[type] == 0) kept.Remove(type);
            }
            return true;
        }

        static int Footprint(BuildingState b) => BuildingCatalog.P1.Get(b.TypeId)?.Footprint ?? 3;

        static bool Fits(IslandState s, int size, int x, int y) =>
            CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, size, x, y, Core.Text.Lang.Vi) == null;

        internal void Check()
        {
            IslandSnapshotCodec.Check(Active >= 1 && Active <= UnlockHq.Length && SwitchedAt >= 0);
            foreach (var (slot, plan) in Plans)
            {
                IslandSnapshotCodec.Check(slot.Length == 1 && slot[0] >= '1' && slot[0] - '0' <= UnlockHq.Length && slot[0] - '0' != Active);
                foreach (int cell in plan.Buildings.Values) IslandSnapshotCodec.Check(cell >= 0 && cell < Size * Size);
                byte[] road = new byte[(plan.Roads ?? "").Length];
                IslandSnapshotCodec.Check(Convert.TryFromBase64String(plan.Roads ?? "", road, out int length) && length % 3 == 0);
                for (int i = 0; i < length; i += 3)
                    IslandSnapshotCodec.Check(road[i] < Size && road[i + 1] < Size && road[i + 2] >= 1 && road[i + 2] <= Roads.Prices.Length);
                foreach (var (key, type) in plan.Decor)
                {
                    string[] cell = key.Split(':');
                    IslandSnapshotCodec.Check(Decorations.Get(type) != null && cell.Length == 2 && int.TryParse(cell[0], out int x) &&
                        int.TryParse(cell[1], out int y) && x >= 0 && y >= 0 && x < Size && y < Size && key == Roads.Key(x, y));
                }
                foreach (var (key, angle) in plan.Turns)
                    IslandSnapshotCodec.Check(IslandLayout.IsTurn(angle) && (plan.Buildings.ContainsKey(key) || plan.Decor.ContainsKey(key)));
            }
        }
    }
}
