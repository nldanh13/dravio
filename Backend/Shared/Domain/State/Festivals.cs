using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;

namespace Dravio.Domain.State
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
        /// <summary>Worn badge, frame and card, in the order of <see cref="Festivals.Slots"/>.</summary>
        internal readonly string[] Worn = new string[Festivals.Slots.Length];

        internal bool IsDefault => Week == 0 && Owned.Count == 0;

        internal void Check()
        {
            IslandSnapshotCodec.Check(Week >= 0 && Days >= 0 && Days < 128 && Claimed >= 0 && Claimed < 1 << Festivals.Milestones.Length);
            for (int i = 0; i < Worn.Length; i++)
                IslandSnapshotCodec.Check(Worn[i] == null || Owned.Contains(Worn[i]) && Festivals.SlotOf(Worn[i]) == i);
        }
    }

    /// <summary>
    /// LIVEOPS_28D_V1: four weekly events take turns, Monday to Monday UTC. A day counts once something fitting was
    /// committed in it, however much; 2, 4 and 5 days earn a cosmetic each. What was reached but not claimed is handed over later.
    /// </summary>
    public static partial class Festivals
    {
        public const string ClaimEndpoint = "event.claim", WearEndpoint = "cosmetic.wear";
        public const string FamilyWin = "rewarded_pve_wins_with_family";
        internal static readonly string[] Slots = { "badge", "frame", "card" };

        internal static bool Handles(string endpoint) => endpoint is ClaimEndpoint or WearEndpoint;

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
                default: return new[] { "badge.guest", festival > 0 ? "badge.festival." + festival : "badge.stall", "card.season." + cycle };
            }
        }

        internal static int SlotOf(string id) => id == null ? -1 : Array.IndexOf(Slots, id.Split('.')[0]);

        static int Count(int days) { int n = 0; for (; days != 0; days &= days - 1) n++; return n; }

        static bool Open(IslandState s) => s.Festival.Enabled && s.Account.TutorialDone;

        /// <summary>Starts the week of <paramref name="now"/>, after handing over what the last one still owes.</summary>
        internal static void Roll(IslandState s, long now)
        {
            var book = s.Festival;
            long week = QuestProgress.Week(now);
            if (!Open(s) || book.Week == week) return;
            if (book.Week != 0)
            {
                var rewards = Rewards(book.Week);
                bool any = false;
                for (int i = 0; i < Milestones.Length; i++)
                    if (Count(book.Days) >= Milestones[i] && (book.Claimed >> i & 1) == 0) any |= book.Owned.Add(rewards[i]);
                if (any) s.Mail.Add(new MailState
                {
                    Id = "EVT@w" + book.Week, Kind = "notice", CreatedAt = now, ExpiresAt = now + 30 * 86400,
                    Title = new Text2("Quà sự kiện đã vào bộ trưng bày", "Event rewards are in your showcase"),
                    Body = new Text2("Sự kiện tuần trước đã hết. Quà bạn đạt được mà chưa nhận đã được cất giúp trong hồ sơ thủ lĩnh.",
                        "Last week's event is over. The rewards you earned but did not claim are kept in your leader profile."),
                });
            }
            book.Week = week;
            book.Days = book.Claimed = 0;
        }

        /// <summary>Something the server just committed. Work from before this week never counts.</summary>
        internal static void Mark(IslandState s, string trigger, long at)
        {
            if (!Open(s) || s.Festival.Week != QuestProgress.Week(at) || !Weeks[Template(s.Festival.Week)].triggers.Contains(trigger)) return;
            s.Festival.Days |= 1 << (int)((QuestProgress.Day(at) + 3) % 7);
        }

        internal static void Mark(IslandState s, FakeReceipt r, long at)
        {
            if (!r.Accepted || !Open(s)) return;
            foreach (var progress in r.ProgressDelta) if (progress.Value > 0) Mark(s, progress.Key, at);
            if (r.Battle == null || !r.ProgressDelta.ContainsKey("rewarded_pve_wins")) return;
            var honoured = FamiliesOf(s.Festival.Week);
            if (r.Battle.Team.Any(id => id != null && honoured.Contains(SpeciesCatalog.P1.Get(s.AnyDragon(id)?.SpeciesId)?.FamilyId))) Mark(s, FamilyWin, at);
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
            int step = Array.FindIndex(Milestones, m => m.ToString(System.Globalization.CultureInfo.InvariantCulture) == target);
            if (step < 0) return "TARGET_INVALID";
            if (payload != "week=" + book.Week.ToString(System.Globalization.CultureInfo.InvariantCulture)) return "NOT_READY"; // last week's button
            if ((book.Claimed >> step & 1) != 0) return "ALREADY_CLAIMED";
            if (Count(book.Days) < Milestones[step]) return "NOT_READY";
            book.Claimed |= 1 << step;
            book.Owned.Add(Rewards(book.Week)[step]);
            return null;
        }
    }
}
