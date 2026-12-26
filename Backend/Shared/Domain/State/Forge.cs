using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>What one P2 piece rolled when it was made, and the gems in it (null = empty socket).</summary>
    public sealed class GearMake
    {
        public readonly Dictionary<string, int> Substats = new Dictionary<string, int>(StringComparer.Ordinal);
        public string[] Gems = Array.Empty<string>();
    }

    /// <summary>
    /// P2 gear (D05-Detail §9, S28, S35): recipes from Uncommon to Epic, random lines rolled once by the server, gems,
    /// and three pieces into one of the next rarity. The pieces are ordinary gear, so wearing and enhancing stay the same.
    /// </summary>
    public sealed partial class Forge
    {
        public const string SocketEndpoint = "UI_gear_view_socket", UnsocketEndpoint = "UI_gear_view_unsocket",
            UpgradeEndpoint = "UI_gear_view_rarity_upgrade", UnlockEndpoint = "blueprint.unlock", ClaimEndpoint = "forge.claim";
        public const int MaxCritical = 35; // D13-Detail §4
        /// <summary>D05-Detail §2: gems that count on a dragon, per piece and by the rarity of the dragon.</summary>
        static readonly int[] DragonSockets = { 1, 1, 2, 2, 3, 3, 3 };

        /// <summary>Whether something new can be made. What a player already has keeps working.</summary>
        public bool Enabled { get; internal set; }
        /// <summary>Lines and gems by gear id. Every P2 piece has an entry, no P1 piece has one.</summary>
        public readonly Dictionary<string, GearMake> Makes = new Dictionary<string, GearMake>(StringComparer.Ordinal);

        internal bool IsDefault => Makes.Count == 0;

        internal static GearDef Def(string id) => Array.Find(Defs, d => d.Id == id);
        internal static ItemDef Item(string id) => Array.Find(Items, i => i.Id == id);
        static RecipeDef RecipeOf(string payload) => Array.Find(Recipes, r => r.Id == Value(payload, "recipe_id"));

        static GearDef Gear(string id, Text2 name, string slot, string rarity, int level, string stat, int value, bool percent,
            int sockets, int lines, string[] options, string[] families) => new GearDef
        {
            Id = id, Name = name, Slot = slot, Rarity = rarity, MinLevel = level, Stat = stat, BaseValue = value, Percent = percent,
            Sockets = sockets, Substats = lines, SubstatOptions = options, Families = families, EnhanceStepPct = Steps,
        };

        static RecipeDef Recipe(string id, string gear, long gold, int batch, int hq, bool blueprint, params (string, int)[] inputs) => new RecipeDef
        {
            Id = id, Station = BuildingCatalog.Hq, Inputs = inputs, Gold = gold, OutGear = gear, OutQty = 1,
            BatchMax = batch, RequiredHq = hq, RandomSubstats = true, NeedsBlueprint = blueprint,
        };

        internal static bool Handles(string endpoint, string payload) =>
            endpoint is SocketEndpoint or UnsocketEndpoint or UpgradeEndpoint or UnlockEndpoint or ClaimEndpoint ||
            endpoint == CraftPresenter.ConfirmEndpoint && RecipeOf(payload) != null;

        public static string WeeklyKey(IslandState s) => WeeklyId + "@" + s.Quests.WeekId;
        public static bool Advanced(IslandState s) => s.Quests.Claimed.ContainsKey(AdvancedId);

        /// <summary>The sum of one stat over the lines and working gems of everything the dragon wears.</summary>
        internal int Total(IslandState s, DragonState d, string stat)
        {
            if (Makes.Count == 0) return 0;
            int sum = 0, open = DragonSockets[SpeciesCatalog.RarityIndex(d.Rarity)];
            foreach (var item in s.Gear)
            {
                if (item.DragonId != d.Id || !Makes.TryGetValue(item.Id, out var make) ||
                    GearPresenter.EquipBlock(d, Def(item.DefId), Core.Text.Lang.Vi) != null) continue;
                sum += make.Substats.GetValueOrDefault(stat);
                foreach (string gem in make.Gems.Take(open))
                    if (gem != null && Gems[gem].stat == stat) sum += Gems[gem].percent;
            }
            return sum;
        }

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now, FakeReceipt r, Func<int, int> draw)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            // A gem can always be taken out again.
            if (endpoint == UnsocketEndpoint) return Socket(s, payload, r, false);
            if (!Enabled) return "FEATURE_LOCKED";
            switch (endpoint)
            {
                case SocketEndpoint: return Socket(s, payload, r, true);
                case UpgradeEndpoint: return Upgrade(s, payload, r, draw);
                case UnlockEndpoint: return Unlock(s, r, now);
                case ClaimEndpoint: return Claim(s, target, r, now);
                default: return Craft(s, payload, r, draw);
            }
        }

        string Craft(IslandState s, string payload, FakeReceipt r, Func<int, int> draw)
        {
            var recipe = RecipeOf(payload);
            if (s.Account.HqLevel < recipe.RequiredHq || recipe.NeedsBlueprint && !Advanced(s)) return "FEATURE_LOCKED";
            if (Value(payload, "preview_id") != CraftPresenter.LocalPreviewId) return "PREVIEW_EXPIRED";
            if (!int.TryParse(Value(payload, "quantity"), out int count) || count < 1 || count > recipe.BatchMax) return "INVALID_QUANTITY";
            if (CraftPresenter.Craftable(s, recipe) < count) return "INSUFFICIENT";
            foreach (var (id, need) in recipe.Inputs) r.ItemDelta[id] = -(long)need * count;
            r.BalanceDelta["gold"] = -recipe.Gold * count;
            for (int i = 0; i < count; i++)
            {
                var item = new GearState { Id = "G_" + r.RequestId + "_" + i, DefId = recipe.OutGear };
                r.NewGear.Add(item);
                Makes[item.Id] = Roll(new GearMake(), Def(item.DefId), draw);
            }
            r.CraftRecipe = recipe.Id;
            r.CraftQty = count;
            return null;
        }

        /// <summary>Fills the free lines: each stat once, all equally likely, and 2, 3 or 4% at 60, 30 and 10 in a hundred.</summary>
        static GearMake Roll(GearMake make, GearDef def, Func<int, int> draw)
        {
            while (make.Substats.Count < def.Substats)
            {
                var left = Array.FindAll(def.SubstatOptions, o => !make.Substats.ContainsKey(o));
                int luck = draw(10);
                make.Substats[left[draw(left.Length)]] = luck < 6 ? 2 : luck < 9 ? 3 : 4;
            }
            Array.Resize(ref make.Gems, def.Sockets);
            return make;
        }

        string Socket(IslandState s, string payload, FakeReceipt r, bool insert)
        {
            var item = s.GearById(Value(payload, "gear_id"));
            if (item == null) return "NOT_OWNED";
            var wearer = s.Dragon(item.DragonId);
            if (wearer != null && (wearer.Evolving || DragonPresenter.Reserved(wearer))) return "BUSY";
            if (!Makes.TryGetValue(item.Id, out var make) || !int.TryParse(Value(payload, "socket"), out int at) ||
                at < 0 || at >= make.Gems.Length) return "SOCKET_CAP";
            if (!insert)
            {
                if (make.Gems[at] == null) return "SOCKET_EMPTY";
                r.ItemDelta[make.Gems[at]] = 1;
                make.Gems[at] = null;
                return null;
            }
            if (wearer != null && at >= DragonSockets[SpeciesCatalog.RarityIndex(wearer.Rarity)]) return "SOCKET_CAP";
            if (make.Gems[at] != null) return "SOCKET_OCCUPIED";
            string gem = Value(payload, "gem");
            if (gem == null || !Gems.ContainsKey(gem) || s.Inventory.GetValueOrDefault(gem) < 1) return "ITEM_MISSING";
            r.ItemDelta[gem] = -1;
            make.Gems[at] = gem;
            return null;
        }

        /// <summary>The kept piece stays itself (D19.17): same id and lines, the best enhancement of the three, and room for new lines.</summary>
        string Upgrade(IslandState s, string payload, FakeReceipt r, Func<int, int> draw)
        {
            var kept = s.GearById(Value(payload, "gear_id"));
            var others = (Value(payload, "with") ?? "").Split(',').Select(s.GearById).ToArray();
            if (kept == null || others.Contains(null)) return "NOT_OWNED";
            var all = others.Append(kept).ToArray();
            var def = GearCatalog.P1.Get(kept.DefId);
            string result = Value(payload, "output");
            if (all.Length != 3 || all.Distinct().Count() != 3 || !Paths.TryGetValue(kept.DefId, out var outputs) || Array.IndexOf(outputs, result) < 0)
                return "GEAR_RECIPE_INVALID";
            foreach (var other in others)
            {
                var same = GearCatalog.P1.Get(other.DefId);
                if (same.Slot != def.Slot || same.Rarity != def.Rarity) return "GEAR_RECIPE_INVALID";
            }
            if (Array.Exists(all, g => g.DragonId != null)) return "GEAR_ALREADY_EQUIPPED";
            foreach (var item in all)
            {
                if (!Makes.TryGetValue(item.Id, out var old)) continue;
                foreach (string gem in old.Gems)
                    if (gem != null) r.ItemDelta[gem] = r.ItemDelta.GetValueOrDefault(gem) + 1;
                Array.Clear(old.Gems, 0, old.Gems.Length);
            }
            var best = all.OrderByDescending(g => g.Enhance).ThenByDescending(g => g.Fails).First();
            (kept.DefId, kept.Enhance, kept.Fails) = (result, best.Enhance, best.Fails);
            foreach (var other in others)
            {
                s.Gear.Remove(other);
                Makes.Remove(other.Id);
            }
            if (!Makes.TryGetValue(kept.Id, out var make)) make = Makes[kept.Id] = new GearMake();
            Roll(make, Def(result), draw);
            return null;
        }

        static string Unlock(IslandState s, FakeReceipt r, long now)
        {
            if (Advanced(s)) return "ALREADY_CLAIMED";
            if (s.Account.HqLevel < AdvancedHq) return "FEATURE_LOCKED";
            if (s.Inventory.GetValueOrDefault(BlueprintItem) < 1) return "ITEM_MISSING";
            r.ItemDelta[BlueprintItem] = -1;
            s.Quests.Claimed[AdvancedId] = now;
            return null;
        }

        static string Claim(IslandState s, string target, FakeReceipt r, long now)
        {
            if (target != WeeklyId && target != BlueprintId) return "TARGET_INVALID";
            bool weekly = target == WeeklyId;
            string key = weekly ? WeeklyKey(s) : BlueprintId;
            if (s.Quests.Claimed.ContainsKey(key)) return "ALREADY_CLAIMED";
            if (weekly ? s.Quests.Weekly.GetValueOrDefault("daily_complete") < WeeklyDays
                : s.Account.HqLevel < BlueprintHq || s.Pve.FirstWins.Count < BlueprintWins) return "NOT_READY";
            s.Quests.Claimed[key] = now;
            if (!weekly) r.ItemDelta[BlueprintItem] = 1;
            else foreach (var (id, count) in WeeklyItems) r.ItemDelta[id] = count;
            return null;
        }

        internal void Check(IslandState s)
        {
            int pieces = 0;
            foreach (var item in s.Gear)
            {
                var def = Def(item.DefId);
                IslandSnapshotCodec.Check((def != null) == Makes.TryGetValue(item.Id, out var make));
                if (def == null) continue;
                pieces++;
                IslandSnapshotCodec.Check(make.Substats.Count == def.Substats && make.Gems != null && make.Gems.Length == def.Sockets &&
                    make.Substats.All(l => Array.IndexOf(def.SubstatOptions, l.Key) >= 0 && l.Value >= 2 && l.Value <= 4) &&
                    Array.TrueForAll(make.Gems, g => g == null || Gems.ContainsKey(g)));
            }
            IslandSnapshotCodec.Check(pieces == Makes.Count);
        }

        static string Value(string payload, string name)
        {
            foreach (string part in (payload ?? "").Split('&'))
                if (part.StartsWith(name + "=", StringComparison.Ordinal)) return part.Substring(name.Length + 1);
            return null;
        }
    }
}
