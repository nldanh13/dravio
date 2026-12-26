using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;

namespace WingsToLight.Domain.State
{
    /// <summary>What the player earned in weekly events. Cosmetics only: nothing here changes a number in the game.</summary>
    public sealed class FestivalBook
    {
        public bool Enabled { get; internal set; }
        /// <summary>The week <see cref="Days"/> and <see cref="Claimed"/> belong to, 0 before the first one.</summary>
        internal long Week;
        /// <summary>One bit a day from Monday, and one bit a milestone.</summary>
        internal int Days, Claimed;
        internal readonly HashSet<string> Owned = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Worn badge, frame, card and outfit, in the order of <see cref="Festivals.Slots"/>.</summary>
        internal readonly string[] Worn = new string[Festivals.Slots.Length];


        /// <summary>The holiday being counted, such as christmas.2026, its days from the start of the window, and whether it was paid.</summary>
        internal string Holiday;
        internal int HolidayDays;
        internal bool HolidayClaimed;
        /// <summary>The day of the last thing the player did, and the welcome back week it may have started. Days since 1970.</summary>
        internal long LastDay, ReturnDay;
        internal int ReturnMarks, ReturnClaimed;
        internal string[] ReturnRewards;
        /// <summary>The day the calendar was last looked at. Not saved.</summary>
        internal long CheckedDay;

        internal bool IsDefault => Week == 0 && Owned.Count == 0;

        internal void Check()
        {
            IslandSnapshotCodec.Check(Week >= 0 && Days >= 0 && Days < 128 && Claimed >= 0 && Claimed < 1 << Festivals.Milestones.Length);
            IslandSnapshotCodec.Check(HolidayDays >= 0 && (Holiday != null || HolidayDays == 0 && !HolidayClaimed) && LastDay >= 0 && ReturnDay >= 0 && ReturnDay <= LastDay);
            IslandSnapshotCodec.Check(ReturnMarks >= 0 && ReturnMarks < 128 && ReturnClaimed >= 0 && ReturnClaimed < 1 << Festivals.ReturnMilestones.Length);
            IslandSnapshotCodec.Check(ReturnDay == 0 ? ReturnRewards == null : ReturnRewards?.Length == Festivals.ReturnMilestones.Length && Array.IndexOf(ReturnRewards, null) < 0);
            for (int i = 0; i < Worn.Length; i++)
                IslandSnapshotCodec.Check(Worn[i] == null || Owned.Contains(Worn[i]) && Festivals.SlotOf(Worn[i]) == i);
        }
    }

    /// <summary>
    /// LIVEOPS_28D_V1: four weekly events take turns, Monday to Monday UTC. A day counts once something fitting was
    /// committed in it, however much; 2, 4 and 5 days earn a cosmetic each. What was reached but not claimed is handed over later.
    /// Holidays and the week after a long absence count any of those things the same way, beside the weekly event.
    /// </summary>
    public static partial class Festivals
    {
        public const string ClaimEndpoint = "event.claim", WearEndpoint = "cosmetic.wear";
        public const string FamilyWin = "rewarded_pve_wins_with_family";
        internal static readonly string[] Slots = { "badge", "frame", "card", "outfit" };

        internal static bool Handles(string endpoint) => endpoint is ClaimEndpoint or WearEndpoint;

        internal struct Holiday
        {
            internal string Key;
            internal int Month, Date, Before, After;
            internal long[] Lunar;

            /// <summary>Days asked for: half of the holiday, rounded up.</summary>
            internal int Need => (Before + After + 2) / 2;
            /// <summary>The window opens a day early and closes a day late, so that every time zone gets all of it.</summary>
            internal int Length => Before + After + 3;

            /// <summary>The first day of the window in that year, or -1 when no date is known.</summary>
            internal long Start(int year)
            {
                if (Month > 0) return new DateTimeOffset(year, Month, Date, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() / 86400 - Before - 1;
                foreach (long day in Lunar) if (DateTimeOffset.FromUnixTimeSeconds(day * 86400).Year == year) return day - Before - 1;
                return -1;
            }
        }

