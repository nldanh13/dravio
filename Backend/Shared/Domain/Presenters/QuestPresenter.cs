using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Nhiệm vụ K3 (S50, H05 §5, UX08 E1): tab Chính · Ngày · Tuần, dòng 72 dp sắp nhận được → đang làm (tiến độ cao
    /// trước) → khóa → đã nhận. Tab Hành trình mở màn story (S27).
    /// </summary>
    public static class QuestPresenter
    {
        /// <summary>Tối đa dòng "đang làm" ở tab Chính (S50 §1: hiện tối đa 3 đang mở).</summary>
        public const int MainActiveMax = 3;
        /// <summary>Dòng chính đã nhận còn hiện (mờ, cuối danh sách) trong 24 giờ.</summary>
        public const long ClaimedVisibleSeconds = 86400;

        public static readonly QuestTab[] Tabs = { QuestTab.Main, QuestTab.Daily, QuestTab.Weekly };

        public static string TabId(QuestTab t) => t == QuestTab.Main ? "main" : t == QuestTab.Daily ? "daily" : "weekly";

        public static QuestTab ParseTab(string id) =>
            id == "daily" ? QuestTab.Daily : id == "weekly" ? QuestTab.Weekly : QuestTab.Main;

        /// <summary>Khóa quyền lợi (entitlement) của một nhiệm vụ: một lần theo id, ngày/tuần kèm kỳ.</summary>
        public static string ClaimKey(QuestDef q, QuestProgress p) =>
            q.Tab == QuestTab.Main ? q.Id : q.Tab == QuestTab.Daily ? q.Id + "@" + p.DayId : q.Id + "@" + p.WeekId;

        public static string PeriodId(QuestDef q, QuestProgress p) =>
            q.Tab == QuestTab.Main ? "" : q.Tab == QuestTab.Daily ? "d" + p.DayId : "w" + p.WeekId;

        public static long Progress(IslandState s, QuestDef q, QuestCatalog cat)
        {
            var p = s.Quests;
            if (q.Tab == QuestTab.Main)
                return q.Event == "hq_level" ? s.Account.HqLevel : Get(p.Lifetime, q.Event);
            if (q.Event == "daily_claimed") return DailyClaimedCount(s, cat);
            return Get(q.Tab == QuestTab.Daily ? p.Daily : p.Weekly, q.Event);
        }

        static long Get(Dictionary<string, long> d, string k) => d.TryGetValue(k, out var v) ? v : 0;

        public static int DailyClaimedCount(IslandState s, QuestCatalog cat)
        {
            int n = 0;
            foreach (var q in cat.Daily) if (s.Quests.Claimed.ContainsKey(ClaimKey(q, s.Quests))) n++;
            return n;
        }

        public static QuestRowState State(IslandState s, QuestDef q, QuestCatalog cat)
        {
            if (s.Quests.Claimed.ContainsKey(ClaimKey(q, s.Quests))) return QuestRowState.Claimed;
            if (!s.Account.TutorialDone) return QuestRowState.Locked; // unlock_requirements.tutorial_done
            if (q.Previous != null && !s.Quests.Claimed.ContainsKey(q.Previous)) return QuestRowState.Locked;
            return Progress(s, q, cat) >= q.Threshold ? QuestRowState.Claimable : QuestRowState.Active;
        }

        /// <summary>Nhiệm vụ chính đang hiện của mỗi chuỗi: cái chưa nhận đầu tiên.</summary>
        public static List<QuestDef> MainHeads(IslandState s, QuestCatalog cat)
        {
            var heads = new List<QuestDef>();
            foreach (var q in cat.Main)
            {
                if (s.Quests.Claimed.ContainsKey(q.Id)) continue;
                if (q.Previous != null && !s.Quests.Claimed.ContainsKey(q.Previous)) continue;
                heads.Add(q);
            }
            return heads;
        }

        /// <summary>Số nhận được trên mọi tab (huy hiệu nút Nhiệm vụ HUD).</summary>
        public static int ClaimableCount(IslandState s, QuestCatalog cat)
        {
            int n = 0;
            foreach (var t in Tabs) n += ClaimableIn(s, t, cat).Count;
            return n;
        }

        public static List<QuestDef> ClaimableIn(IslandState s, QuestTab tab, QuestCatalog cat)
        {
            var list = new List<QuestDef>();
            var source = tab == QuestTab.Main ? MainHeads(s, cat) : tab == QuestTab.Daily ? cat.Daily : cat.Weekly;
            foreach (var q in source) if (State(s, q, cat) == QuestRowState.Claimable) list.Add(q);
            if (tab == QuestTab.Daily && cat.DailyChestDef != null && State(s, cat.DailyChestDef, cat) == QuestRowState.Claimable)
                list.Add(cat.DailyChestDef);
            return list;
        }

        public static QuestScreenVM Screen(IslandState s, QuestTab tab, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Quests;
            var vm = new QuestScreenVM { Tab = tab };
            foreach (var t in Tabs)
                vm.Tabs.Add(new TabVM
                {
                    Id = TabId(t), LabelText = Loc.Get("ui.quest.tab." + TabId(t), lang), Selected = t == tab,
                    Dot = ClaimableIn(s, t, cat).Count > 0,
                });

            var rows = new List<QuestRowVM>();
            if (tab == QuestTab.Main)
            {
                var active = new List<QuestRowVM>();
                foreach (var q in MainHeads(s, cat))
                {
                    var row = Row(s, q, now, lang, rules);
                    if (row.State == QuestRowState.Active) active.Add(row);
                    else rows.Add(row);
                }
                active.Sort((a, b) => b.Progress01.CompareTo(a.Progress01));
                rows.AddRange(active.GetRange(0, Math.Min(MainActiveMax, active.Count)));
                foreach (var q in cat.Main)
                    if (s.Quests.Claimed.TryGetValue(q.Id, out var at) && now - at < ClaimedVisibleSeconds)
                        rows.Add(Row(s, q, now, lang, rules));
            }
            else
            {
                foreach (var q in tab == QuestTab.Daily ? cat.Daily : cat.Weekly) rows.Add(Row(s, q, now, lang, rules));
                long reset = tab == QuestTab.Daily ? QuestProgress.NextDayAt(now) : QuestProgress.NextWeekAt(now);
                vm.ResetText = Loc.Format("ui.quest.reset_in", lang, ("t", Fmt.Duration(reset - now, lang)));
                vm.Points = Points(s, tab, now, lang, rules);
            }
            // nhận được → đang làm (tiến độ cao trước) → khóa → đã nhận; giữ thứ tự dữ liệu khi bằng nhau.
            var ordered = new List<(QuestRowVM row, int i)>();
            for (int i = 0; i < rows.Count; i++) ordered.Add((rows[i], i));
            ordered.Sort((a, b) =>
            {
                int c = ((int)a.row.State).CompareTo((int)b.row.State);
                if (c != 0) return c;
                if (a.row.State == QuestRowState.Active) c = b.row.Progress01.CompareTo(a.row.Progress01);
                return c != 0 ? c : a.i.CompareTo(b.i);
            });
            foreach (var o in ordered) vm.Rows.Add(o.row);

            int claimable = ClaimableIn(s, tab, cat).Count;
            if (claimable >= 2)
                vm.ClaimAll = DragonPresenter.WriteAction(s, lang, "quest.claim_all", QuestCatalog.ClaimEndpoint,
                    Loc.Format("ui.quest.claim_all", lang, ("n", claimable.ToString())), pendingKey: "quest_all", blockedReasonKey: null);
            if (vm.Rows.Count == 0) vm.EmptyText = Loc.Get("ui.quest.empty", lang);
            return vm;
        }

        static QuestPointsVM Points(IslandState s, QuestTab tab, long now, Lang lang, P1Rules rules)
        {
            var cat = rules.Quests;
            if (tab == QuestTab.Daily)
            {
                var chest = cat.DailyChestDef;
                long have = DailyClaimedCount(s, cat);
                var state = State(s, chest, cat);
                var p = new QuestPointsVM
                {
                    Value01 = Math.Min(1f, (float)have / chest.Threshold),
                    Text = Loc.Format("ui.quest.points.daily", lang, ("a", Math.Min(have, chest.Threshold).ToString()), ("b", chest.Threshold.ToString())),
                    Marks = new[] { 1f },
                    ChestState = state,
                };
                string reason = state == QuestRowState.Claimed ? "ui.quest.chest.claimed"
                    : state == QuestRowState.Claimable ? null : "ui.quest.chest.need";
                p.Chest = DragonPresenter.WriteAction(s, lang, "quest.points.chest", QuestCatalog.ClaimEndpoint,
                    Loc.Get("ui.quest.chest", lang), pendingKey: "quest:" + chest.Id, blockedReasonKey: reason);
                if (reason == "ui.quest.chest.need")
                    p.Chest.DisabledReasonText = Loc.Format("ui.quest.chest.need", lang, ("n", (chest.Threshold - have).ToString()));
                p.Chest.TargetId = chest.Id;
                p.Chest.Payload = "period_id=" + PeriodId(chest, s.Quests);
                return p;
            }
            // Tuần: số ngày hoàn thành (daily_complete) trên mốc lớn nhất; vạch tại các mốc daily_complete.
            long max = 1;
            var marks = new List<long>();
            foreach (var q in cat.Weekly)
                if (q.Event == "daily_complete") { max = Math.Max(max, q.Threshold); marks.Add(q.Threshold); }
            long days = Get(s.Quests.Weekly, "daily_complete");
            var mk = new List<float>();
            foreach (var m in marks) if (!mk.Contains((float)m / max)) mk.Add((float)m / max);
            return new QuestPointsVM
            {
                Value01 = Math.Min(1f, (float)days / max),
                Text = Loc.Format("ui.quest.points.weekly", lang, ("a", Math.Min(days, max).ToString()), ("b", max.ToString())),
                Marks = mk.ToArray(),
            };
        }

        public static QuestRowVM Row(IslandState s, QuestDef q, long now, Lang lang, P1Rules rules)
        {
            var state = State(s, q, rules.Quests);
            long p = Math.Min(Progress(s, q, rules.Quests), q.Threshold);
            var row = new QuestRowVM
            {
                QuestId = q.Id,
                State = state,
                NameText = q.Name.HasValue ? q.Name.Value.Get(lang) : Loc.Format("ui.quest.trig." + q.Event, lang, ("n", Fmt.Number(q.Threshold, NumberStyle.Full, lang))),
                DescText = q.Description.HasValue ? q.Description.Value.Get(lang) : null,
                Progress01 = state == QuestRowState.Claimed ? 1f : (float)p / Math.Max(1, q.Threshold),
                ProgressText = Fmt.Number(state == QuestRowState.Claimed ? q.Threshold : p, NumberStyle.Full, lang) + "/" + Fmt.Number(q.Threshold, NumberStyle.Full, lang),
                Kind = Kind(q.Event),
            };
            if (state == QuestRowState.Locked)
                row.LockText = s.Account.TutorialDone ? Loc.Get("ui.quest.locked_prev", lang) : Loc.Get("ui.quest.locked_tutorial", lang);

            // Tối đa 3 biểu tượng thưởng + "+{n}" (S50 §3).
            for (int i = 0; i < q.Rewards.Length; i++)
            {
                if (i == 3) { row.MoreRewardsText = "+" + (q.Rewards.Length - 3); break; }
                row.Rewards.Add(Reward(q.Rewards[i], lang, rules.Quests));
            }

            if (state == QuestRowState.Claimable)
            {
                row.Claim = DragonPresenter.WriteAction(s, lang, "quest.row.claim", QuestCatalog.ClaimEndpoint,
                    Loc.Get("ui.quest.claim", lang), pendingKey: "quest:" + q.Id, blockedReasonKey: null);
                row.Claim.TargetId = q.Id;
                row.Claim.Payload = "period_id=" + PeriodId(q, s.Quests);
            }
            else if (state == QuestRowState.Active)
            {
                string target = Target(s, q.Event, now, rules);
                // UI_quest_track là thao tác cục bộ: chỉ điều hướng. Không có đích thì ẩn nút (H05 §5).
                if (target != null)
                    row.Go = new ActionVM { UxId = "quest.row.go", LabelText = Loc.Get("ui.quest.go", lang), Target = target };
            }
            return row;
        }

        public static RewardVM Reward(QuestReward r, Lang lang, QuestCatalog cat)
        {
            var vm = new RewardVM { Id = r.Id, AmountText = Fmt.Number(r.Qty, NumberStyle.Hud, lang) };
            switch (r.Type)
            {
                case QuestReward.Kind.Resource:
                    vm.IsResource = r.Id != "leader_xp";
                    vm.NameText = Loc.Get("res." + r.Id, lang);
                    vm.Initial = r.Id == "leader_xp" ? "XP" : null;
                    vm.Category = r.Id == "leader_xp" ? "leader_xp" : null;
                    break;
                case QuestReward.Kind.Item:
                    // Bảng nhiệm vụ chỉ có tên vật phẩm thưởng nhiệm vụ; thưởng PvE (Quặng thô…) lấy tên ở danh mục vật phẩm.
                    var item = ItemCatalog.P1.Get(r.Id);
                    vm.Category = item?.Category;
                    vm.NameText = cat.ItemNames.TryGetValue(r.Id, out var n) ? n.Get(lang)
                        : item != null ? item.Name.Get(lang) : Loc.Get("ui.craft.kind.item", lang);
                    vm.Initial = vm.NameText.Substring(0, 1);
                    break;
                default:
                    vm.Category = "egg";
                    vm.NameText = Loc.Format("ui.quest.egg", lang,
                        ("species", cat.SpeciesNames.TryGetValue(r.Id, out var sp) ? sp.Get(lang) : r.Id));
                    vm.Initial = vm.NameText.Substring(0, 1);
                    break;
            }
            return vm;
        }

        /// <summary>Một dòng tóm tắt phần thưởng cho toast: "+100 Vàng · +50 XP".</summary>
        public static string RewardSummary(IEnumerable<QuestReward> rewards, Lang lang, QuestCatalog cat)
        {
            var parts = new List<string>();
            foreach (var r in rewards)
            {
                var vm = Reward(r, lang, cat);
                parts.Add(r.Type == QuestReward.Kind.Egg ? vm.NameText : "+" + vm.AmountText + " " + vm.NameText);
            }
            return string.Join(" · ", parts);
        }

        /// <summary>Điểm vào sâu của "Đi tới" theo sự kiện tiến độ (navigation_target → router H01 §6).</summary>
        public static string Target(IslandState s, string ev, long now, P1Rules rules)
        {
            switch (ev)
            {
                case "hq_level":
                {
                    var hq = s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
                    return hq != null ? "building?id=" + hq.Id + "&tab=up" : "build_catalog";
                }
                case "collect_gold": return Producer(s, "gold", rules);
                case "collect_food": return Producer(s, "food", rules);
                case "collect_wood": return Producer(s, "wood", rules);
                case "collect_stone": return Producer(s, "stone", rules);
                case "collect_any":
                {
                    // Công trình có hàng để thu trước; không có thì công trình sản xuất đầu tiên.
                    BuildingState first = null;
                    foreach (var b in s.Buildings)
                    {
                        if (!BuildingPresenter.IsProducer(b)) continue;
                        if (BuildingPresenter.BufferNow(b, now) >= 1) return "building?id=" + b.Id;
                        if (first == null) first = b;
                    }
                    return first != null ? "building?id=" + first.Id : "build_catalog";
                }
                case "feed_food": return "dragon_list";
                case "visit_dragon_profile": return s.Dragons.Count > 0 ? "dragon_profile?id=" + s.Dragons[0].Id : null;
                case "build_steps":
                case "build_steps_or_pve_win": return "build_catalog";
                case "hatch_eggs": return "hatch";
                case "pve_first_wins":
                case "rewarded_pve_wins": return "pve";
                case "breed_eggs": return "breed";
                default: return null; // daily_complete: không có đích
            }
        }

        static string Producer(IslandState s, string res, P1Rules rules)
        {
            var b = s.Buildings.Find(x => rules.Buildings.Get(x.TypeId)?.Produces == res);
            return b != null ? "building?id=" + b.Id : "build_catalog";
        }

        /// <summary>Loại nhiệm vụ cho biểu tượng trái dòng: collect · build · dragon · pve · other.</summary>
        public static string Kind(string ev)
        {
            if (ev.StartsWith("collect")) return "collect";
            if (ev == "hq_level" || ev.StartsWith("build")) return "build";
            if (ev == "feed_food" || ev.Contains("dragon") || ev == "hatch_eggs" || ev == "breed_eggs") return "dragon";
            if (ev.Contains("pve")) return "pve";
            return "other";
        }
    }
}
