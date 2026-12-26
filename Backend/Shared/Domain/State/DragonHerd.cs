using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Saying goodbye to a dragon (D05-Detail §7, D24.43) and choosing the one that stands for the player (D05-Detail §8).
    /// The small random item for Rare dragons and above waits for a fixed list in the design.
    /// </summary>
    public static class DragonHerd
    {
        public const string ReleaseEndpoint = "dragon.release", RepresentEndpoint = "dragon.represent", FavoriteEndpoint = "dragon.favorite";
        /// <summary>Rewarded goodbyes today, reset with the daily quests, and when the representative last changed.</summary>
        public const string ReleasedToday = "dragon_release", ChangedAt = "representative_changed_at";
        public const int RewardedPerDay = 20, RepresentWait = 24 * 3600;
        const int Food = 20, Gold = 10;
        const string Starter = "DRG_001"; // only the tutorial gives one without parents

        internal static bool Handles(string endpoint) => endpoint is ReleaseEndpoint or RepresentEndpoint or FavoriteEndpoint;

        /// <summary>The reward goes on the receipt, which the caller applies.</summary>
        internal static string Execute(IslandState s, string endpoint, string target, string payload, long now, Dictionary<string, long> gains)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            var d = string.IsNullOrEmpty(target) ? null : s.AnyDragon(target);
            if (d == null) return "NOT_OWNED";
            return endpoint == ReleaseEndpoint ? Release(s, d, gains)
                : endpoint == FavoriteEndpoint ? Favorite(s, d, payload) : Represent(s, d, now);
        }

        /// <summary>A private mark that also guards against letting the dragon go by mistake. Works in the sanctuary too.</summary>
        static string Favorite(IslandState s, DragonState d, string payload)
        {
            bool changed = payload == "on=1" ? s.Favorites.Add(d.Id) : payload == "on=0" && s.Favorites.Remove(d.Id);
            return changed ? null : "TARGET_INVALID";
        }

        static string Represent(IslandState s, DragonState d, long now)
        {
            if (s.Dragon(d.Id) == null) return "ROSTER_MOVE_BLOCKED"; // it always walks on the island
            if (DragonPresenter.RepresentativeOf(s) == d.Id) return "TARGET_INVALID";
            if (s.Quests.Lifetime.TryGetValue(ChangedAt, out long last) && now < last + RepresentWait) return "NOT_READY";
            s.Account.RepresentativeDragonId = d.Id;
            s.Quests.Lifetime[ChangedAt] = now;
            return null;
        }

        /// <summary>Age share × level × (20 food + 10 gold) × era. Always far below the price of breeding.</summary>
        public static (long food, long gold) Reward(DragonState d, int hq)
        {
            int tenths = d.Age == AgeStage.Baby ? 5 : d.Age == AgeStage.Juvenile ? 8 : 10;
            double all = tenths * d.Level * GearCatalog.EraMultiplier[ResearchState.Era(hq) - 1];
            return ((long)(all * Food / 10), (long)(all * Gold / 10));
        }

        static string Release(IslandState s, DragonState d, Dictionary<string, long> gains)
        {
            if (d.Task != null || d.Evolving) return "DRAGON_BUSY";
            bool active = s.Dragon(d.Id) != null;
            if (s.Favorites.Contains(d.Id) || DragonPresenter.RepresentativeOf(s) == d.Id || active && s.Dragons.Count <= 1 ||
                d.SpeciesId == Starter && (d.ParentIds == null || Array.TrueForAll(d.ParentIds, string.IsNullOrEmpty)))
                return "ROSTER_MOVE_BLOCKED";
            s.Quests.Daily.TryGetValue(ReleasedToday, out long today);
            if (today < RewardedPerDay)
            {
                var (food, gold) = Reward(d, s.Account.HqLevel);
                gains["food"] = food;
                gains["gold"] = gold;
            }
            s.Quests.Daily[ReleasedToday] = today + 1;
            foreach (var g in s.Gear) if (g.DragonId == d.Id) g.DragonId = null;
            for (int i = 0; i < s.Pve.LastLineup.Length; i++)
                if (s.Pve.LastLineup[i] == d.Id) s.Pve.LastLineup[i] = null;
            // The family tree keeps it for its children and grandchildren.
            s.Lineage[d.Id] = new LineageNode
            {
                Id = d.Id, SpeciesId = d.SpeciesId, Element = d.ElementPrimary, Name = d.Nickname, Released = true, ParentIds = d.ParentIds
            };
            s.Mastery.Exp.Remove(d.Id);
            s.SkillSets.Forget(d.Id);
            s.Memories.Forget(d.Id);
            s.Genome.Studies.Remove(d.Id); // a study needs its dragon
            s.Dragons.Remove(d);
            s.Preserved.Remove(d);
            return null;
        }
    }
}
