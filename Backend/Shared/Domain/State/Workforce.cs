using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Domain.Presenters;
using Rules = WingsToLight.Domain.State.DemoGrowthCatalog;

namespace WingsToLight.Domain.State
{
    /// <summary>One place the player wants a dragon to help at. In production it stays until the player ends it, in construction until the step is done.</summary>
    public sealed class WorkPost
    {
        /// <summary>Null while every dragon that could step in is busy, hungry or resting.</summary>
        public string DragonId;
        /// <summary>What the dragon adds to production or building speed now, in hundredths of a percent.</summary>
        public int Bonus;
    }

    /// <summary>A building step nobody works on (D04.19). Its job has no end until a builder comes back.</summary>
    public struct WorkPause
    {
        /// <summary>When the last builder left, and the seconds one builder alone still needs.</summary>
        public long At, Left;
    }

    /// <summary>
    /// Dragons helping production (D11.19–24) and builders (D04.20–23), with D05-Detail §5 and D06-Detail §2–3. A dragon works until it is tired,
    /// then a rested one takes over (D11.22). A full buffer costs no energy (D24.09). Waking a tired dragon at
    /// 75% strength (D06-Detail §3) is not offered: the player can send dragons from 40 energy.
    /// </summary>
    public sealed partial class Workforce
    {
        public const string AssignEndpoint = "dragon.assign_task", RestEndpoint = "dragon.rest",
            BuildEndpoint = "building.assign_dragon", CrewEndpoint = "building.assign_builder", Kind = "production", BuildKind = "build";
        /// <summary><see cref="DragonTask.EndAt"/> while the buffer is full: the shift stands still.</summary>
        public const long Waiting = long.MaxValue;
        public const int AssignEnergy = 40;
        const int MaxBonus = 5000, MaxBuildBonus = 3000;

        /// <summary>By building id.</summary>
        public readonly Dictionary<string, WorkPost> Posts = new Dictionary<string, WorkPost>();

        /// <summary>Building steps with a helping dragon, by building id.</summary>
        public readonly Dictionary<string, WorkPost> Projects = new Dictionary<string, WorkPost>();

        /// <summary>Builders on steps that have more than one, by building id (D04.17).</summary>
        public readonly Dictionary<string, int> Crews = new Dictionary<string, int>();

        /// <summary>Steps without a builder, by building id. <see cref="JobState.EndAt"/> is <see cref="Waiting"/> meanwhile.</summary>
        public readonly Dictionary<string, WorkPause> Pauses = new Dictionary<string, WorkPause>();

        internal static bool Handles(string endpoint) => endpoint is AssignEndpoint or RestEndpoint or BuildEndpoint or CrewEndpoint;

        /// <summary>Builders on this building's step, 0 without one or while it is paused.</summary>
        public int CrewOn(IslandState s, string building) =>
            s.BuildJobOn(building) == null || Pauses.ContainsKey(building) ? 0 : Crews.TryGetValue(building, out int n) ? n : 1;

        internal int Bonus(string building) => Posts.TryGetValue(building, out var post) ? post.Bonus : 0;

        /// <summary>Hundredths of a percent: 10% a star, less while young, its work skills and its charm, up to 50%; less while hungry.</summary>
        public static int BonusOf(IslandState s, DragonState d) =>
            Fed(d, Math.Min(MaxBonus, SkillTeaching.Work(d, "production_bonus_pct") + Charm(s, d, "production_pct") + 1000 * Genome.Stars(d, "production") *
                (d.Age == AgeStage.Baby ? Rules.BabyPercent : d.Age == AgeStage.Juvenile ? Rules.JuvenilePercent : 100) / 100));

        /// <summary>Hundredths of a percent: 10% to 30% faster with its work skills and its charm (D24.07). Babies cannot build. <paramref name="fresh"/> is a new building.</summary>
        public static int BuildBonusOf(IslandState s, DragonState d, bool fresh = false)
        {
            int stars = Genome.Stars(d, "build");
            return d.Age == AgeStage.Baby ? 0
                : Fed(d, Math.Min(MaxBuildBonus, SkillTeaching.Work(d, "build_bonus_pct", fresh) + Charm(s, d, "build_pct") +
                    (500 + 500 * stars) * (d.Age == AgeStage.Juvenile ? Rules.JuvenilePercent : 100) / 100));
        }

