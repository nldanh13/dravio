using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// D20-Detail §5: every milestone pays once, whatever was done before it opened, and gives a title for good.
    /// One title can be worn, or none (D01.43–45). Neither changes a number in the game.
    /// </summary>
    public static class Achievements
    {
        public const string ClaimEndpoint = "achievement.claim", DisplayEndpoint = "title.display";

        public static bool Handles(string endpoint) => endpoint is ClaimEndpoint or DisplayEndpoint;

        /// <summary>Claims a milestone together with the earlier ones of its series that still wait.</summary>
        internal static string Execute(IslandState s, string endpoint, string id, List<QuestReward> gains)
        {
            if (!s.AchievementsEnabled || !s.Account.TutorialDone) return "FEATURE_LOCKED";
            var a = s.Account;
            var catalog = AchievementCatalog.P1;
            if (endpoint == DisplayEndpoint)
            {
                if (!string.IsNullOrEmpty(id) && !a.TitlesOwned.Contains(id)) return "NOT_OWNED";
                a.EquippedTitle = string.IsNullOrEmpty(id) ? null : id;
                return null;
            }
            var def = catalog.Get(id);
            if (def == null) return "TARGET_INVALID";
            switch (LeaderPresenter.State(s, def))
            {
                case TitleState.Owned: return "ALREADY_CLAIMED";
                case TitleState.Locked: return "NOT_READY";
            }
            for (; def != null; def = catalog.Get(def.Previous))
                if (a.TitlesOwned.Add(def.Id)) gains.AddRange(def.Rewards);
            return null;
        }
    }
}
