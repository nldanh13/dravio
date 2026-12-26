using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    // D15: a flight is a pinned path and four server timestamps. No per-frame position writes.
    public sealed class Expedition
    {
        public string Id, PoiId, Resource, StageId;
        public string[] DragonIds, Path;
        public long StartAt, ArriveAt, ReturnAt, HomeAt, Cargo;
        public int EnergyCost;
        /// <summary>What the island was given for this trip on top of its cargo: a first landing or a first ruin win.</summary>
        public string GiftId;
        public int Gift;
        public bool Won;
        public BattleOutcome Battle;
        internal bool Arrived, Loaded;
        internal int RateTenths;

        public string Phase(long now) => now >= HomeAt ? "completed" : now >= ReturnAt ? "returning"
            : now < ArriveAt ? "outbound" : "working";

        public long Gathered(long now) => now >= ReturnAt ? Cargo :
            Math.Min(Cargo, Math.Max(0, now - ArriveAt) * RateTenths / 36000);

        // ArriveAt stays pinned even when recalled en route, so the icon turns around where it was.
        // A skill can make the way home shorter than the way out, never longer.
        public float Progress(long now)
        {
            long elapsed = now < ReturnAt ? now - StartAt : HomeAt - now;
            return Math.Max(0f, Math.Min(1f, (float)elapsed / Math.Max(1, ArriveAt - StartAt)));
        }
    }

    public sealed class WorldState
    {
        public bool Enabled { get; internal set; }
        public readonly HashSet<string> Discovered = new HashSet<string>(StringComparer.Ordinal) { WorldMapPresenter.HomeId };
        public readonly List<Expedition> Missions = new List<Expedition>();
        public Expedition Preview, LastReturn;
        /// <summary>Ruin tiers already paid, by stage.</summary>
        public readonly HashSet<string> Cleared = new HashSet<string>(StringComparer.Ordinal);
        internal readonly Dictionary<string, long> Remaining = new Dictionary<string, long>(StringComparer.Ordinal);
        internal readonly Dictionary<string, long> RespawnAt = new Dictionary<string, long>(StringComparer.Ordinal);

        internal bool HasData => Preview != null || LastReturn != null || Missions.Count != 0 ||
            Discovered.Count > 1 || Remaining.Count != 0;
        internal bool HasGifts => Cleared.Count != 0 || LastReturn?.GiftId != null || Missions.Exists(m => m.GiftId != null);

        // Exclusive per-island deposits (D15 P2). Community deposits use a
        // different, shared ledger and must never be paid out here.
        public long Stock(string poiId, long now)
        {
            if (!Discovered.Contains(poiId)) return 0;
            long value = Available(poiId, now);
            foreach (var m in Missions)
                if (m.PoiId == poiId && !m.Loaded) value -= m.Gathered(now);
            return Math.Max(0, value);
        }

        internal long Available(string poiId, long now) =>
            Remaining.TryGetValue(poiId, out long amount) &&
            (!RespawnAt.TryGetValue(poiId, out long due) || now < due)
                ? amount : WorldCatalog.P2Preview.Get(poiId)?.Stock ?? 0;
    }

    public static class Expeditions
    {
        internal const string ScanStat = "resource_scan_range_tiles", SpeedStat = "expedition_travel_speed";
        const int EnergyPerHour = 8;
        const int MaxWork = 8 * 3600;
        public static int TeamLimit(int hq) => hq >= 10 ? 3 : 2;
        public static int Slots(int hq) => hq < 3 ? 0 : Math.Min(5, 1 + (hq - 3) / 5);
        public static bool Eligible(DragonState d, long now) =>
            d != null && PvePresenter.Ineligible(d, now) == null && d.Energy >= 40;

        public static bool CanGather(WorldPoi p) => p?.Type == "resource" && p.Tier >= 1 && p.Tier <= 8;
        /// <summary>Tiers 4+ require i-kp-tham-do (world_pois.requires_tech). Do not bypass the research gate.</summary>
        internal static bool IsOpen(IslandState s, WorldPoi p) => p.Tier < 4 || s.Research.Total(ScanStat) > 0;
        // Depleted sites by tier (D11-Detail §4.3); crystal is gathered at 1/24 of the usual speed.
        internal static int RespawnSeconds(int tier) => tier <= 2 ? 1800 : tier <= 4 ? 2700 : tier <= 6 ? 3600 : 7200;
        const int CrystalSlowdown = 24;

        /// <summary>A flight sees one tile around where it lands, the research adds more: deposits in sight need no scout of their own.</summary>
        static void Look(IslandState s, WorldPoi at)
        {
            int more = s.Research.Total(ScanStat);
            if (more == 0) return;
            foreach (var p in WorldCatalog.P2Preview.Pois)
                if (p.Type == "resource" && p.MinHq <= s.Account.HqLevel && Math.Max(Math.Abs(p.X - at.X), Math.Abs(p.Y - at.Y)) <= 1 + more)
                    s.World.Discovered.Add(p.Id);
        }
        public static string Encounter(string poiId) =>
            poiId == "POI_020" ? "PVE_005" : poiId == RuinId ? "PVE_013" : null;

        // Backend/Shared/tools/ruin-tiers.json. The first tier is the plain practice fight above.
        public const string RuinId = "POI_021";
        public static readonly (int Tier, string Stat, string StageId, int Gold)[] Ruins =
        {
            (2, "ruins_tier_2", "PVE_015", 1400), (3, "ruins_tier_3", "PVE_017", 1900), (4, "ruins_tier_4", "PVE_019", 2700),
        };
        internal static bool Holds(string poiId, string stageId) => stageId == Encounter(poiId) ||
            poiId == RuinId && Array.Exists(Ruins, r => r.StageId == stageId);

        static void Give(IslandState s, Expedition m, string id, int amount)
        {
            m.GiftId = id;
            m.Gift = amount;
            s.Balances[id] = checked(s.Balance(id) + amount);
        }

        static int Cost(long seconds) => (int)((seconds * EnergyPerHour + 3599) / 3600);

        static string Plan(IslandState s, long now, string poiId, string[] team, string mode, string stage, out Expedition flight)
        {
            flight = null;
            WorldState w = s.World;
            var map = WorldCatalog.P2Preview;
            WorldPoi poi = map.Get(poiId);
            int hq = s.Account.HqLevel;
            if (poi == null || poiId == WorldMapPresenter.HomeId) return "TARGET_INVALID";
            if (hq < poi.MinHq) return "FEATURE_LOCKED";
            if (mode == "gather" && !IsOpen(s, poi)) return "FEATURE_LOCKED";
            if (mode != WorldMapPresenter.MissionType(s, poi)) return "TARGET_INVALID";
            bool gather = mode == "gather", combat = mode == "combat";
            if (!combat) stage = null;
            else if (!Holds(poiId, stage)) return "TARGET_INVALID";
            else if (Array.Find(Ruins, r => r.StageId == stage) is { Stat: not null } ruin && s.Research.Total(ruin.Stat) == 0) return "FEATURE_LOCKED";
            if (team.Length == 0 || team.Length > (gather ? TeamLimit(hq) : combat ? PveCatalog.TeamMax : 1) ||
                new HashSet<string>(team, StringComparer.Ordinal).Count != team.Length) return "TARGET_INVALID";
            int gathering = 0;
            foreach (var m in w.Missions)
            {
                if (m.Resource != null)
                {
                    gathering++;
                    if (gather && m.PoiId == poiId && now < m.ReturnAt) return "BUSY";
                }
                else if (!gather && combat == (m.StageId != null)) return "BUSY";
            }
            if (gather && gathering >= Slots(hq)) return "BUSY";
            int energy = 100, capacity = 0, rate = 0;
            foreach (string id in team)
            {
                var d = s.Dragon(id);
                if (d == null) return "TARGET_INVALID";
                if (!Eligible(d, now)) return "BUSY";
                energy = Math.Min(energy, d.Energy);
                if (!gather) continue;
                capacity += d.Level * (20 + 20 * Genome.Stars(d, "cargo")) *
                    (10000 + Scrolls.Bonus(d, "cargo_bonus_pct", s.Research.Total("expedition_cargo"), poi.Resource)) / 100;
                rate += d.Level * (100 + 15 * (Genome.Stars(d, "gather") - 1)) *
                    (10000 + Scrolls.Bonus(d, "gather_speed_pct", s.Research.Total("gather_speed"), poi.Resource)) / 100;
            }
            rate /= 100; // summed in hundredths, so a research bonus rounds once for the whole team
            capacity /= 100;
            if (poi.Resource == "crystal") rate /= CrystalSlowdown;
            var path = WorldMapPresenter.Route(map, poiId, out double tiles);
            int speed = s.Research.Total(SpeedStat);
            long travel = (long)Math.Ceiling(tiles * 3600 / 30 * 100 / (100 + speed));
            long back = (long)Math.Ceiling(tiles * 3600 / 30 * 10000 / (10000 + Scrolls.ReturnBonus(s, team, speed)));
            long reserve = energy * 3600 / EnergyPerHour - travel - back;
            if (path == null || travel <= 0 || reserve < 0) return "TARGET_INVALID";
            long work = 0, cargo = 0;
            if (gather)
            {
                long target = Math.Min(w.Available(poiId, now), capacity);
                if (target <= 0 || rate <= 0) return "BUSY";
                work = Math.Min(Math.Min(MaxWork, reserve), (target * 36000 + rate - 1) / rate);
                cargo = Math.Min(target, work * rate / 36000);
                if (cargo <= 0) return "BUSY";
            }
            flight = new Expedition
            {
                PoiId = poiId, Path = path, DragonIds = team, Resource = gather ? poi.Resource : null,
                StageId = stage, RateTenths = rate, Cargo = cargo,
                StartAt = now, ArriveAt = now + travel, ReturnAt = now + travel + work,
                HomeAt = now + travel + work + back, EnergyCost = Cost(travel + work + back)
            };
            return null;
        }

        // Called after the session validates account, sequence and request ID.
        // Only server-owned quotes are confirmed; a client supplies no cargo, ETA or outcome.
        internal static string Execute(IslandState s, IslandRequest q, long now)
        {
            WorldState w = s.World;
            if (!w.Enabled || !s.Account.TutorialDone || s.Account.HqLevel < WorldCatalog.HqMin)
                return "FEATURE_LOCKED";
            if (q.Endpoint == "mission.preview")
            {
                var args = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string part in (q.Payload ?? "").Split('&'))
                {
                    int eq = part.IndexOf('=');
                    if (eq < 1 || eq == part.Length - 1) return "TARGET_INVALID";
                    string key = part.Substring(0, eq);
                    if (args.ContainsKey(key)) return "TARGET_INVALID";
                    args.Add(key, part.Substring(eq + 1));
                }
                string stage = args.TryGetValue("poi_id", out string at) ? Encounter(at) : null;
                if (args.TryGetValue("tier", out string tier))
                {
                    stage = at == RuinId ? Array.Find(Ruins, r => tier == r.Tier.ToString(CultureInfo.InvariantCulture)).StageId : null;
                    if (stage == null || !args.TryGetValue("mission_type", out string fight) || fight != "combat") return "TARGET_INVALID";
                    args.Remove("tier");
                }
                if (args.Count != 3 || !args.TryGetValue("poi_id", out string poi) ||
                    !args.TryGetValue("dragon_ids", out string ids) ||
                    !args.TryGetValue("mission_type", out string type)) return "TARGET_INVALID";
                string error = Plan(s, now, poi, ids.Split(','), type, stage, out var next);
                if (error != null) return error;
                next.Id = Guid.NewGuid().ToString("N");
                w.Preview = next;
                return null;
            }
            if (q.Endpoint == "mission.recall")
            {
                var m = w.Missions.Find(x => q.Payload == "mission_id=" + x.Id);
                if (m == null || now >= m.ReturnAt) return "TARGET_INVALID";
                m.Cargo = m.Gathered(now);
                long whole = m.ArriveAt - m.StartAt, flown = Math.Min(now - m.StartAt, whole), home = m.HomeAt - m.ReturnAt;
                m.ReturnAt = now;
                m.HomeAt = now + (flown * home + whole - 1) / whole;
                m.EnergyCost = Cost(m.HomeAt - m.StartAt);
                foreach (string id in m.DragonIds) s.Dragon(id).Task.EndAt = m.HomeAt;
                Advance(s, now);
                return null;
            }
            if (q.Endpoint != "mission.start") return "FEATURE_LOCKED";
            var quote = w.Preview;
            if (quote == null || q.Payload != "preview_id=" + quote.Id) return "PREVIEW_EXPIRED";
            string mode = quote.Resource != null ? "gather" : quote.StageId != null ? "combat" : "scout";
            string result = Plan(s, now, quote.PoiId, quote.DragonIds, mode, quote.StageId, out var mission);
            if (result != null) return result;
            if (mission.Cargo != quote.Cargo || mission.EnergyCost != quote.EnergyCost ||
                mission.ArriveAt - now != quote.ArriveAt - quote.StartAt ||
                mission.HomeAt - now != quote.HomeAt - quote.StartAt ||
                mission.Resource != quote.Resource || mission.StageId != quote.StageId ||
                !mission.Path.SequenceEqual(quote.Path)) return "PREVIEW_EXPIRED";

            mission.Id = Guid.NewGuid().ToString("N");
            if (mission.StageId != null)
            {
                // The player explicitly launches this practice battle. Pin its
                // result before the flight. No campaign progress or loot here.
                var battle = new BattleOutcome { StageId = mission.StageId };
                battle.Team.AddRange(mission.DragonIds);
                var slots = new string[PveCatalog.TeamMax];
                mission.DragonIds.CopyTo(slots, 0);
                var rules = P1Rules.Default;
                if (!new DemoBattle(battle, rules, DemoBattle.NewSeed()).Run(s, rules.Pve.Get(mission.StageId),
                    slots, PvePresenter.Tactics[0])) return "TARGET_INVALID";
                mission.Won = battle.Win;
                mission.Battle = battle;
            }
            foreach (string id in mission.DragonIds)
            {
                var d = s.Dragon(id);
                DemoGrowth.Begin(d, now);
                d.Task = new DragonTask
                {
                    Kind = "expedition", BuildingId = mission.Id, EndAt = mission.HomeAt,
                    BuildingName = new Text2("Viễn chinh", "Expedition"),
                };
            }
            w.Missions.Add(mission);
            w.Preview = null;
            return null;
        }

        // Called after DemoGrowth.Advance, so jumps over HomeAt charge active
        // energy up to the exact deadline and rest energy only after it.
        internal static bool Advance(IslandState s, long now)
        {
            var w = s.World;
            bool changed = false;
            for (int i = w.Missions.Count - 1; i >= 0; i--)
            {
                var m = w.Missions[i];
                if (!m.Arrived && now >= m.ArriveAt && m.ArriveAt <= m.ReturnAt)
                {
                    var place = WorldCatalog.P2Preview.Get(m.PoiId);
                    // Paid once: a place never leaves the map again, and Look only adds deposits, which hold no gift.
                    if (w.Discovered.Add(m.PoiId) && place.GiftId != null)
                        Give(s, m, place.GiftId, place.Gift);
                    if (m.Won && Array.Find(Ruins, r => r.StageId == m.StageId) is { Gold: > 0 } ruin && w.Cleared.Add(ruin.StageId))
                        Give(s, m, "gold", ruin.Gold);
                    s.Mastery.Learn(s, m.Battle);
                    Look(s, place);
                    m.Arrived = true;
                    changed = true;
                }
                if (!m.Loaded && now >= m.ReturnAt)
                {
                    if (m.Resource != null && m.Cargo > 0)
                    {
                        long stock = w.Available(m.PoiId, m.ReturnAt);
                        m.Cargo = Math.Min(stock, m.Cargo);
                        w.Remaining[m.PoiId] = stock - m.Cargo;
                        w.RespawnAt.Remove(m.PoiId);
                        if (stock == m.Cargo)
                            w.RespawnAt[m.PoiId] = m.ReturnAt + RespawnSeconds(WorldCatalog.P2Preview.Get(m.PoiId).Tier);
                    }
                    m.Loaded = true;
                    changed = true;
                }
                if (now < m.HomeAt) continue;
                if (m.Resource != null && m.Cargo > 0)
                    s.Balances[m.Resource] = checked(s.Balance(m.Resource) + m.Cargo);
                foreach (string id in m.DragonIds)
                {
                    var d = s.Dragon(id);
                    if (d?.Task?.Kind == "expedition" && d.Task.BuildingId == m.Id) d.Task = null;
                }
                if (!m.Arrived) { m.StageId = null; m.Won = false; m.Battle = null; }
                if (w.LastReturn == null || w.LastReturn.HomeAt <= m.HomeAt) w.LastReturn = m;
                w.Missions.RemoveAt(i);
                changed = true;
            }
            return changed;
        }
    }
}
