using System;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// D20.35: research that starts on the first weekend of a month, UTC, takes less time. A running level never changes.
    /// The numbers are written by Backend/Shared/tools/generate-events.mjs.
    /// </summary>
    public static class ResearchWeekend
    {
        public const int Percent = 20, Duration = 172800;

        /// <summary>The weekend at this moment, or the next one.</summary>
        public static (long start, long end) At(long now)
        {
            var today = DateTimeOffset.FromUnixTimeSeconds(now);
            var month = new DateTimeOffset(today.Year, today.Month, 1, 0, 0, 0, TimeSpan.Zero);
            long start = FirstSaturday(month);
            if (now >= start + Duration) start = FirstSaturday(month.AddMonths(1));
            return (start, start + Duration);
        }

        /// <summary>What a level starting at this moment saves, in percent.</summary>
        public static int Cut(IslandState s, long at) => s.EventsEnabled && at >= At(at).start ? Percent : 0;

        static long FirstSaturday(DateTimeOffset month) =>
            month.AddDays(DayOfWeek.Saturday - month.DayOfWeek).ToUnixTimeSeconds();
    }
}
