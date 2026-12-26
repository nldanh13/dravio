using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Hồ sơ thủ lĩnh K4 (S26, H03 §8, D01-Account-Detail §6, §9). Cấp chỉ từ nhiệm vụ và thành tựu, không có chỉ số
    /// chiến đấu; danh hiệu chỉ trang trí. Xem như người khác thấy: không lộ tài nguyên. Đổi tên, đeo và nhận danh hiệu
    /// chưa có thao tác (<c>UI_leader_rename</c>, <c>UI_leader_title_equip</c>, <c>UI_leader_title_claim</c> là thao tác mới).
    /// </summary>
    public static class LeaderPresenter
    {
        public static readonly string[] Tabs = { "profile", "titles", "history" };

        /// <summary>Tiến độ thành tựu; tiến hóa bị tắt trong hồ sơ phát hành nên thành tựu tiến hóa không hiện.</summary>
        public static long Progress(IslandState s, AchievementDef a)
        {
            switch (a.Event)
            {
                case "owned_species_discovered": return s.CodexSpecies.Count;
                case "pve_first_wins": return Math.Max(s.Pve.FirstWins.Count, Get(s.Quests.Lifetime, a.Event));
                default: return Get(s.Quests.Lifetime, a.Event);
            }
        }

        static long Get(Dictionary<string, long> d, string k) => d.TryGetValue(k, out var v) ? v : 0;

        public static bool Visible(AchievementDef a) => a.Event != "evolve_success";

        public static TitleState State(IslandState s, AchievementDef a) =>
            s.Account.TitlesOwned.Contains(a.Id) ? TitleState.Owned : Progress(s, a) >= a.Threshold ? TitleState.Ready : TitleState.Locked;

        public static string ShortUid(string uid) =>
            string.IsNullOrEmpty(uid) ? "—" : uid.Length <= 13 ? uid : uid.Substring(0, 8) + "…" + uid.Substring(uid.Length - 4);

        public static LeaderScreenVM Screen(IslandState s, long now, Lang lang, P1Rules rules)
        {
            var a = s.Account;
            var cat = rules.Achievements;
            var vm = new LeaderScreenVM
            {
                TitleText = Loc.Get("ui.leader.title", lang),
                NameText = a.LeaderName,
                LevelText = Loc.Format("ui.hud.level", lang, ("n", a.LeaderLevel.ToString())),
                Uid = a.Uid,
                UidShortText = Loc.Format("ui.leader.uid", lang, ("id", ShortUid(a.Uid))),
                NoteText = Loc.Get("ui.leader.note", lang),
            };
            var eq = cat.Get(a.EquippedTitle);
            vm.EquippedTitleText = eq != null && a.TitlesOwned.Contains(eq.Id) ? eq.Title : Loc.Get("ui.leader.no_title", lang);
            if (a.LeaderNextXp.HasValue && a.LeaderLevel < AchievementCatalog.LeaderLevelMax)
            {
                vm.XpText = Fmt.Number(a.LeaderExp, NumberStyle.Full, lang) + "/" + Fmt.Number(a.LeaderNextXp.Value, NumberStyle.Full, lang);
                vm.Xp01 = Math.Min(1f, (float)a.LeaderExp / Math.Max(1, a.LeaderNextXp.Value));
            }
            else
            {
                vm.XpText = Loc.Get("ui.leader.max", lang);
                vm.Xp01 = 1f;
            }

            int species = rules.Species.All.Count;
            vm.Stats.Add(new LeaderStatVM { LabelText = Loc.Get("ui.leader.stat.dragons", lang), ValueText = Fmt.Number(s.OwnedCount, NumberStyle.Full, lang) });
            vm.Stats.Add(new LeaderStatVM { LabelText = Loc.Get("ui.leader.stat.hq", lang), ValueText = Loc.Format("ui.hud.level", lang, ("n", a.HqLevel.ToString())) });
            vm.Stats.Add(new LeaderStatVM
            {
                LabelText = Loc.Get("ui.leader.stat.codex", lang),
                ValueText = species > 0 ? Fmt.Percent(100.0 * s.CodexSpecies.Count / species, lang) : "—",
            });
            vm.Stats.Add(new LeaderStatVM
            {
                LabelText = Loc.Get("ui.leader.stat.days", lang),
                ValueText = a.CreatedAt > 0 ? Loc.Format("ui.leader.days", lang, ("n", ((now - a.CreatedAt) / 86400 + 1).ToString())) : "—",
            });

            int owned = 0, total = 0;
            foreach (var def in cat.All)
            {
                if (!Visible(def)) continue;
                total++;
                var st = State(s, def);
                if (st == TitleState.Owned) owned++;
                long p = Math.Min(Progress(s, def), def.Threshold);
                vm.Titles.Add(new TitleCellVM
                {
                    AchievementId = def.Id,
                    TitleText = def.Title,
                    State = st,
                    Equipped = st == TitleState.Owned && a.EquippedTitle == def.Id,
                    ConditionText = def.Description,
                    ProgressText = st == TitleState.Owned ? Loc.Get("ui.leader.owned", lang)
                        : st == TitleState.Ready ? Loc.Get("ui.leader.ready", lang)
                        : Fmt.Number(p, NumberStyle.Full, lang) + "/" + Fmt.Number(def.Threshold, NumberStyle.Full, lang),
                });
            }
            // Đã có → đã đạt → chưa mở; trong mỗi nhóm giữ thứ tự dữ liệu.
            var order = new List<TitleCellVM>(vm.Titles);
            vm.Titles.Sort((x, y) => x.State != y.State ? x.State.CompareTo(y.State) : order.IndexOf(x).CompareTo(order.IndexOf(y)));
            vm.TitlesHeadText = Loc.Format("ui.leader.titles_head", lang, ("a", owned.ToString()), ("b", total.ToString()));
            vm.HistoryEmptyText = Loc.Get("ui.leader.history_empty", lang);
            return vm;
        }
    }
}
