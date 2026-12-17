using System;
using System.Globalization;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    public enum LocalQuestGroup { Ready, Waiting, Claimed }

    // Only project published rows. The v1 catalog supplies copy and a reward
    // preview, never the set of tasks, their progress or the right to claim.
    public sealed class LocalQuestPresentation
    {
        public string QuestId { get; }
        public string PeriodId { get; }
        public LocalQuestGroup Group { get; }
        public string Title { get; }
        public string Goal { get; }
        public string Period { get; }
        public string Progress { get; }
        public float? Fill01 { get; }
        public string RewardText { get; }
        public string RewardResource { get; }
        public LocalP1Command Claim { get; }

        public static LocalQuestPresentation[] Build(SliceSnapshot snapshot, Lang lang)
        {
            if (snapshot?.Quests == null) return Array.Empty<LocalQuestPresentation>();
            return snapshot.Quests.OrderBy(GroupOf)
                .ThenBy(q => q.PeriodId.StartsWith("day:", StringComparison.Ordinal) ? 0 :
                    q.PeriodId.StartsWith("week:", StringComparison.Ordinal) ? 1 : 2)
                .ThenBy(q => q.PeriodId, StringComparer.Ordinal).ThenBy(q => q.Id, StringComparer.Ordinal)
                .Select(q => new LocalQuestPresentation(snapshot, q, lang)).ToArray();
        }

        static LocalQuestGroup GroupOf(SliceSnapshot.QuestRow row) => row.Claimed ? LocalQuestGroup.Claimed :
            row.Claimable ? LocalQuestGroup.Ready : LocalQuestGroup.Waiting;

        LocalQuestPresentation(SliceSnapshot snapshot, SliceSnapshot.QuestRow row, Lang lang)
        {
            QuestId = row.Id;
            PeriodId = row.PeriodId;
            Group = GroupOf(row);
            if (Group == LocalQuestGroup.Ready)
            {
                Claim = LocalP1Command.At(snapshot, LocalP1Action.ClaimQuest, row.Id);
                Claim.PeriodId = row.PeriodId;
            }

            string current = Fmt.Number(row.Progress, NumberStyle.Full, lang);
            var def = snapshot.ConfigVersion == 1 && snapshot.ServerReady && snapshot.CompletedSteps?.Length == 11
                ? QuestCatalog.P1.Get(row.Id) : null;
            if (def == null || !TryPeriod(def, row.PeriodId, lang, out var period) ||
                row.Progress < 0 || row.Progress > def.Threshold)
            {
                Title = row.Id;
                Period = LocalConstructionPresentation.QuestPeriod(row.PeriodId, lang);
                Progress = Loc.Format("ui.local_p1.quest_progress", lang, ("n", current));
                return;
            }

            Period = period;
            string total = Fmt.Number(def.Threshold, NumberStyle.Full, lang);
            Progress = current + " / " + total;
            Fill01 = row.Progress / (float)def.Threshold;
            // In VS1 the chest counts earned tasks, and build events originate
            // from completed construction. Avoid the simulator's broader text.
            Title = def == QuestCatalog.P1.DailyChestDef ? Loc.Format("ui.local_p1.quest_cards.chest", lang, ("n", total))
                : def.Event == "build_steps_or_pve_win" ? Loc.Format("ui.local_p1.quest_cards.build", lang, ("n", total))
                : LocalConstructionPresentation.QuestName(snapshot, row, lang);
            if (Group == LocalQuestGroup.Claimed) return;
            Goal = def.Description?.Get(lang);
            var rewards = def.Rewards.Select(r => QuestPresenter.Reward(r, lang, QuestCatalog.P1)).ToArray();
            RewardResource = rewards.FirstOrDefault(r => r.IsResource)?.Id;
            RewardText = Loc.Format("ui.local_p1.quest_cards.reward", lang,
                ("rewards", string.Join(" · ", rewards.Select(r => r.AmountText + " " + r.NameText))));
        }

        static bool TryPeriod(QuestDef def, string id, Lang lang, out string period)
        {
            period = null;
            if (def.Tab == QuestTab.Main)
            {
                if (id != "lifetime") return false;
                period = LocalConstructionPresentation.QuestPeriod(id, lang);
                return true;
            }
            // WEEKLY_MATERIALS is a simulator-only table, not a VS1 milestone.
            bool weekly = def.Tab == QuestTab.Weekly;
            if (weekly && !def.Id.StartsWith("WKL_", StringComparison.Ordinal)) return false;
            string prefix = weekly ? "week:" : "day:";
            if (!id.StartsWith(prefix, StringComparison.Ordinal)) return false;
            string date = id.Substring(prefix.Length);
            if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) ||
                (weekly && start.DayOfWeek != DayOfWeek.Monday)) return false;
            period = Loc.Format(weekly ? "ui.local_p1.quest_cards.week" : "ui.local_p1.quest_cards.day", lang, ("date", date));
            return true;
        }
    }
}