        /// <summary>Hundredths of a percent from the worn support gear (D05-Detail §9.1).</summary>
        static int Charm(IslandState s, DragonState d, string stat)
        {
            var item = GearPresenter.Worn(s, d.Id, "support", GearCatalog.P1);
            var def = GearCatalog.P1.Get(item?.DefId);
            return (def?.Stat == stat ? (int)Math.Round(100 * GearCatalog.Value(def, item.Enhance)) : 0) + 100 * s.Forge.Total(s, d, stat);
        }

        static int Fed(DragonState d, int bonus) =>
            bonus * (d.Satiety < Rules.ConservationBelow ? 0 : d.Satiety < Rules.HungryBelow ? Rules.HungryPercent : 100) / 100;

        internal string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!s.Account.TutorialDone) return "FEATURE_LOCKED";
            if (endpoint == CrewEndpoint) return Gather(s, target, Value(payload, "count="), now);
            if (endpoint == BuildEndpoint) return Help(s, target, Value(payload, "dragon="), now);
            string building = Value(payload, "building=");
            var d = string.IsNullOrEmpty(target) ? null : s.Dragon(target);
            if (endpoint == RestEndpoint)
            {
                string project = d?.Task?.Kind == BuildKind ? d.Task.BuildingId : string.IsNullOrEmpty(target) ? Value(payload, "project=") : null;
                if (project != null)
                {
                    if (!Projects.ContainsKey(project)) return "TARGET_INVALID";
                    Staff(s, project, null, now);
                    Projects.Remove(project);
                    return null;
                }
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

        static string Value(string payload, string key) =>
            payload?.StartsWith(key, StringComparison.Ordinal) == true ? payload.Substring(key.Length) : null;

        string Help(IslandState s, string building, string dragon, long now)
        {
            var b = string.IsNullOrEmpty(building) ? null : s.Building(building);
            var d = string.IsNullOrEmpty(dragon) ? null : s.Dragon(dragon);
            if (b == null || d == null) return "NOT_OWNED";
            if (s.BuildJobOn(b.Id) == null) return "JOB_FINISHED";
            if (Pauses.ContainsKey(b.Id)) return "NO_BUILDER";
            if (d.Task != null || d.Evolving) return "DRAGON_BUSY";
            if (d.Growth == null || d.Energy < AssignEnergy || d.Satiety < Rules.HungryBelow || BuildBonusOf(s, d) == 0) return "BIOLOGY_LOW";
            if (!Projects.ContainsKey(b.Id)) Projects[b.Id] = new WorkPost();
            Staff(s, b.Id, d, now);
            return null;
        }

        /// <summary>
        /// Sets how many builders work on a step. What is done so far stays done (D04-Detail §2.2).
        /// Without any it is paused until the player sends one again (D04.19).
        /// </summary>
        string Gather(IslandState s, string building, string number, long now)
        {
            var b = string.IsNullOrEmpty(building) ? null : s.Building(building);
            if (b == null) return "NOT_OWNED";
            var job = s.BuildJobOn(b.Id);
            if (job == null) return "JOB_FINISHED";
            int crew = CrewOn(s, b.Id);
            if (number?.Length != 1 || number[0] < '0' || number[0] - '0' > CrewSpeed.Length || number[0] - '0' == crew) return "TARGET_INVALID";
            int wanted = number[0] - '0';
            if (wanted - crew > BuildingPresenter.FreeBuilders(s)) return "NO_BUILDER";
            Projects.TryGetValue(b.Id, out var post);
            if (wanted == 0)
            {
                Pauses[b.Id] = new WorkPause { At = now, Left = Alone(s, job, post, crew, now) };
                job.EndAt = Waiting;
                // A dragon does not tire where nobody builds.
                if (post != null) Home(s, post);
                Projects.Remove(b.Id);
            }
            else if (crew == 0)
            {
                var pause = Pauses[b.Id];
                Pauses.Remove(b.Id);
                job.StartAt += now - pause.At; // the progress bar goes on where it stopped
                job.EndAt = now + Up(pause.Left * 100, CrewSpeed[wanted - 1]);
            }
            else Staff(s, b.Id, s.Dragon(post?.DragonId), now, wanted);
            if (wanted <= 1) Crews.Remove(b.Id);
            else Crews[b.Id] = wanted;
            s.Builds.Advance(s, now); // a builder who left may start what waits
            return null;
        }

        /// <summary>Seconds one builder would still need alone. Read from the end, so speed-up items used meanwhile count.</summary>
        static long Alone(IslandState s, JobState job, WorkPost post, int builders, long at)
        {
            var d = s.Dragon(post?.DragonId);
            int crew = CrewSpeed[builders - 1];
            long left = Math.Max(0, job.EndAt - at);
            if (d == null) return left * crew / 100;
            long tired = Math.Max(at, d.Task.EndAt);
            return With(s, post.Bonus, crew, Math.Min(left, tired - at)) + Math.Max(0, job.EndAt - tired) * crew / 100;
        }

        /// <summary>
        /// Puts a dragon on a building step, or nobody, and moves the end of the step, also for another number of builders. The end always assumes that the
        /// helper stops when tired and that nobody follows, so it only ever gets closer when someone does.
        /// </summary>
        void Staff(IslandState s, string building, DragonState d, long at, int builders = 0)
        {
            Projects.TryGetValue(building, out var post);
            var job = s.BuildJobOn(building);
            var old = s.Dragon(post?.DragonId);
            int now = CrewOn(s, building), crew = CrewSpeed[(builders == 0 ? now : builders) - 1];
            long left = Alone(s, job, post, now, at);
            if (d != old)
            {
                Home(s, post);
                if (d != null)
                {
                    post.DragonId = d.Id;
                    d.Task = new DragonTask
                    {
                        Kind = BuildKind, BuildingId = building, BuildingName = job.BuildingName, EndAt = at + DemoGrowth.ShiftSeconds(d, true)
                    };
                }
            }
            if (post != null) post.Bonus = d == null ? 0 : BuildBonusOf(s, d, job.Kind == JobKind.Build);
            if (d == null) { job.EndAt = at + Up(left * 100, crew); return; }
            long shift = d.Task.EndAt - at, done = With(s, post.Bonus, crew, shift);
            long basis = 10000 + 100 * s.Research.Total("build_speed");
            job.EndAt = at + (done >= left ? Up(left * basis * 100, (basis + post.Bonus) * crew) : shift + Up((left - done) * 100, crew));
        }

        static long Up(long a, long b) => (a + b - 1) / b;

        /// <summary>What one builder alone would need for the work done in this time: builders × (1 + helper + research) (D04-Detail §2.3).</summary>
        static long With(IslandState s, int bonus, int crew, long seconds)
        {
            long basis = 10000 + 100 * s.Research.Total("build_speed");
            return seconds * (basis + bonus) * crew / (basis * 100);
        }

        bool AdvanceProjects(IslandState s, long at)
        {
            bool changed = false;
            if (Crews.Count != 0)
                foreach (string id in new List<string>(Crews.Keys))
                    if (s.BuildJobOn(id) == null) changed |= Crews.Remove(id);
            if (Pauses.Count != 0)
                foreach (string id in new List<string>(Pauses.Keys))
                    if (s.BuildJobOn(id) == null) changed |= Pauses.Remove(id);
            foreach (string id in new List<string>(Projects.Keys))
            {
                var post = Projects[id];
                if (s.BuildJobOn(id) == null)
                {
                    Home(s, post);
                    Projects.Remove(id);
                    changed = true;
                    continue;
                }
                var d = s.Dragon(post.DragonId);
                if (d != null && (d.Satiety < Rules.ConservationBelow || d.Task.EndAt <= at)) d = null;
                d ??= Pick(s, true);
                if (d?.Id == post.DragonId && (d == null || BuildBonusOf(s, d, s.BuildJobOn(id).Kind == JobKind.Build) == post.Bonus)) continue;
                Staff(s, id, d, at);
                changed = true;
            }
            return changed;
        }

        /// <summary>A building or a building step waits for the next dragon that is free.</summary>
        internal bool Vacant => Posts.Values.Any(p => p.DragonId == null) || Projects.Values.Any(p => p.DragonId == null);

        /// <summary>
        /// The next moment a helper changes what a building makes, or 0. Always later than the time the dragons
        /// were last settled to, so the caller can step through a long absence.
        /// </summary>
        internal long NextEnd(IslandState s)
        {
            long next = 0;
            bool vacant = false;
            int hunger = s.Research.Total("hunger_decay");
            void Add(long at, long after) { if (at > after && at != long.MaxValue && (next == 0 || at < next)) next = at; }
            void Changes(DragonState d, long last)
            {
                Add(d.Task.EndAt, last);
                Add(DemoGrowth.NextAt(d), last);
                foreach (int band in new[] { Rules.HungryBelow, Rules.ConservationBelow })
                    if (d.Satiety >= band) Add(last + DemoGrowth.SecondsUntilSatiety(d, band - 1, hunger), last);
            }
            foreach (var pair in Projects)
            {
                var d = s.Dragon(pair.Value.DragonId);
                var job = s.BuildJobOn(pair.Key);
                if (job != null) Add(job.EndAt, d == null ? 0 : DemoGrowth.SettledAt(d));
                if (d == null) vacant = true;
                else Changes(d, DemoGrowth.SettledAt(d));
            }
            foreach (var pair in Posts)
            {
                var b = s.Building(pair.Key);
                var d = s.Dragon(pair.Value.DragonId);
                if (d == null) { vacant = true; continue; }
                long last = DemoGrowth.SettledAt(d);
                Changes(d, last);
                if (d.Task.EndAt != Waiting) Add(BuildingPresenter.FullAt(b, last), last);
                // The new level writes its plain rate, so the bonus goes back on at that second.
                var job = s.BuildJobOn(b.Id);
                if (job != null) Add(job.EndAt, last);
            }
            if (!vacant) return next;
            foreach (var d in s.Dragons)
                if (Free(d) && d.Energy < Rules.RotateMin)
                    Add(DemoGrowth.SettledAt(d) + DemoGrowth.SecondsUntilRested(d, Rules.RotateMin, DemoGrowth.FasterRest(s, d)), DemoGrowth.SettledAt(d));
            return next;
        }

        /// <summary>Ends shifts, sends rested dragons in and rewrites the rates. The dragons must already be settled to <paramref name="at"/>.</summary>
        internal bool Advance(IslandState s, long at)
        {
            bool changed = AdvanceProjects(s, at);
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
                    var next = Pick(s, false);
                    if (next != null) { Start(s, b, post, next, at); changed = true; }
                }
                d = s.Dragon(post.DragonId);
                int bonus = d == null ? 0 : BonusOf(s, d);
                changed |= bonus != post.Bonus;
                post.Bonus = bonus;
                Retune(s, b, at);
            }
            return changed;
        }

        static bool Free(DragonState d) => d.Task == null && !d.Evolving && d.Growth != null && d.Satiety >= Rules.HungryBelow;

        /// <summary>The strongest rested dragon, then the one with most energy.</summary>
        static DragonState Pick(IslandState s, bool build)
        {
            DragonState best = null;
            int most = 0;
            foreach (var d in s.Dragons)
            {
                if (!Free(d) || d.Energy < Rules.RotateMin) continue;
                int bonus = build ? BuildBonusOf(s, d) : BonusOf(s, d);
                if (bonus > most || best != null && bonus == most && d.Energy > best.Energy) (best, most) = (d, bonus);
            }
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
            if (d?.Task?.Kind is Kind or BuildKind) d.Task = null;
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
            foreach (var pair in Crews) IslandSnapshotCodec.Check(s.BuildJobOn(pair.Key) != null && pair.Value > 1 && pair.Value <= CrewSpeed.Length);
            foreach (var pair in Pauses)
                IslandSnapshotCodec.Check(s.BuildJobOn(pair.Key)?.EndAt == Waiting && pair.Value.At > 0 && pair.Value.Left >= 0 &&
                    !Crews.ContainsKey(pair.Key) && !Projects.ContainsKey(pair.Key));
            foreach (var pair in Projects)
            {
                IslandSnapshotCodec.Check(s.BuildJobOn(pair.Key) != null && pair.Value != null && pair.Value.Bonus >= 0 && pair.Value.Bonus <= MaxBonus);
                if (pair.Value.DragonId == null) { IslandSnapshotCodec.Check(pair.Value.Bonus == 0); continue; }
                var d = s.Dragon(pair.Value.DragonId);
                IslandSnapshotCodec.Check(d?.Growth != null && d.Task?.Kind == BuildKind && d.Task.BuildingId == pair.Key && d.Task.EndAt > 0 && d.Task.EndAt != Waiting);
            }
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
