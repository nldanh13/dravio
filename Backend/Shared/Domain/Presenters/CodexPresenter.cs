using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Codex loài (S53, H05 §8). Bốn trạng thái: chưa biết (bóng "???", không lộ tên/hình) · đã thấy · từng sở hữu ("Đã thả") ·
    /// đang có ("×n"). Thả rồng không làm lùi trạng thái. Tab Tiến hóa ẩn vì hồ sơ phát hành tắt tiến hóa; mốc nhận chưa có thao tác.
    /// </summary>
    public static class CodexPresenter
    {
        public static CodexState State(IslandState s, string speciesId, out int count)
        {
            count = 0;
            foreach (var d in s.Dragons) if (d.SpeciesId == speciesId) count++;
            if (count > 0) return CodexState.Owned;
            if (s.CodexSpecies.Contains(speciesId)) return CodexState.OwnedBefore;
            if (s.CodexSeen.Contains(speciesId)) return CodexState.Seen;
            return CodexState.Unknown;
        }

        /// <summary>Nguồn loài theo dữ liệu: hướng dẫn, thắng màn PvE lần đầu, nhiệm vụ chính.</summary>
        public static string Where(SpeciesDef sp, Lang lang)
        {
            if (sp.Source == "tutorial") return Loc.Get("ui.codex.src.tutorial", lang);
            if (sp.Source.StartsWith("PVE_")) return Loc.Format("ui.codex.src.pve", lang, ("n", int.Parse(sp.Source.Substring(4)).ToString()));
            return Loc.Get("ui.codex.src.quest", lang);
        }

        /// <summary>Gợi ý nơi gặp chỉ khi vùng đó đã mở (màn PvE không khóa).</summary>
        static bool SourceOpen(IslandState s, SpeciesDef sp, P1Rules rules)
        {
            if (!sp.Source.StartsWith("PVE_")) return true;
            var st = rules.Pve.Get(sp.Source);
            return st != null && PvePresenter.LockReason(s, st, Lang.Vi) == null;
        }

        static readonly string[] FamilyOrder = { "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" };
        public static readonly string[] Elements = { "wood", "fire", "earth", "water", "wind", "ice", "lightning", "light", "dark" };

        public static CodexScreenVM Screen(IslandState s, string selectedId, string family, string element, Lang lang, P1Rules rules)
        {
            var cat = rules.Species;
            int open = 0;
            foreach (var sp in cat.All)
            {
                var st = State(s, sp.Id, out _);
                if (st == CodexState.Owned || st == CodexState.OwnedBefore) open++;
            }
            var vm = new CodexScreenVM
            {
                ProgressText = Loc.Format("ui.codex.progress", lang, ("a", open.ToString()), ("b", cat.All.Count.ToString())),
                FamilyFilterText = Loc.Format("ui.codex.filter.family", lang,
                    ("f", family != null && cat.Families.TryGetValue(family, out var fn) ? fn : Loc.Get("ui.codex.filter.all", lang))),
                ElementFilterText = Loc.Format("ui.codex.filter.element", lang,
                    ("e", element != null ? Loc.Get("element." + element, lang) : Loc.Get("ui.codex.filter.all", lang))),
            };

            SpeciesDef selected = null, first = null;
            foreach (var fam in FamilyOrder)
            {
                if (family != null && fam != family) continue;
                var g = new CodexGroupVM { FamilyId = fam, HeaderText = cat.Families.TryGetValue(fam, out var name) ? name : fam };
                foreach (var sp in cat.All)
                {
                    if (sp.FamilyId != fam) continue;
                    var st = State(s, sp.Id, out int n);
                    // Lọc nguyên tố không được lộ nguyên tố của loài chưa biết.
                    if (element != null && (st == CodexState.Unknown || sp.Element != element)) continue;
                    bool known = st != CodexState.Unknown;
                    g.Cells.Add(new CodexCellVM
                    {
                        SpeciesId = sp.Id,
                        State = st,
                        NameText = known ? sp.Name.Get(lang) : Loc.Get("ui.codex.unknown", lang),
                        ElementId = known ? sp.Element : null,
                        BadgeText = st == CodexState.Owned ? Loc.Format("ui.codex.count", lang, ("n", n.ToString()))
                            : st == CodexState.OwnedBefore ? Loc.Get("ui.codex.released", lang) : null,
                    });
                    if (first == null) first = sp;
                    if (sp.Id == selectedId) selected = sp;
                }
                if (g.Cells.Count > 0) vm.Groups.Add(g);
            }
            if (vm.Groups.Count == 0) { vm.EmptyText = Loc.Get("ui.codex.empty", lang); return vm; }
            selected = selected ?? first;
            foreach (var g in vm.Groups) foreach (var c in g.Cells) c.Selected = c.SpeciesId == selected.Id;
            vm.Detail = Detail(s, selected, lang, rules);
            return vm;
        }

        public static CodexDetailVM Detail(IslandState s, SpeciesDef sp, Lang lang, P1Rules rules)
        {
            var st = State(s, sp.Id, out int n);
            var vm = new CodexDetailVM { SpeciesId = sp.Id, State = st };
            if (st == CodexState.Unknown)
            {
                vm.TitleText = Loc.Get("ui.codex.unknown", lang);
                vm.StateText = Loc.Get("ui.codex.unknown_detail", lang);
                if (SourceOpen(s, sp, rules)) vm.WhereText = Loc.Format("ui.codex.hint", lang, ("w", Where(sp, lang)));
                return vm;
            }
            vm.TitleText = sp.Name.Get(lang);
            vm.StateText = st == CodexState.Owned ? Loc.Format("ui.codex.state.owned", lang, ("n", n.ToString()))
                : Loc.Get(st == CodexState.OwnedBefore ? "ui.codex.state.owned_before" : "ui.codex.state.seen", lang);
            vm.FamilyText = rules.Species.Families.TryGetValue(sp.FamilyId, out var f) ? Loc.Format("ui.hatch.family", lang, ("f", f)) : null;
            vm.ElementId = sp.Element;
            vm.ElementText = Loc.Get("element." + sp.Element, lang);
            vm.WhereText = Loc.Format("ui.codex.where", lang, ("w", Where(sp, lang)));
            // Đã thấy: không chỉ số; từng sở hữu/đang có: đầy đủ.
            if (st == CodexState.Seen) return vm;
            vm.SizeText = Loc.Get("ui.hatch.size." + sp.Size, lang);
            vm.NicheText = Loc.Format("ui.codex.niche", lang, ("t", sp.Niche.Get(lang)));
            if (st == CodexState.Owned)
                vm.ViewDragons = new ActionVM { UxId = "codex.view_dragons", LabelText = Loc.Get("ui.codex.view_dragons", lang), Target = "dragon_list" };
            return vm;
        }
    }
}
