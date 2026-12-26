using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Domain.Fixtures;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// P2 skill scrolls (D10-Detail §2, S34): eight expedition skills given once by stages already won, and one scroll of the
    /// player's choice each week. What a dragon has learned keeps working after the feature is closed.
    /// </summary>
    public static partial class Scrolls
    {
        public const string GiftEndpoint = "scroll.claim", ChooseEndpoint = "scroll.choose";

        internal static SkillDef Def(string id) => Array.Find(Defs, d => d.Id == id);
        internal static SkillDef ByScroll(string item) => Array.Find(Defs, d => d.ScrollId == item);
        internal static ItemDef Item(string id) => Array.Find(Items, i => i.Id == id);
        internal static bool Handles(string endpoint) => endpoint is GiftEndpoint or ChooseEndpoint;
        public static string WeeklyKey(IslandState s) => WeeklyId + "@" + s.Quests.WeekId;

        internal static string Execute(IslandState s, string endpoint, string target, FakeReceipt r, long now)
        {
            if (!s.ScrollsEnabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            target ??= "";
            string key = target, item = target, stage;
            if (endpoint == ChooseEndpoint)
            {
                if (!Stages.TryGetValue(target, out stage)) return "TARGET_INVALID";
                key = WeeklyKey(s);
            }
            else if (Gifts.TryGetValue(target, out var gift)) (stage, item) = gift;
            else return "TARGET_INVALID";
            if (s.Quests.Claimed.ContainsKey(key)) return "ALREADY_CLAIMED";
            if (!s.Pve.FirstWins.Contains(stage) ||
                endpoint == ChooseEndpoint && s.Quests.Weekly.GetValueOrDefault(WeeklyEvent) < WeeklyWins) return "NOT_READY";
            s.Quests.Claimed[key] = now;
            r.ItemDelta[item] = 1;
            return null;
        }

        /// <summary>Hundredths of a percent: research and the dragon's own skills for this cargo, together at most 30%.</summary>
        internal static int Bonus(DragonState d, string effect, int research, string resource = null) =>
            Math.Min(100 * MaxBonus, 100 * research + SkillTeaching.Work(d, effect, resource: resource));

        /// <summary>The team flies together, so the dragon that knows the shortest way leads. Two of them do not add up.</summary>
        internal static int ReturnBonus(IslandState s, string[] team, int research) =>
            team.Max(id => Bonus(s.Dragon(id), "travel_speed_pct", research));
    }
}
