using System;
using System.Collections.Generic;
using WingsToLight.Domain.Presenters;
using Rules = WingsToLight.Domain.State.DemoGrowthCatalog;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// The herd eats by itself (D06-Detail §2.4, S32 §2.7), also while the player is away. It never touches the reserve
    /// and never gives experience. Food held for the build queue has already left the balance.
    /// </summary>
    public sealed class AutoFeed
    {
        public const string Endpoint = "dragon.autofeed_settings";
        public const int MinBelow = 10, MaxBelow = 50, MinTo = 50;

        public bool Enabled = true;
        public int Below = Rules.FeedBelow, To = Rules.FeedTo;

        internal bool IsDefault => Enabled && Below == Rules.FeedBelow && To == Rules.FeedTo;

        internal bool IsValid => Below >= MinBelow && Below <= MaxBelow && To >= MinTo && To <= Rules.Full && Below < To;

        /// <summary>Payload: <c>enabled=1&amp;below=25&amp;to=75</c>.</summary>
        internal string Execute(IslandState s, string payload)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            var parts = (payload ?? "").Split('&');
            if (parts.Length != 3 || parts[0] is not ("enabled=0" or "enabled=1") ||
                !Number(parts[1], "below=", out int below) || !Number(parts[2], "to=", out int to)) return "INVALID_QUANTITY";
            var next = new AutoFeed { Enabled = parts[0] == "enabled=1", Below = below, To = to };
            if (!next.IsValid) return "INVALID_QUANTITY";
            (Enabled, Below, To) = (next.Enabled, below, to);
            return null;
        }

        static bool Number(string part, string key, out int value)
        {
            value = 0;
            return part.StartsWith(key, StringComparison.Ordinal) &&
                int.TryParse(part[key.Length..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        /// <summary>Food the herd leaves alone: a fifth of the protected amount.</summary>
        public static long Reserve(IslandState s) =>
            BuildingPresenter.Protection(s, "food", P1Rules.Default.Buildings) * Rules.FeedReservePercent / 100;

        /// <summary>When the next dragon gets hungry and there is food for it, or 0.</summary>
        internal long NextEnd(IslandState s)
        {
            if (!Enabled || !s.Account.TutorialDone) return 0;
            long next = 0, spare = s.Balance("food") - Reserve(s);
            int hunger = s.Research.Total("hunger_decay");
            foreach (var d in s.Dragons)
            {
                if (!Eats(d) || spare < P1Rules.Default.FoodPerPoint(d.Age)) continue;
                long at = DemoGrowth.SettledAt(d) + DemoGrowth.SecondsUntilSatiety(d, Below - 1, hunger);
                if (next == 0 || at < next) next = at;
            }
            return next;
        }

        /// <summary>Feeds everyone who is hungry now. When food is short: starving, hungry, working, young, then the rest.</summary>
        internal bool Advance(IslandState s)
        {
            if (!Enabled || !s.Account.TutorialDone) return false;
            List<DragonState> hungry = null;
            foreach (var d in s.Dragons)
                if (Eats(d) && d.Satiety < Below) (hungry ??= new List<DragonState>()).Add(d);
            if (hungry == null) return false;
            var order = new Dictionary<string, int>();
            for (int i = 0; i < hungry.Count; i++) order[hungry[i].Id] = Rank(hungry[i]) * hungry.Count + i;
            hungry.Sort((a, b) => order[a.Id].CompareTo(order[b.Id]));
            long spare = s.Balance("food") - Reserve(s), before = spare;
            foreach (var d in hungry)
            {
                int price = P1Rules.Default.FoodPerPoint(d.Age);
                int points = (int)Math.Min(To - d.Satiety, spare / price);
                if (points <= 0) continue;
                DemoGrowth.SetSatiety(d, d.Satiety + points);
                spare -= points * price;
            }
            if (spare == before) return false;
            s.Balances["food"] = s.Balance("food") - (before - spare);
            return true;
        }

        static bool Eats(DragonState d) => DemoGrowth.IsTracked(d) && !d.Evolving;

        static int Rank(DragonState d) =>
            d.Satiety < Rules.ConservationBelow ? 0 : d.Satiety < Rules.HungryBelow ? 1 : d.Task != null ? 2 : d.Age == AgeStage.Baby ? 3 : 4;
    }
}
