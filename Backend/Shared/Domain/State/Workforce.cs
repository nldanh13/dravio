using System;
using System.Collections.Generic;
using Dravio.Domain.Presenters;
using Rules = Dravio.Domain.State.DemoGrowthCatalog;

namespace Dravio.Domain.State
{
    /// <summary>One building the player wants a dragon to help at. It stays until the player ends it.</summary>
    public sealed class WorkPost
    {
        /// <summary>Null while every dragon that could step in is busy, hungry or resting.</summary>
        public string DragonId;
        /// <summary>What the dragon adds to production now, in hundredths of a percent.</summary>
        public int Bonus;
    }

    /// <summary>
    /// Dragons helping production (D11.19–24, D05-Detail §5, D06-Detail §2–3). A dragon works until it is tired,
    /// then a rested one takes over (D11.22). A full buffer costs no energy (D24.09). Waking a tired dragon at
    /// 75% strength (D06-Detail §3) is not offered: the player can send dragons from 40 energy.
    /// </summary>
    public sealed class Workforce
    {
        public const string AssignEndpoint = "dragon.assign_task", RestEndpoint = "dragon.rest", Kind = "production";
        /// <summary><see cref="DragonTask.EndAt"/> while the buffer is full: the shift stands still.</summary>
        public const long Waiting = long.MaxValue;
        public const int AssignEnergy = 40;
        const int MaxBonus = 5000;

        /// <summary>By building id.</summary>
        public readonly Dictionary<string, WorkPost> Posts = new Dictionary<string, WorkPost>();

        internal static bool Handles(string endpoint) => endpoint is AssignEndpoint or RestEndpoint;

        internal int Bonus(string building) => Posts.TryGetValue(building, out var post) ? post.Bonus : 0;

        /// <summary>Hundredths of a percent: 10% a star, less while young or hungry.</summary>
        public static int BonusOf(DragonState d) =>
            1000 * Rules.ProductionStars(d.SpeciesId) *
            (d.Age == AgeStage.Baby ? Rules.BabyPercent : d.Age == AgeStage.Juvenile ? Rules.JuvenilePercent : 100) / 100 *
            (d.Satiety < Rules.ConservationBelow ? 0 : d.Satiety < Rules.HungryBelow ? Rules.HungryPercent : 100) / 100;

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            const string key = "building=";
            string building = payload?.StartsWith(key, StringComparison.Ordinal) == true ? payload.Substring(key.Length) : null;
            var d = string.IsNullOrEmpty(target) ? null : s.Dragon(target);
            if (endpoint == RestEndpoint)
            {
                // Without a dragon the building itself is named: its post may be empty right now.
                if (!string.IsNullOrEmpty(target))
                {
                    if (d == null) return "NOT_OWNED";
                    if (d.Task?.Kind != Kind) return d.Task == null ? "NOT_READY" : "DRAGON_BUSY";
                    building = d.Task.BuildingId;
                }
                if (building == null || !Posts.TryGetValue(building, out var left)) return "TARGET_INVALID";
                Home(s, left);
                Posts.Remove(building);
                Retune(s, s.Building(building), now);
                return null;
            }
            if (d == null) return "NOT_OWNED";
            var b = building == null ? null : s.Building(building);
            if (b == null || !BuildingPresenter.IsProducer(b) || BuildingCatalog.P1.Get(b.TypeId)?.Produces == null) return "TARGET_INVALID";
            if (d.Task != null || d.Evolving) return "DRAGON_BUSY";
            if (d.Growth == null || d.Energy < AssignEnergy || d.Satiety < Rules.HungryBelow) return "BIOLOGY_LOW";
            if (Posts.TryGetValue(b.Id, out var post)) Home(s, post);
            else Posts[b.Id] = post = new WorkPost();
            Start(s, b, post, d, now);
            Advance(s, now);
            return null;
        }