        static string Number(long value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The holiday open on that day, written key.year with the year of the feast itself, or null.</summary>
        internal static string HolidayAt(long day)
        {
            int year = DateTimeOffset.FromUnixTimeSeconds(day * 86400).Year;
            for (int y = year; y <= year + 1; y++)
                foreach (var h in Holidays)
                {
                    long start = h.Start(y);
                    if (start >= 0 && day >= start && day < start + h.Length) return h.Key + "." + Number(y);
                }
            return null;
        }

        static (Holiday holiday, int year) Parse(string id)
        {
            string[] parts = id.Split('.');
            int at = Array.FindIndex(Holidays, h => h.Key == parts[0]);
            return (Holidays[at], int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>A badge, and a frame or an outfit. New Year has a badge for each year, Tet one for each animal of the zodiac.</summary>
        internal static string[] HolidayRewards(string id)
        {
            var (h, year) = Parse(id);
            string badge = "badge.holiday." + h.Key;
            if (h.Key == "new_year") badge += "." + Number(year);
            else if (h.Key == "tet") badge += "." + Number((year - 4) % 12);
            return new[] { badge, (h.Key is "tet" or "halloween" or "christmas" ? "outfit.holiday." : "frame.holiday.") + h.Key };
        }

        /// <summary>
        /// What a returning player gets: a badge, then the two newest seasonal pieces from weeks that passed entirely without them.
        /// </summary>
        static string[] Missed(FestivalBook book, long today)
        {
            var found = new List<string> { "badge.return" };
            for (long week = QuestProgress.Week(today * 86400) - 1; week > QuestProgress.Week(book.LastDay * 86400) && found.Count < ReturnMilestones.Length; week--)
            {
                string piece = Template(week) is 1 or 3 ? Rewards(week)[2] : null;
                if (piece != null && !book.Owned.Contains(piece) && !found.Contains(piece)) found.Add(piece);
            }
            while (found.Count < ReturnMilestones.Length) found.Add("badge.old_friend");
            return found.ToArray();
        }

        static long Mod(long value, long by) => (value % by + by) % by;
        static int Template(long week) => (int)Mod(week - FirstWeek, Weeks.Length);
        /// <summary>From 1. The calendar repeats every year of thirteen cycles.</summary>
        static int Cycle(long week) => (int)Mod((week - FirstWeek - Template(week)) / Weeks.Length, Cycles) + 1;

        public static string EventAt(long now) => Weeks[Template(QuestProgress.Week(now))].id;

        /// <summary>The two families honoured in this cycle.</summary>
        internal static string[] FamiliesOf(long week)
        {
            int first = (Cycle(week) - 1) * 2;
            return new[] { Families[first % Families.Length], Families[(first + 1) % Families.Length] };
        }

        /// <summary>The cosmetic of each milestone. A number at the end is the season it belongs to.</summary>
        internal static string[] Rewards(long week)
        {
            int cycle = Cycle(week), festival = Returning[cycle - 1];
            switch (Template(week))
            {
                case 0: return new[] { "badge.brick", "frame.scaffold." + cycle, "badge.builder" };
                case 1: return new[] { "badge.warm", "badge.nest." + cycle, "frame.season." + cycle };
                case 2: return FamiliesOf(week).Select(f => "badge.family." + f).Append("badge.knower." + cycle).ToArray();
                default: return new[] { "badge.guest", festival > 0 ? "badge.festival." + festival : "badge.stall", (festival is 1 or 4 ? "outfit.season." : "card.season.") + cycle };
            }
        }

        internal static int SlotOf(string id) => id == null ? -1 : Array.IndexOf(Slots, id.Split('.')[0]);

        static int Count(int days) { int n = 0; for (; days != 0; days &= days - 1) n++; return n; }

        static bool Open(IslandState s) => s.Festival.Enabled && s.Account.TutorialDone;

        /// <summary>Starts the week of <paramref name="now"/>, after handing over what the last one still owes.</summary>
        internal static void Roll(IslandState s, long now)
        {
            var book = s.Festival;
            long week = QuestProgress.Week(now), today = QuestProgress.Day(now);
            if (!Open(s) || book.CheckedDay == today) return; // this runs every second
            book.CheckedDay = today;
            RollHoliday(s, today, now);
            if (book.ReturnDay != 0 && today >= book.ReturnDay + ReturnDays && book.ReturnClaimed != (1 << ReturnMilestones.Length) - 1)
            {
                bool some = false;
                for (int i = 0; i < ReturnMilestones.Length; i++)
                    if (Count(book.ReturnMarks) >= ReturnMilestones[i] && (book.ReturnClaimed >> i & 1) == 0) some |= book.Owned.Add(book.ReturnRewards[i]);
                book.ReturnClaimed = (1 << ReturnMilestones.Length) - 1;
                if (some) Tell(s, "RET@d" + Number(book.ReturnDay), now);
            }
            if (book.Week == week) return;
            if (book.Week != 0)
            {
                var rewards = Rewards(book.Week);
                bool any = false;
                for (int i = 0; i < Milestones.Length; i++)
                    if (Count(book.Days) >= Milestones[i] && (book.Claimed >> i & 1) == 0) any |= book.Owned.Add(rewards[i]);
                if (any) Tell(s, "EVT@w" + Number(book.Week), now);
            }
            book.Week = week;
            book.Days = book.Claimed = 0;
        }

        static void RollHoliday(IslandState s, long today, long now)
        {
            var book = s.Festival;
            string open = HolidayAt(today);
            if (open == book.Holiday) return;
            if (book.Holiday != null && !book.HolidayClaimed && Count(book.HolidayDays) >= Parse(book.Holiday).holiday.Need)
            {
                bool any = false;
                foreach (string id in HolidayRewards(book.Holiday)) any |= book.Owned.Add(id);
                if (any) Tell(s, "HOL@" + book.Holiday, now);
            }
            book.Holiday = open;
            book.HolidayDays = 0;
            book.HolidayClaimed = false;
        }

        static void Tell(IslandState s, string id, long now) => s.Mail.Add(new MailState
        {
            Id = id, Kind = "notice", CreatedAt = now, ExpiresAt = now + 30 * 86400,
            Title = new Text2("Quà sự kiện đã vào bộ trưng bày", "Event rewards are in your showcase"),
            Body = new Text2("Sự kiện đã hết. Quà bạn đạt được mà chưa nhận đã được cất giúp trong hồ sơ thủ lĩnh.",
                "The event is over. The rewards you earned but did not claim are kept in your leader profile."),
        });

        /// <summary>Something the server just committed. Work from before this week never counts.</summary>
        internal static void Mark(IslandState s, string trigger, long at)
        {
            var book = s.Festival;
            if (!Open(s) || !Weeks.Any(w => w.triggers.Contains(trigger))) return;
            long day = QuestProgress.Day(at);
            if (book.Week == QuestProgress.Week(at) && Weeks[Template(book.Week)].triggers.Contains(trigger)) book.Days |= 1 << (int)((day + 3) % 7);
            if (book.Holiday != null && HolidayAt(day) == book.Holiday)
            {
                var (holiday, year) = Parse(book.Holiday);
                book.HolidayDays |= 1 << (int)(day - holiday.Start(year));
            }
            if (book.ReturnDay != 0 && day >= book.ReturnDay && day < book.ReturnDay + ReturnDays) book.ReturnMarks |= 1 << (int)(day - book.ReturnDay);
        }

        internal static void Mark(IslandState s, FakeReceipt r, long at)
        {
            if (!r.Accepted || !Open(s)) return;
            Arrive(s.Festival, QuestProgress.Day(at));
            foreach (var progress in r.ProgressDelta) if (progress.Value > 0) Mark(s, progress.Key, at);
            if (r.Battle == null || !r.ProgressDelta.ContainsKey("rewarded_pve_wins")) return;
            var honoured = FamiliesOf(s.Festival.Week);
            if (r.Battle.Team.Any(id => id != null && honoured.Contains(SpeciesCatalog.P1.Get(s.AnyDragon(id)?.SpeciesId)?.FamilyId))) Mark(s, FamilyWin, at);
        }

        /// <summary>
        /// The first thing done after a long absence starts the welcome back week. A command proves the player is here, an open connection does not.
        /// </summary>
        static void Arrive(FestivalBook book, long today)
        {
            if (book.LastDay != 0 && today - book.LastDay >= AwayDays && (book.ReturnDay == 0 || today - book.ReturnDay >= ReturnEveryDays))
            {
                book.ReturnRewards = Missed(book, today);
                book.ReturnDay = today;
                book.ReturnMarks = book.ReturnClaimed = 0;
            }
            book.LastDay = Math.Max(book.LastDay, today);
        }

        static string Claim(FestivalBook book, int[] milestones, int marks, ref int claimed, string target, string[] rewards)
        {
            int step = Array.FindIndex(milestones, m => Number(m) == target);
            if (step < 0) return "TARGET_INVALID";
            if ((claimed >> step & 1) != 0) return "ALREADY_CLAIMED";
            if (Count(marks) < milestones[step]) return "NOT_READY";
            claimed |= 1 << step;
            book.Owned.Add(rewards[step]);
            return null;
        }

        internal static string Execute(IslandState s, string endpoint, string target, string payload, long now)
        {
            if (!Open(s)) return "FEATURE_LOCKED";
            Roll(s, now);
            var book = s.Festival;
            if (endpoint == WearEndpoint)
            {
                // A bare slot name takes the piece off.
                int off = Array.IndexOf(Slots, target), slot = SlotOf(target);
                if (off >= 0) { book.Worn[off] = null; return null; }
                if (slot < 0) return "TARGET_INVALID";
                if (!book.Owned.Contains(target)) return "NOT_OWNED";
                book.Worn[slot] = target;
                return null;
            }
            // The payload names the event, so that a button of one that is over claims nothing from the next.
            if (payload == "week=" + Number(book.Week)) return Claim(book, Milestones, book.Days, ref book.Claimed, target, Rewards(book.Week));
            if (book.ReturnDay != 0 && payload == "return=" + Number(book.ReturnDay))
                return Claim(book, ReturnMilestones, book.ReturnMarks, ref book.ReturnClaimed, target, book.ReturnRewards);
            if (book.Holiday == null || payload != "holiday=" + book.Holiday) return "NOT_READY";
            if (book.HolidayClaimed) return "ALREADY_CLAIMED";
            if (Count(book.HolidayDays) < Parse(book.Holiday).holiday.Need) return "NOT_READY";
            book.HolidayClaimed = true;
            foreach (string id in HolidayRewards(book.Holiday)) book.Owned.Add(id);
            return null;
        }
    }
}
