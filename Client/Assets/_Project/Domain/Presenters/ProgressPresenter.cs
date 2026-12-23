using System;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>
    /// S54 Tiến trình Nhà chính (D20.41, H05 §6, H01 K3): chỉ đọc. Mốc kế tiếp từ hq_levels_release/building_levels_release,
    /// mở khóa ở cấp kế từ buildings.unlock_hq, pve_stages.unlock_hq, island_expansions.unlock_hq và sức chứa rồng.
    /// Không dự báo kinh tế (không "đủ sau n giờ"), không gợi ý tự động.
    /// </summary>
    public static class ProgressPresenter
    {
        public static ProgressVM Screen(IslandState s, long now, Lang lang, P1Rules rules)
        {
            int hq = s.Account.HqLevel;
            var def = rules.Buildings.Get(BuildingCatalog.Hq);
            var hqBuilding = s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
            var vm = new ProgressVM
            {
                TitleText = Loc.Get("ui.progress.title", lang),
                CurrentText = Loc.Format("ui.progress.current", lang, ("n", hq.ToString())),
            };
            if (hqBuilding != null)
                vm.GoHq = new ActionVM { UxId = "progress.go_hq", LabelText = Loc.Get("ui.progress.go_hq", lang), Target = "building?id=" + hqBuilding.Id };

            var next = def?.Level(hq + 1);
            if (next == null)
            {
                vm.MaxText = Loc.Get("ui.progress.max", lang);
                return vm;
            }
            vm.NextText = Loc.Format("ui.progress.next", lang, ("n", (hq + 1).ToString()));
            foreach (var (res, amount) in next.CostEachStep)
            {
                long have = s.Balance(res);
                vm.Cost.Add(new CostLineVM
                {
                    ResourceId = res,
                    NameText = Loc.Get("res." + res, lang),
                    Need = amount,
                    Have = have,
                    NeedText = Fmt.Number(amount, NumberStyle.Full, lang),
                    HaveText = Fmt.Number(have, NumberStyle.Hud, lang),
                    IsShort = have < amount,
                });
            }
            vm.TimeText = Loc.Format("ui.bld.time", lang, ("t", Fmt.Duration(next.SecondsEachStep * Math.Max(1, next.Steps), lang)));

            var job = hqBuilding == null ? null : s.BuildJobOn(hqBuilding.Id);
            if (job != null)
            {
                long left = Math.Max(0, job.EndAt - now);
                vm.JobText = left > 0
                    ? Loc.Format("ui.bld.job", lang, ("n", job.TargetLevel.ToString()), ("t", Fmt.Duration(left, lang)))
                    : Loc.Get("ui.bld.job_done", lang);
            }
            else
            {
                int free = BuildingPresenter.FreeBuilders(s);
                vm.Conditions.Add((free > 0, Loc.Format("ui.progress.cond.builder", lang, ("n", free.ToString()))));
            }
            bool enough = vm.Cost.TrueForAll(c => !c.IsShort);
            vm.Conditions.Add((enough, Loc.Get(enough ? "ui.progress.cond.res_ok" : "ui.progress.cond.res_short", lang)));

            int n = hq + 1;
            vm.UnlocksHeadText = Loc.Format("ui.progress.unlocks", lang, ("n", n.ToString()));
            int a0 = rules.ActiveCapAt(hq), a1 = rules.ActiveCapAt(n);
            if (a1 > a0) vm.Unlocks.Add(("dragon", Loc.Format("ui.progress.u.active", lang, ("a", a0.ToString()), ("b", a1.ToString()))));
            int o0 = rules.OwnedCap(hq), o1 = rules.OwnedCap(n);
            if (o1 > o0) vm.Unlocks.Add(("dragon", Loc.Format("ui.progress.u.owned", lang, ("a", o0.ToString()), ("b", o1.ToString()))));
            vm.Unlocks.Add(("building", Loc.Format("ui.progress.u.level_cap", lang, ("n", n.ToString()))));
            foreach (var b in rules.Buildings.All)
            {
                if (b.TypeId == BuildingCatalog.Hq) continue;
                if (b.UnlockHq == n)
                    vm.Unlocks.Add(("building", Loc.Format("ui.progress.u.building", lang, ("name", b.Name.Get(lang)))));
                else if (b.SecondInstanceHq == n)
                    vm.Unlocks.Add(("building", Loc.Format("ui.progress.u.second", lang, ("name", b.Name.Get(lang)))));
            }
            foreach (var st in rules.Pve.Stages)
                if (st.UnlockHq == n)
                    vm.Unlocks.Add(("pve", Loc.Format("ui.progress.u.pve", lang, ("name", st.Number + ". " + Loc.Get("ui.arena." + st.Id, lang)))));
            foreach (var (eh, grid) in rules.Expansions)
                if (eh == n)
                    vm.Unlocks.Add(("island", Loc.Format("ui.progress.u.expansion", lang, ("n", grid.ToString()))));
            vm.NoteText = Loc.Get("ui.progress.note", lang);
            return vm;
        }
    }
}
