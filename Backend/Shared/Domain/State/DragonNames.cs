using WingsToLight.Domain.Presenters;

namespace WingsToLight.Domain.State
{
    /// <summary>Names the player gives dragons (S32 §2.1): free, any time, same rule as leader names. Empty brings back the species name.</summary>
    public static class DragonNames
    {
        public const string Endpoint = "dragon.rename";

        internal static string Rename(IslandState s, string target, string payload)
        {
            const string key = "name=";
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            var d = string.IsNullOrEmpty(target) ? null : s.AnyDragon(target);
            if (d == null) return "NOT_OWNED";
            if (payload?.StartsWith(key, System.StringComparison.Ordinal) != true) return "NAME_REJECTED";
            string name = LeaderCreatePresenter.Normalize(payload.Substring(key.Length));
            if (name.Length != 0 && LeaderCreatePresenter.Validate(name) != null) return "NAME_REJECTED";
            d.Nickname = name.Length == 0 ? null : name;
            return null;
        }
    }
}
