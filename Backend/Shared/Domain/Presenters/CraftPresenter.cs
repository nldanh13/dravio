using System;
using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Chế tạo (S28, H05 §9): tab trạm đã xây, lọc Tất cả · Làm được · Trang bị · Vật phẩm, thẻ công thức với nguyên liệu
    /// "cần × số lần / có", số lần 1 … min(batch_max, làm được). Tức thời, không kim cương, không ngẫu nhiên trả phí.
    /// </summary>
    public static class CraftPresenter
    {
        public const string PreviewEndpoint = "UI_craft_preview";
        public const string ConfirmEndpoint = "UI_craft_confirm";
        /// <summary>Xem trước đang tính ở client (chưa gọi UI_craft_preview): máy chủ giả nhận mã này.</summary>
        public const string LocalPreviewId = "local";
        public static readonly string[] FilterIds = { "all", "can", "gear", "item" };

        static long Have(IslandState s, string item) => s.Inventory.TryGetValue(item, out var n) ? n : 0;

        /// <summary>D:craftable (H02 §4.7): số lần làm được với nguyên liệu và vàng đang có.</summary>
        public static long Craftable(IslandState s, RecipeDef r)
        {
            long n = long.MaxValue;
            foreach (var (id, qty) in r.Inputs) n = Math.Min(n, Have(s, id) / qty);
            if (r.Gold > 0) n = Math.Min(n, s.Balance("gold") / r.Gold);
            return n == long.MaxValue ? 0 : n;
        }

        public static Text2 OutputName(RecipeDef r, P1Rules rules) =>
            r.OutGear != null ? rules.Gear.Get(r.OutGear)?.Name ?? new Text2(r.OutGear, r.OutGear)
                : rules.Items.Get(r.OutItem)?.Name ?? new Text2(r.OutItem, r.OutItem);

        static Text2 ItemName(string id, P1Rules rules) => rules.Items.Get(id)?.Name ?? new Text2(id, id);

        /// <summary>Trạm có ít nhất một công thức và đã xây trên đảo; Nhà chính trước.</summary>
        public static List<string> Stations(IslandState s, P1Rules rules)
        {
            var list = new List<string>();
            foreach (var r in rules.Craft.All)
                if (!list.Contains(r.Station) && s.Buildings.Exists(b => b.TypeId == r.Station && b.Level > 0)) list.Add(r.Station);
            list.Sort(string.CompareOrdinal);
            return list;
        }

        public static CraftScreenVM Screen(IslandState s, string station, string filter, string recipeId, int qty, Lang lang, P1Rules rules)
        {
            var vm = new CraftScreenVM { TitleText = Loc.Get("ui.craft.title", lang) };
            var stations = Stations(s, rules);
            // Mở theo vật phẩm (từ túi): chọn trạm của công thức đó.
            var wanted = rules.Craft.Get(recipeId);
            if (wanted != null && stations.Contains(wanted.Station)) station = wanted.Station;
            if (station == null || !stations.Contains(station)) station = stations.Count > 0 ? stations[0] : null;
            foreach (var id in stations)
                vm.Stations.Add(new CraftTabVM { Id = id, LabelText = rules.Buildings.Get(id)?.Name.Get(lang) ?? id, Selected = id == station });
            if (Array.IndexOf(FilterIds, filter) < 0) filter = "all";
            foreach (var f in FilterIds)
                vm.Filters.Add(new CraftTabVM { Id = f, LabelText = Loc.Get("ui.craft.filter." + f, lang), Selected = f == filter });

            int hq = s.Account.HqLevel;
            foreach (var r in rules.Craft.All)
            {
                if (r.Station != station) continue;
                long n = Craftable(s, r);
                bool locked = hq < r.RequiredHq;
                if (filter == "can" && (n < 1 || locked)) continue;
                if (filter == "gear" && r.OutGear == null) continue;
                if (filter == "item" && r.OutItem == null) continue;
                vm.Rows.Add(new RecipeRowVM
                {
                    RecipeId = r.Id,
                    NameText = OutputName(r, rules).Get(lang),
                    KindText = Loc.Get(r.OutGear != null ? "ui.craft.kind.gear" : "ui.craft.kind.item", lang),
                    CanMakeText = !locked && n > 0 ? Loc.Format("ui.craft.can_make", lang, ("n", Math.Min(n, 999).ToString())) : null,
                    LockText = locked ? Loc.Format("ui.craft.locked_hq", lang, ("n", r.RequiredHq.ToString())) : null,
                    RarityId = r.OutGear != null ? rules.Gear.Get(r.OutGear)?.Rarity : null,
                });
            }
            if (vm.Rows.Count == 0)
            {
                vm.EmptyText = Loc.Get(station == null ? "ui.craft.no_station" : "ui.craft.empty", lang);
                return vm;
            }
            var sel = vm.Rows.Find(x => x.RecipeId == recipeId) ?? vm.Rows[0];
            sel.Selected = true;
            vm.Detail = Detail(s, rules.Craft.Get(sel.RecipeId), qty, lang, rules);
            return vm;
        }

        public static RecipeDetailVM Detail(IslandState s, RecipeDef r, int qty, Lang lang, P1Rules rules)
        {
            long n = Craftable(s, r);
            bool locked = s.Account.HqLevel < r.RequiredHq;
            int max = (int)Math.Max(1, Math.Min(r.BatchMax, n));
            qty = Math.Max(1, Math.Min(qty, max));
            var vm = new RecipeDetailVM
            {
                RecipeId = r.Id, Qty = qty, MaxQty = max, QtyText = "×" + qty,
                OutputText = OutputName(r, rules).Get(lang) + " ×" + (r.OutQty * qty),
            };
            if (r.OutGear != null)
            {
                var g = rules.Gear.Get(r.OutGear);
                if (g != null)
                {
                    vm.RarityId = g.Rarity;
                    vm.RarityText = Loc.Get("rarity." + g.Rarity, lang);
                    vm.StatText = GearPresenter.StatText(g, 0, lang);
                }
                // Phần cố định / ngẫu nhiên phải rõ trước khi xác nhận (S28 §6.3).
                vm.SubText = Loc.Get(r.RandomSubstats ? "ui.craft.random_sub" : "ui.craft.fixed_sub", lang);
            }

            bool shortAny = false;
            var spend = new List<string>();
            foreach (var (id, need) in r.Inputs)
            {
                long total = (long)need * qty, have = Have(s, id);
                var line = new CraftInputVM
                {
                    ItemId = id,
                    Text = Loc.Format("ui.craft.need_have", lang, ("name", ItemName(id, rules).Get(lang)), ("need", total.ToString()),
                        ("have", Fmt.Number(have, NumberStyle.Full, lang))),
                    Short = have < total,
                };
                if (line.Short)
                {
                    shortAny = true;
                    line.ShortText = Loc.Format("ui.craft.short", lang, ("n", (total - have).ToString()));
                    var src = rules.Items.Get(id)?.Sources;
                    if (src != null && src.Length > 0) line.SourceTarget = BagPresenter.Source(src[0], lang).Target;
                }
                vm.Inputs.Add(line);
                spend.Add(ItemName(id, rules).Get(lang) + " ×" + total);
            }
            if (r.Gold > 0)
            {
                long total = r.Gold * qty, have = s.Balance("gold");
                var line = new CraftInputVM
                {
                    ItemId = "gold",
                    Text = Loc.Format("ui.craft.need_have", lang, ("name", Loc.Get("res.gold", lang)), ("need", Fmt.Number(total, NumberStyle.Full, lang)),
                        ("have", Fmt.Number(have, NumberStyle.Full, lang))),
                    Short = have < total,
                };
                if (line.Short)
                {
                    shortAny = true;
                    line.ShortText = Loc.Format("ui.craft.short", lang, ("n", Fmt.Number(total - have, NumberStyle.Full, lang)));
                }
                vm.Inputs.Add(line);
                spend.Add(Fmt.Number(total, NumberStyle.Full, lang) + " " + Loc.Get("res.gold", lang));
            }
            vm.PreviewText = Loc.Format("ui.craft.preview", lang, ("out", vm.OutputText));

            string block = locked ? null : shortAny ? "ui.craft.missing" : null;
            vm.Confirm = DragonPresenter.WriteAction(s, lang, "craft.confirm", ConfirmEndpoint,
                Loc.Get(shortAny && !locked ? "ui.craft.missing" : "ui.craft.confirm", lang), "craft", block);
            if (locked && vm.Confirm.Enabled)
            {
                vm.Confirm.Enabled = false;
                vm.Confirm.DisabledReasonText = Loc.Format("ui.craft.locked_hq", lang, ("n", r.RequiredHq.ToString()));
            }
            vm.Confirm.Payload = "recipe_id=" + r.Id + "&quantity=" + qty + "&preview_id=" + LocalPreviewId;
            vm.ConfirmBodyText = Loc.Format("ui.craft.confirm_body", lang, ("spend", string.Join(", ", spend)), ("out", vm.OutputText));
            return vm;
        }

        /// <summary>Công thức đầu tiên dùng vật phẩm làm nguyên liệu (lối vào "Dùng để chế tạo" từ túi).</summary>
        public static RecipeDef UsingItem(string itemId, P1Rules rules) =>
            rules.Craft.All.Find(r => Array.Exists(r.Inputs, x => x.id == itemId));
    }
}
