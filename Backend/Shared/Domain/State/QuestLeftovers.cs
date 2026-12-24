using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.State
{
    /// <summary>
    /// Finished daily and weekly tasks that nobody claimed go to the mailbox when their period ends (D20.19,
    /// <c>completed_unclaimed_to_inbox</c>). The claim keys are written here, so a reward is never paid twice.
    /// </summary>
    static class QuestLeftovers
    {
        const string Prefix = "QST@";
        const long Keep = 7 * 86400;

        /// <summary>Starts the period of <paramref name="now"/>, after posting what the old ones still owe.</summary>
        internal static void Roll(IslandState s, QuestCatalog cat, long now)
        {
            var p = s.Quests;
            if (s.MoreWeekly && s.Account.TutorialDone)
            {
                if (QuestProgress.Day(now) != p.DayId) Daily(s, cat, now);
                if (QuestProgress.Week(now) != p.WeekId)
                    Post(s, cat, cat.Weekly.Concat(cat.Extra), QuestTab.Weekly, now);
            }
            p.Roll(now);
        }

        static void Daily(IslandState s, QuestCatalog cat, long now)
        {
            var p = s.Quests;
            int needed = (int)cat.DailyChestDef.Threshold, before = QuestPresenter.DailyClaimedCount(s, cat);
            // The chest comes last: it opens once enough tasks before it are claimed.
            Post(s, cat, cat.Daily.Append(cat.DailyChestDef), QuestTab.Daily, now);
            if (before >= needed || QuestPresenter.DailyClaimedCount(s, cat) < needed) return;
            foreach (var count in new[] { p.Lifetime, p.Weekly })
                count["daily_complete"] = (count.TryGetValue("daily_complete", out long n) ? n : 0) + 1;
        }

        static void Post(IslandState s, QuestCatalog cat, IEnumerable<QuestDef> quests, QuestTab tab, long now)
        {
            var rewards = new List<QuestReward>();
            foreach (var q in quests)
            {
                if (QuestPresenter.State(s, q, cat) != QuestRowState.Claimable) continue;
                s.Quests.Claimed[QuestPresenter.ClaimKey(q, s.Quests)] = now;
                foreach (var gift in q.Rewards)
                {
                    var same = rewards.Find(r => r.Type == gift.Type && r.Id == gift.Id);
                    if (same != null) same.Qty += gift.Qty;
                    else rewards.Add(new QuestReward { Type = gift.Type, Id = gift.Id, Qty = gift.Qty });
                }
            }
            if (rewards.Count == 0) return;
            // One letter a day would pile up for ever, so finished ones make room for the new one.
            s.Mail.RemoveAll(m => m.Id.StartsWith(Prefix, StringComparison.Ordinal) && (m.ClaimedAt != null || m.ExpiresAt <= now));
            bool daily = tab == QuestTab.Daily;
            s.Mail.Add(new MailState
            {
                Id = Prefix + (daily ? "d" + s.Quests.DayId : "w" + s.Quests.WeekId), Kind = "reward",
                // Counted from the return, so a week away does not cost the reward.
                CreatedAt = now, ExpiresAt = now + Keep,
                Title = daily ? new Text2("Thưởng ngày chưa nhận", "Unclaimed daily rewards") : new Text2("Thưởng tuần chưa nhận", "Unclaimed weekly rewards"),
                Body = daily ? new Text2("Bạn đã làm xong nhưng quên nhận trước khi sang ngày mới.", "You finished these but did not claim them before the new day.")
                    : new Text2("Bạn đã làm xong nhưng quên nhận trước khi sang tuần mới.", "You finished these but did not claim them before the new week."),
                Rewards = rewards.ToArray(),
            });
        }
    }
}