        /// <summary>
        /// The next moment a helper changes what a building makes, or 0. Always later than the time the dragons
        /// were last settled to, so the caller can step through a long absence.
        /// </summary>
        internal long NextEnd(IslandState s)
        {
            long next = 0;
            bool vacant = false;
            void Add(long at, long after) { if (at > after && at != long.MaxValue && (next == 0 || at < next)) next = at; }
            foreach (var pair in Posts)
            {
                var b = s.Building(pair.Key);
                var d = s.Dragon(pair.Value.DragonId);
                if (d == null) { vacant = true; continue; }
                long last = DemoGrowth.SettledAt(d);
                int hunger = s.Research.Total("hunger_decay");
                Add(d.Task.EndAt, last);
                Add(DemoGrowth.NextAt(d), last);
                if (d.Task.EndAt != Waiting) Add(BuildingPresenter.FullAt(b, last), last);
                foreach (int band in new[] { Rules.HungryBelow, Rules.ConservationBelow })
                    if (d.Satiety >= band) Add(last + DemoGrowth.SecondsUntilSatiety(d, band - 1, hunger), last);
                // The new level writes its plain rate, so the bonus goes back on at that second.
                var job = s.BuildJobOn(b.Id);
                if (job != null) Add(job.EndAt, last);
            }
            if (!vacant) return next;
            foreach (var d in s.Dragons)
                if (Free(d) && d.Energy < Rules.RotateMin)
                    Add(DemoGrowth.SettledAt(d) + DemoGrowth.SecondsUntilRested(d, Rules.RotateMin, s.Research.Total("energy_recovery")), DemoGrowth.SettledAt(d));
            return next;
        }

        /// <summary>Ends shifts, sends rested dragons in and rewrites the rates. The dragons must already be settled to <paramref name="at"/>.</summary>
        internal bool Advance(IslandState s, long at)
        {
            bool changed = false;
            foreach (var pair in Posts)
            {
                var b = s.Building(pair.Key);
                var post = pair.Value;
                bool full = BuildingPresenter.BufferNow(b, at) >= b.BufferCap;
                var d = s.Dragon(post.DragonId);
                if (d != null)
                {
                    long end = d.Task.EndAt;
                    if (d.Satiety < Rules.ConservationBelow || end <= at) Home(s, post);
                    else if (full) d.Task.EndAt = Waiting;
                    else if (end == Waiting) Start(s, b, post, d, at);
                    changed |= post.DragonId == null || d.Task.EndAt != end;
                }
                if (post.DragonId == null && !full)
                {
                    var next = Pick(s);
                    if (next != null) { Start(s, b, post, next, at); changed = true; }
                }
                d = s.Dragon(post.DragonId);
                int bonus = d == null ? 0 : BonusOf(d);
                changed |= bonus != post.Bonus;
                post.Bonus = bonus;
                Retune(s, b, at);
            }
            return changed;
        }

        static bool Free(DragonState d) => d.Task == null && !d.Evolving && d.Growth != null && d.Satiety >= Rules.HungryBelow;

        /// <summary>The strongest rested dragon, then the one with most energy.</summary>
        static DragonState Pick(IslandState s)
        {
            DragonState best = null;
            foreach (var d in s.Dragons)
                if (Free(d) && d.Energy >= Rules.RotateMin &&
                    (best == null || (BonusOf(d), d.Energy).CompareTo((BonusOf(best), best.Energy)) > 0)) best = d;
            return best;
        }

        static void Start(IslandState s, BuildingState b, WorkPost post, DragonState d, long at)
        {
            long shift = DemoGrowth.ShiftSeconds(d);
            if (shift <= 0) { Home(s, post); return; }
            post.DragonId = d.Id;
            d.Task = new DragonTask
            {
                Kind = Kind, BuildingId = b.Id, BuildingName = BuildingCatalog.P1.Get(b.TypeId).Name, EndAt = at + shift
            };
        }

        static void Home(IslandState s, WorkPost post)
        {
            var d = s.Dragon(post.DragonId);
            if (d?.Task?.Kind == Kind) d.Task = null;
            post.DragonId = null;
        }

        static void Retune(IslandState s, BuildingState b, long at)
        {
            long rate = s.Research.RateOf(s, b);
            if (rate == b.RatePerHourMilli) return;
            ResearchState.Settle(b, at); // what is in the buffer was made at the old rate
            b.RatePerHourMilli = rate;
        }

        internal void Check(IslandState s)
        {
            foreach (var pair in Posts)
            {
                var b = s.Building(pair.Key);
                IslandSnapshotCodec.Check(b != null && BuildingPresenter.IsProducer(b) &&
                    BuildingCatalog.P1.Get(b.TypeId)?.Produces != null && pair.Value != null &&
                    pair.Value.Bonus >= 0 && pair.Value.Bonus <= MaxBonus);
                if (pair.Value.DragonId == null) { IslandSnapshotCodec.Check(pair.Value.Bonus == 0); continue; }
                var d = s.Dragon(pair.Value.DragonId);
                IslandSnapshotCodec.Check(d?.Growth != null && d.Task?.Kind == Kind && d.Task.BuildingId == pair.Key && d.Task.EndAt > 0);
            }
        }
    }
}
