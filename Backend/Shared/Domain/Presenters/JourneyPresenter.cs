using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    public sealed class JourneyCardVM
    {
        public int Number;
        public string StepText;
        public string RewardText;
        public string ChipText;
        /// <summary>"Đi tới": đích deeplink; null khi bước chưa có màn để tới.</summary>
        public ActionVM Go;
    }

    /// <summary>
    /// Thẻ "Hành trình đầu tiên" (S04 §5, D02-Tutorial-Detail §4): một mục tiêu mỗi lần, "Bước {n}/10 · {mục tiêu}" + thưởng
    /// + Đi tới. Máy chủ ghi cờ hoàn thành (completion_event, retroactive) và cộng thưởng; client chỉ đọc cờ.
    /// Bước 10 là P2 (Học viện) nên khi P2 tắt đổi thành "Nâng Nhà chính lên cấp 4" cùng thưởng (S04 §5 chốt).
    /// </summary>
    public static class JourneyPresenter
    {
        public const int Total = 10;
        public const string Road = "island.place_road", Tree = "island.clear_obstacle";
        public const string Paved = "TUT_018.road5", Clearing = "TUT_018.tree_due";
        public static string Tile(int x, int y) => System.FormattableString.Invariant($"road:{x}:{y}");
        public static string TreeCell(int x, int y) => System.FormattableString.Invariant($"OBS_002:{x}:{y}");
        public static string StarterAction(IslandState s)
        {
            if (!s.Account.TutorialDone || s.Account.TutorialFlags.Contains("road_and_obstacle")) return null;
            if (!s.Account.TutorialFlags.Contains(Paved)) return Road;
            return s.Quests.Lifetime.ContainsKey(Clearing) ? null : Tree;
        }
        /// <summary>Cờ thay cho bước 10 khi P2 tắt (client tự đặt tên; chưa có trong tutorial_steps.json).</summary>
        public const string FallbackEvent = "hq4";
        public const int FallbackHq = 4;

        public static string EventOf(JourneyStepDef d) => d.Feature == "P1" ? d.CompletionEvent : FallbackEvent;

        public static JourneyStepDef Current(IslandState s)
        {
            if (!s.Account.TutorialDone) return null;
            foreach (var d in JourneyCatalog.Steps)
                if (!s.Account.TutorialFlags.Contains(EventOf(d))) return d;
            return null;
        }

        public static string Goal(JourneyStepDef d, Lang lang) =>
            d.Feature == "P1" ? d.Name.Get(lang) : Loc.Format("ui.journey.hq", lang, ("n", FallbackHq.ToString()));

        public static string Target(IslandState s, JourneyStepDef d)
        {
            switch (d.CompletionEvent)
            {
                case "farm_second_collect":
                    var farm = s.Buildings.Find(b => b.TypeId == TutorialPresenter.FarmType);
                    return farm != null ? "building?id=" + farm.Id : null;
                case "woodshop_built":
                case "stone_mine_built":
                case "warehouse_built":
                    return "build_catalog";
                case "dragon_support_assigned": return "dragon_list";
                case "second_egg_started": return "hatch";
                case "road_and_obstacle": return StarterAction(s);
                default:
                    var hq = TutorialPresenter.Hq(s);
                    return hq != null ? "building?id=" + hq.Id + "&tab=up" : null;
            }
        }

        public static JourneyCardVM Card(IslandState s, Lang lang, QuestCatalog quests)
        {
            var d = Current(s);
            if (d == null) return null;
            var vm = new JourneyCardVM
            {
                Number = d.Number,
                StepText = Loc.Format("ui.journey.step", lang, ("n", d.Number.ToString()), ("total", Total.ToString()), ("goal", Goal(d, lang))),
                ChipText = Loc.Format("ui.journey.chip", lang, ("n", d.Number.ToString()), ("total", Total.ToString())),
            };
            var parts = new List<string>();
            var rewards = new List<QuestReward>();
            foreach (var (id, qty) in d.Rewards) rewards.Add(new QuestReward { Type = QuestReward.Kind.Resource, Id = id, Qty = qty });
            if (rewards.Count > 0) parts.Add(QuestPresenter.RewardSummary(rewards, lang, quests));
            if (d.RewardEgg) parts.Add(Loc.Get("ui.journey.egg", lang));
            if (d.BuilderUnlock > 0) parts.Add(Loc.Format("ui.journey.builder", lang, ("n", d.BuilderUnlock.ToString())));
            vm.RewardText = string.Join(" · ", parts);
            string target = Target(s, d);
            if (d.Number == 2)
            {
                vm.RewardText = Loc.Get(target == Road ? "ui.journey.road" : target == Tree ? "ui.journey.tree" : "ui.journey.clearing", lang);
                if (target != null) vm.Go = new ActionVM { UxId = "journey.go", LabelText = Loc.Get(target == Road ? "ui.journey.pave" : "ui.journey.clear", lang), Target = target };
            }
            else if (target != null) vm.Go = new ActionVM { UxId = "journey.go", LabelText = Loc.Get("ui.quest.go", lang), Target = target };
            return vm;
        }
    }
}
