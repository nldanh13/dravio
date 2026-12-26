using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Túi đồ K3 (S52, H06 §7, UX08 E4, UX09 §3): tab dọc, lưới ô 96, thẻ chi tiết, nút theo loại, hộp Sử dụng tăng tốc.
    /// Cuộn kỹ năng gom một nhóm (ux_specs.bag_presentation). Tab Trang bị ẩn tới khi có kho trang bị; tab Khác ẩn
    /// vì mọi vật phẩm "khác" (mỹ phẩm, bản vẽ, ngọc) là P2.
    /// </summary>
    public static class BagPresenter
    {
        public const string UseEndpoint = "UI_bag_use";
        public const string ScrollGroup = "skill_scroll";

        public static readonly string[] Tabs = { "all", "skill", "evolution", "material", "speedup" };
        public static readonly string[] Sorts = { "type", "qty", "new" };

        public static string TabOf(string category)
        {
            if (category == "skill_book" || category == "skill_scroll") return "skill";
            if (category.StartsWith("evolution")) return "evolution";
            if (category == "material" || category == "enhance_material" || category.StartsWith("socket")) return "material";
            if (category == "speedup" || category == "growth_speedup") return "speedup";
            return "other";
        }

        static readonly string[] CategoryOrder =
        {
            "speedup", "growth_speedup", "skill_book", "skill_scroll", "evolution_fragment", "evolution_essence",
            "evolution_branch_material", "evolution_reset", "material", "enhance_material",
        };

        static int Rank(string category)
        {
            int i = Array.IndexOf(CategoryOrder, category);
            return i < 0 ? CategoryOrder.Length : i;
        }

        static List<(ItemDef def, long qty)> Owned(IslandState s, ItemCatalog cat)
        {
            var list = new List<(ItemDef, long)>();
            foreach (var d in cat.All)
                if (s.Inventory.TryGetValue(d.Id, out var n) && n > 0) list.Add((d, n));
            return list;
        }

        public static bool IsNew(IslandState s, string itemId) => !s.SeenItems.Contains(itemId);

        public static bool HasNew(IslandState s, ItemCatalog cat)
        {
            foreach (var (d, _) in Owned(s, cat)) if (IsNew(s, d.Id)) return true;
            return false;
        }

        public static BagScreenVM Screen(IslandState s, string tab, string group, string sort, string selectedId, long now, Lang lang, P1Rules rules,
            string query = null)
        {
            // Ô tìm (UX08 E4 bag.search): lọc theo tên cả hai ngôn ngữ, bỏ dấu; đang tìm thì không gom nhóm cuộn.
            bool searching = SearchText.Fold(query).Length > 0;
            if (searching) group = null;
            var cat = rules.Items;
            if (Array.IndexOf(Tabs, tab) < 0) tab = "all";
            if (Array.IndexOf(Sorts, sort) < 0) sort = "type";
            if (group != null && tab != "all" && tab != "skill") group = null;
            var vm = new BagScreenVM { Tab = tab, Group = group, Searching = searching, SortText = Loc.Format("ui.bag.sort", lang, ("mode", Loc.Get("ui.bag.sort." + sort, lang))) };
            var owned = Owned(s, cat);
            foreach (var t in Tabs)
            {
                bool dot = false;
                foreach (var (d, _) in owned) if ((t == "all" || TabOf(d.Category) == t) && IsNew(s, d.Id)) dot = true;
                vm.Tabs.Add(new TabVM { Id = t, LabelText = Loc.Get("ui.bag.tab." + t, lang), Selected = t == tab, Dot = dot });
            }

            var items = owned.FindAll(x => (tab == "all" || TabOf(x.def.Category) == tab) && (group == null || x.def.Category == group) &&
                (!searching || SearchText.Matches(query, x.def.Name.Vi, x.def.Name.En)));
            items.Sort((a, b) =>
            {
                int c = 0;
                if (sort == "qty") c = b.qty.CompareTo(a.qty);
                else if (sort == "new") c = IsNew(s, b.def.Id).CompareTo(IsNew(s, a.def.Id));
                if (c == 0) c = Rank(a.def.Category).CompareTo(Rank(b.def.Category));
                return c != 0 ? c : string.CompareOrdinal(a.def.Id, b.def.Id);
            });

            // Gom cuộn kỹ năng thành một ô nhóm ở vị trí cuộn đầu tiên (group_count = số ID khác nhau).
            bool groupAdded = false;
            var scrolls = items.FindAll(x => x.def.Category == ScrollGroup);
            foreach (var (d, qty) in items)
            {
                if (group == null && !searching && d.Category == ScrollGroup)
                {
                    if (groupAdded) continue;
                    groupAdded = true;
                    bool anyNew = scrolls.Exists(x => IsNew(s, x.def.Id));
                    vm.Cells.Add(new BagCellVM
                    {
                        ItemId = ScrollGroup, IsGroup = true, NameText = Loc.Get("ui.bag.scroll_group", lang), Initial = "≡",
                        Category = ScrollGroup, QtyText = Loc.Format("ui.bag.kinds", lang, ("n", scrolls.Count.ToString())), New = anyNew,
                    });
                    continue;
                }
                vm.Cells.Add(new BagCellVM
                {
                    ItemId = d.Id, NameText = d.Name.Get(lang), Initial = d.Name.Get(lang).Substring(0, 1), Category = d.Category,
                    QtyText = Fmt.Number(qty, NumberStyle.Quantity, lang), New = IsNew(s, d.Id),
                });
            }

            if (vm.Cells.Count == 0 && searching)
            {
                vm.EmptyText = Loc.Format("ui.bag.search.none", lang, ("q", query.Trim()));
                vm.EmptyGo = new ActionVM { UxId = "bag.search.clear", LabelText = Loc.Get("ui.bag.search.clear", lang) };
                return vm;
            }
            if (vm.Cells.Count == 0)
            {
                vm.EmptyText = Loc.Get("ui.bag.empty." + tab, lang);
                vm.EmptyGo = new ActionVM { UxId = "bag.empty.go", LabelText = Loc.Get("ui.bag.empty.go", lang), Target = "quest" };
                return vm;
            }
            var selected = vm.Cells.Find(c => !c.IsGroup && c.ItemId == selectedId) ?? vm.Cells.Find(c => !c.IsGroup);
            if (selected != null)
            {
                selected.Selected = true;
                vm.Detail = Detail(s, selected.ItemId, now, lang, rules);
            }
            return vm;
        }

        public static BagDetailVM Detail(IslandState s, string itemId, long now, Lang lang, P1Rules rules)
        {
            var d = rules.Items.Get(itemId);
            if (d == null) return null;
            long qty = s.Inventory.TryGetValue(itemId, out var n) ? n : 0;
            var vm = new BagDetailVM
            {
                ItemId = itemId,
                NameText = d.Name.Get(lang),
                CategoryText = Loc.Get("ui.bag.cat." + d.Category, lang),
                DescText = Loc.Format("ui.bag.desc." + d.Category, lang, ("t", Fmt.Duration(d.Seconds, lang))),
                OwnedText = Loc.Format("ui.bag.owned", lang, ("n", Fmt.Number(qty, NumberStyle.Full, lang))),
            };

            var seen = new HashSet<string>();
            int extra = 0;
            foreach (var r in d.Sources)
            {
                var src = Source(r, lang);
                if (!seen.Add(src.Text)) continue;
                if (vm.Sources.Count == 3) { extra++; continue; }
                vm.Sources.Add(src);
            }
            if (extra > 0) vm.MoreSourcesText = Loc.Format("ui.bag.more_sources", lang, ("n", extra.ToString()));

            var a = new ActionVM { UxId = "bag.action" };
            switch (d.UseAction)
            {
                case "job.speedup":
                    a.LabelText = Loc.Get("ui.bag.use", lang);
                    vm.OpensUseDialog = true;
                    if (RunningJobs(s, now).Count == 0)
                    {
                        a.Enabled = false;
                        a.DisabledReasonText = Loc.Get("ui.bag.reason.no_job", lang);
                    }
                    break;
                case "skill.learn":
                case "skill.upgrade":
                case "dragon.growth_speedup":
                    a.LabelText = Loc.Get("ui.bag.use_on_dragon", lang);
                    a.Target = "dragon_list";
                    break;
                case "evolution.start":
                case "evolution.extend":
                case "evolution.reset":
                    a.LabelText = Loc.Get("ui.bag.where_used", lang);
                    a.Target = "dragon_list";
                    break;
                case "recipe.craft":
                {
                    var rec = CraftPresenter.UsingItem(d.Id, rules);
                    a.LabelText = Loc.Get("ui.bag.use_craft", lang);
                    if (rec != null) a.Target = "craft?recipe=" + rec.Id;
                    else
                    {
                        a.Enabled = false;
                        a.DisabledReasonText = Loc.Get("ui.bag.reason.no_screen", lang);
                    }
                    break;
                }
                default:
                    // gear.enhance: cường hóa mở từ màn Trang bị của từng rồng.
                    a.LabelText = Loc.Get("ui.bag.where_used", lang);
                    a.Enabled = false;
                    a.DisabledReasonText = Loc.Get("ui.bag.reason.no_screen", lang);
                    break;
            }
            vm.Action = a;
            return vm;
        }

        /// <summary>acquisition_refs → dòng nguồn + đích "Đi tới".</summary>
        public static BagSourceVM Source(string r, Lang lang)
        {
            if (r.StartsWith("PVE_DAILY")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.pve_daily", lang), Target = "pve" };
            if (r.StartsWith("PVE_"))
            {
                var parts = r.Split(':');
                int.TryParse(parts[0].Substring(4), out int stage);
                string key = parts.Length > 1 && parts[1] == "repeat_win" ? "ui.bag.src.pve_repeat" : "ui.bag.src.pve_first";
                return new BagSourceVM { Text = Loc.Format(key, lang, ("n", stage.ToString())), Target = "pve?stage=" + parts[0] };
            }
            if (r.StartsWith("DAILY")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.daily", lang), Target = "quest?tab=daily" };
            if (r.StartsWith("WEEKLY")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.weekly", lang), Target = "quest?tab=weekly" };
            if (r.StartsWith("QST_")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.main", lang), Target = "quest?tab=main" };
            if (r.StartsWith("FAMILY_RELIC")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.family", lang) };
            if (r.StartsWith("EVT_")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.event", lang) };
            if (r.StartsWith("ACH_")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.achievement", lang) };
            if (r.StartsWith("REC_")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.recipe", lang) };
            if (r.StartsWith("EVOLUTION")) return new BagSourceVM { Text = Loc.Get("ui.bag.src.evolution", lang) };
            return new BagSourceVM { Text = Loc.Get("ui.bag.src.other", lang) };
        }

        public static List<JobState> RunningJobs(IslandState s, long now) =>
            s.Jobs.FindAll(j => (j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade) && j.EndAt > now && j.EndAt != Workforce.Waiting);

        /// <summary>Hộp Sử dụng tăng tốc: số lượng, việc đích, dòng xem trước, cảnh báo dùng dư (S52 §4).</summary>
        public static BagUseVM Use(IslandState s, string itemId, int qty, string targetId, long now, Lang lang, P1Rules rules)
        {
            var d = rules.Items.Get(itemId);
            long owned = s.Inventory.TryGetValue(itemId, out var n) ? n : 0;
            var jobs = RunningJobs(s, now);
            var job = jobs.Find(j => j.Id == targetId) ?? (jobs.Count > 0 ? jobs[0] : null);
            var vm = new BagUseVM
            {
                ItemId = itemId,
                TitleText = d.Name.Get(lang),
                MaxQty = (int)Math.Min(owned, 999),
                TargetId = job?.Id,
            };
            vm.Qty = Math.Max(1, Math.Min(qty, vm.MaxQty));
            vm.QtyText = vm.Qty + " / " + Fmt.Number(owned, NumberStyle.Full, lang);
            foreach (var j in jobs)
                vm.Targets.Add((j.Id, j.BuildingName.Get(lang) + " · " + Loc.Format("ui.bag.left", lang, ("t", Fmt.Duration(j.EndAt - now, lang))), j == job));

            var use = DragonPresenter.WriteAction(s, lang, "bag.use.confirm", UseEndpoint, Loc.Get("ui.bag.use", lang),
                pendingKey: "use:" + itemId, blockedReasonKey: job == null ? "ui.bag.reason.no_job" : vm.MaxQty < 1 ? "error.ITEM_MISSING" : null);
            vm.Use = use;
            if (job == null) return vm;

            long remain = job.EndAt - now;
            long reduce = vm.Qty * d.Seconds;
            long after = Math.Max(0, remain - reduce);
            vm.PreviewText = Loc.Format("ui.bag.preview", lang, ("job", job.BuildingName.Get(lang)),
                ("t", Fmt.Duration(Math.Min(reduce, remain), lang)), ("left", Fmt.Duration(after, lang)));
            vm.EnoughQty = (int)Math.Min(vm.MaxQty, (remain + d.Seconds - 1) / d.Seconds);
            if (reduce > remain && vm.Qty > vm.EnoughQty)
                vm.WasteText = Loc.Format("ui.bag.waste", lang, ("t", Fmt.Duration(reduce - remain, lang)));
            use.TargetId = itemId;
            use.Payload = "item_id=" + itemId + "&quantity=" + vm.Qty + "&target_id=" + job.Id + "&preview_id=local";
            return vm;
        }
    }
}
