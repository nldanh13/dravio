using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    public sealed class DecorDef
    {
        public readonly string Id;
        public readonly int Size, Gold, Hq;

        public DecorDef(string id, int size, int gold, int hq)
        {
            Id = id; Size = size; Gold = gold; Hq = hq;
        }
    }

    public sealed class Decoration
    {
        public string TypeId;
        public int X, Y;
    }

    /// <summary>
    /// Flowers, trees, lanterns, statues, flags and stones (D03.27–29, D19-Detail §2.4): looks only, no stats and no limit but the
    /// land. Gold once for each piece; one that is put away is placed again for nothing. They open together with the roads.
    /// Without the server flag none can be bought; those already owned can still be moved, put away and placed again.
    /// </summary>
    public sealed partial class Decorations
    {
        public const string PlaceEndpoint = "decor.place", MoveEndpoint = "decor.move", StoreEndpoint = "decor.store";

        public readonly Dictionary<string, Decoration> Items = new Dictionary<string, Decoration>();
        /// <summary>Pieces put away, by type. Types with none are left out.</summary>
        public readonly Dictionary<string, int> Stored = new Dictionary<string, int>();
        /// <summary>Pieces that do not face the usual way, to their angle: 90, 180 or 270.</summary>
        public readonly Dictionary<string, int> Turns = new Dictionary<string, int>();
        internal int Count;
        public bool Enabled { get; internal set; }

        internal bool IsDefault => Count == 0;

        public static DecorDef Get(string id) => Array.Find(All, d => d.Id == id);

        internal static bool Handles(string endpoint) => endpoint is PlaceEndpoint or MoveEndpoint or StoreEndpoint;

        public bool Covers(int x, int y, int size, string ignoreId = null)
        {
            foreach (var (id, item) in Items)
            {
                int own = Get(item.TypeId).Size;
                if (id != ignoreId && item.X < x + size && x < item.X + own && item.Y < y + size && y < item.Y + own) return true;
            }
            return false;
        }

        internal string Execute(IslandState s, string endpoint, string target, string payload)
        {
            if (!s.Account.TutorialDone || s.Wild.NextSpawnAt == 0) return "FEATURE_LOCKED";
            if (endpoint == PlaceEndpoint) return Place(s, target, payload);
            if (string.IsNullOrEmpty(target) || !Items.TryGetValue(target, out var item)) return "NOT_OWNED";
            if (endpoint == StoreEndpoint)
            {
                Stored[item.TypeId] = Kept(item.TypeId) + 1;
                Items.Remove(target);
                Turns.Remove(target);
                return null;
            }
            if (!IslandLayout.Spot(payload, Turns.GetValueOrDefault(target), out int x, out int y, out int turn)) return "TARGET_INVALID";
            if (Blocked(s, Get(item.TypeId), x, y, target)) return "CELL_OCCUPIED";
            (item.X, item.Y) = (x, y);
            Turn(target, turn);
            return null;
        }

        /// <summary>One of <paramref name="type"/> from those put away, or a new one for gold.</summary>
        string Place(IslandState s, string type, string payload)
        {
            var def = Get(type);
            if (def == null || !IslandLayout.Spot(payload, 0, out int x, out int y, out int turn)) return "TARGET_INVALID";
            int kept = Kept(type);
            if (kept == 0 && !Enabled) return "FEATURE_LOCKED";
            if (kept == 0 && s.Account.HqLevel < def.Hq) return "HQ_LOCKED";
            if (Blocked(s, def, x, y, null)) return "CELL_OCCUPIED";
            if (kept == 0)
            {
                if (s.Balance("gold") < def.Gold) return "INSUFFICIENT";
                s.Balances["gold"] = s.Balance("gold") - def.Gold;
            }
            else if (kept == 1) Stored.Remove(type);
            else Stored[type] = kept - 1;
            string id = "DC" + ++Count;
            Items[id] = new Decoration { TypeId = type, X = x, Y = y };
            Turn(id, turn);
            return null;
        }

        internal void Turn(string id, int angle)
        {
            if (angle == 0) Turns.Remove(id);
            else Turns[id] = angle;
        }

        int Kept(string type) => Stored.TryGetValue(type, out int n) ? n : 0;

        static bool Blocked(IslandState s, DecorDef def, int x, int y, string ignoreId) =>
            CatalogPresenter.PlaceBlock(s, BuildingCatalog.P1, def.Size, x, y, Core.Text.Lang.Vi, ignoreId) != null;

        internal void Check()
        {
            IslandSnapshotCodec.Check(Count >= Items.Count);
            foreach (var item in Items.Values)
                IslandSnapshotCodec.Check(item != null && Get(item.TypeId) is { } def && item.X >= 0 && item.Y >= 0 &&
                    item.X + def.Size <= BuildingCatalog.IslandSize && item.Y + def.Size <= BuildingCatalog.IslandSize);
            foreach (var (id, angle) in Turns) IslandSnapshotCodec.Check(Items.ContainsKey(id) && IslandLayout.IsTurn(angle));
            foreach (var (type, n) in Stored) IslandSnapshotCodec.Check(Get(type) != null && n > 0);
        }
    }
}
