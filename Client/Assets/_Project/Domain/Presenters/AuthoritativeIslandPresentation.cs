using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum IslandJobTiming { Unknown, Queued, Ready, NoDeadline, NeedClock, Running, AwaitServer }

    // Labels for fields actually present in the verified slice. These helpers do
    // not derive XP, production rate/capacity, worker availability or completion.
    public static class AuthoritativeIslandPresentation
    {
        static string Text(string suffix, Lang lang) => Loc.Get("ui.auth_island." + suffix, lang);
        static string Known(string prefix, string value, string[] values, Lang lang)
            => values.Contains(value) ? Loc.Get(prefix + value, lang) : Text("value_unavailable", lang);

        public static string BuildingName(SliceSnapshot s, SliceSnapshot.BuildingRow row, Lang lang)
            => s?.ConfigVersion == 1 && row != null && !string.IsNullOrEmpty(row.DefinitionId)
                ? row.DefinitionId == "BLD_002" ? Loc.Get("ui.local_p1.builder_hut", lang)
                    : BuildingCatalog.P1.Get(row.DefinitionId)?.Name.Get(lang) ?? row.DefinitionId
                : row?.DefinitionId ?? Text("value_unavailable", lang);

        public static string SpeciesName(SliceSnapshot s, string speciesId, Lang lang)
            => s?.ConfigVersion == 1 && !string.IsNullOrEmpty(speciesId)
                ? SpeciesCatalog.P1.Get(speciesId)?.Name.Get(lang) ?? speciesId
                : speciesId ?? Text("value_unavailable", lang);

        public static string Age(string value, Lang lang)
            => Known("age.", value, new[] { "baby", "juvenile", "adult" }, lang);
        public static string Activity(string value, Lang lang)
            => Known("ui.auth_island.activity.", value,
                new[] { "idle", "assigned", "breeding", "evolving", "battle_reserved", "away_mission" }, lang);
        public static string JobKind(string value, Lang lang)
            => Known("ui.auth_island.job_kind.", value, new[] { "build", "hatch", "breed", "evolution" }, lang);
        public static string JobState(string value, Lang lang)
            => Known("ui.auth_island.job_state.", value, new[] { "queued", "started", "ready" }, lang);

        // The wire is thousandths of a 0..100 stat. Reject invalid input rather
        // than clamping it into an apparently healthy dragon.
        public static string Stat(int milli, Lang lang)
            => milli >= 0 && milli <= 100000 ? Fmt.Percent(milli / 1000.0, lang) : Text("value_unavailable", lang);

        public static IslandJobTiming Timing(SliceSnapshot.JobRow job, long? serverNowMilliseconds, out long remainingSeconds)
        {
            remainingSeconds = 0;
            if (job == null) return IslandJobTiming.Unknown;
            if (job.State == "queued") return IslandJobTiming.Queued;
            if (job.State == "ready") return IslandJobTiming.Ready;
            if (job.State != "started") return IslandJobTiming.Unknown;
            if (!job.HasEndAt || job.EndAtMilliseconds <= 0 || job.EndAtMilliseconds > ReadPresentationClock.MaxUnixMilliseconds)
                return IslandJobTiming.NoDeadline;
            if (!serverNowMilliseconds.HasValue || serverNowMilliseconds <= 0 || serverNowMilliseconds > ReadPresentationClock.MaxUnixMilliseconds)
                return IslandJobTiming.NeedClock;
            long remaining = job.EndAtMilliseconds - serverNowMilliseconds.Value;
            if (remaining <= 0) return IslandJobTiming.AwaitServer;
            remainingSeconds = remaining / 1000 + (remaining % 1000 == 0 ? 0 : 1);
            return IslandJobTiming.Running;
        }

        public static string JobTime(SliceSnapshot.JobRow job, long? serverNowMilliseconds, Lang lang)
        {
            switch (Timing(job, serverNowMilliseconds, out var seconds))
            {
                case IslandJobTiming.Queued: return Text("job_state.queued", lang);
                case IslandJobTiming.Ready: return Text("job_state.ready", lang);
                case IslandJobTiming.NoDeadline: return Text("job_no_deadline", lang);
                case IslandJobTiming.NeedClock: return Text("job_need_clock", lang);
                case IslandJobTiming.Running: return Loc.Format("ui.auth_island.job_remaining", lang, ("time", Fmt.Countdown(seconds, lang)));
                case IslandJobTiming.AwaitServer: return Text("job_await_server", lang);
                default: return Text("value_unavailable", lang);
            }
        }

        public static string JobTarget(SliceSnapshot s, SliceSnapshot.JobRow job, Lang lang)
        {
            if (s == null || job == null || string.IsNullOrEmpty(job.TargetId)) return Text("value_unavailable", lang);
            var building = s.Buildings.FirstOrDefault(x => x.Id == job.TargetId);
            if (building != null) return BuildingName(s, building, lang);
            var dragon = s.ActiveDragons.FirstOrDefault(x => x.Id == job.TargetId);
            if (dragon != null) return SpeciesName(s, dragon.SpeciesId, lang);
            var egg = s.Eggs.FirstOrDefault(x => x.Id == job.TargetId);
            if (egg != null) return Loc.Format("ui.auth_island.egg_name", lang, ("name", SpeciesName(s, egg.SpeciesId, lang)));
            // A new building job has no definition in this read model. Its target
            // ID is still useful; do not guess a name or the future building level.
            return job.TargetId;
        }
    }
}
