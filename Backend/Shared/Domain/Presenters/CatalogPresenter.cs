using System;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;

namespace Dravio.Domain.Presenters
{
    /// <summary>Danh mục xây (H03 §6, S24 §1) và kiểm tra đặt công trình ở client (H03 §7, S24 §2.4).</summary>
    public static class CatalogPresenter
    {
        public const string BuildEndpoint = "UI_building_build";

        /// <summary>Tab theo S24 §1.2; tab không có mục thì ẩn (Trang trí, Đường chưa có catalog trong bản khung).</summary>
        public static readonly string[] Tabs = { "production", "dragon", "storage", "decor", "road" };

        public static int Count(IslandState s, string typeId)
        {
            int n = 0;
            foreach (var b in s.Buildings) if (b.TypeId == typeId) n++;
            return n;
        }

        /// <summary>Giá cái kế tiếp: cái thứ hai theo second_instance; cái đầu miễn phí khi first_build_free.</summary>
        public static IReadOnlyList<(string res, long amount)> NextCost(IslandState s, BuildingDef d)
        {
            int built = Count(s, d.TypeId);
            if (built >= 1 && d.SecondInstanceHq > 0) return d.SecondInstanceCost;
            if (built == 0 && d.FirstBuildFree) return Array.Empty<(string, long)>();
            return d.Level(1)?.CostEachStep ?? Array.Empty<(string, long)>();
        }

        /// <summary>Lý do không xây được, theo thứ tự: có sẵn, khóa NC, đủ số, không thợ, thiếu tài nguyên; null khi được.</summary>
        public static string BuildBlock(IslandState s, BuildingDef d, Lang lang)
        {
            int hq = s.Account.HqLevel;
            if (d.Prebuilt) return Loc.Get("ui.catalog.have", lang);
            if (hq < d.UnlockHq) return Loc.Format("ui.reason.hq", lang, ("n", d.UnlockHq.ToString()));
            int max = BuildingCatalog.MaxAt(d, hq);
            if (Count(s, d.TypeId) >= max)
                return d.SecondInstanceHq > 0 && hq < d.SecondInstanceHq && max < d.MaxInstances
                    ? Loc.Format("ui.reason.hq", lang, ("n", d.SecondInstanceHq.ToString()))
                    : Loc.Get("ui.catalog.full", lang);
            if (BuildingPresenter.FreeBuilders(s) < 1) return Loc.Get("error.NO_BUILDER", lang);
            foreach (var (res, amount) in NextCost(s, d))
                if (s.Balance(res) < amount) return Loc.Get("error.INSUFFICIENT", lang);
            return null;
        }

        public static BuildCatalogVM Catalog(IslandState s, string tab, Lang lang, BuildingCatalog cat)
        {
            int total = s.Account.BuildersOwned;
            var vm = new BuildCatalogVM
            {
                BuildersText = Loc.Format("ui.catalog.builders", lang,
                    ("free", BuildingPresenter.FreeBuilders(s).ToString()), ("total", total.ToString())),
            };
            foreach (var t in Tabs)
            {
                bool any = false;
                foreach (var d in cat.All) if (d.Category == t) { any = true; break; }
                if (any) vm.Tabs.Add(new TabVM { Id = t, LabelText = Loc.Get("ui.catalog.tab." + t, lang) });
            }
            if (vm.Tabs.Count == 0) return vm;
            vm.Tab = vm.Tabs.Exists(x => x.Id == tab) ? tab : vm.Tabs[0].Id;
            foreach (var t in vm.Tabs) t.Selected = t.Id == vm.Tab;

            foreach (var d in cat.All)
            {
                if (d.Category != vm.Tab) continue;
                vm.Cards.Add(Card(s, d, lang));
            }
            // S24 §1.4: xây được trước, rồi mở nhưng thiếu, rồi khóa theo Nhà chính tăng dần.
            vm.Cards.Sort((a, b) =>
            {
                int c = a.SortRank.CompareTo(b.SortRank);
                return c != 0 ? c : a.UnlockHq.CompareTo(b.UnlockHq);
            });
            return vm;
        }

        static CatalogCardVM Card(IslandState s, BuildingDef d, Lang lang)
        {
            int hq = s.Account.HqLevel;
            int built = Count(s, d.TypeId);
            int max = Math.Max(1, BuildingCatalog.MaxAt(d, hq));
            var card = new CatalogCardVM
            {
                UxId = "catalog.card." + d.TypeId,
                TypeId = d.TypeId,
                NameText = d.Name.Get(lang),
                UnlockHq = d.UnlockHq,
                CountText = d.Prebuilt ? Loc.Get("ui.catalog.have", lang)
                    : Loc.Format("ui.catalog.built", lang, ("a", built.ToString()), ("b", d.MaxInstances.ToString())),
                TimeText = Fmt.Duration(d.Level(1)?.SecondsEachStep ?? 0, lang),
            };
            var cost = NextCost(s, d);
            if (cost.Count == 0 && !d.Prebuilt) card.FreeText = Loc.Get("ui.catalog.free", lang);
            foreach (var (res, amount) in cost)
            {
                long have = s.Balance(res);
                card.Cost.Add(new CostLineVM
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

            if (d.Prebuilt) card.State = CatalogCardState.Owned;
            else if (hq < d.UnlockHq) card.State = CatalogCardState.Locked;
            else if (built >= max) card.State = CatalogCardState.Full;
            else card.State = CatalogCardState.Open;
            card.LockText = card.State == CatalogCardState.Locked
                ? Loc.Format("ui.catalog.locked", lang, ("n", d.UnlockHq.ToString()))
                : card.State == CatalogCardState.Full ? Loc.Get("ui.catalog.full", lang) : null;

            card.BlockText = BuildBlock(s, d, lang);
            // Thẻ mở mà thiếu thợ/tài nguyên vẫn vào chế độ đặt được (S24 §7.2: máy chủ trả INSUFFICIENT khi Đặt);
            // thẻ khóa / đủ số / có sẵn chỉ hiện lý do.
            card.CanPlace = card.State == CatalogCardState.Open;
            card.SortRank = card.State == CatalogCardState.Open ? (card.BlockText == null ? 0 : 1)
                : card.State == CatalogCardState.Locked ? 2 : 3;
            card.Target = card.CanPlace ? "placement?type=" + d.TypeId : null;
            return card;
        }

        // ── Đặt công trình ───────────────────────────────────────────────────────

        public static int UnlockedMin => (BuildingCatalog.IslandSize - BuildingCatalog.UnlockedGrid) / 2;
        public static int UnlockedMax => UnlockedMin + BuildingCatalog.UnlockedGrid; // không gồm

        /// <summary>Kiểm tra ô ở client (máy chủ vẫn kiểm lại). Trả về null khi hợp lệ, hoặc câu lý do.</summary>
        public static string PlaceBlock(IslandState s, BuildingCatalog cat, int footprint, int x, int y, Lang lang,
            string ignoreBuildingId = null)
        {
            if (x < UnlockedMin || y < UnlockedMin || x + footprint > UnlockedMax || y + footprint > UnlockedMax)
                return Loc.Get("ui.place.outside", lang);
            var flags = s.Account.TutorialFlags;
            if (flags.Contains(JourneyPresenter.Paved))
                for (int i = x; i < x + footprint; i++)
                for (int j = y; j < y + footprint; j++)
                    if (flags.Contains(JourneyPresenter.Tile(i,j)) ||
                        (!flags.Contains("fallen_tree_cleared") && flags.Contains(JourneyPresenter.TreeCell(i,j))))
                        return Loc.Get("error.CELL_OCCUPIED", lang);
            for (int i = x; i < x + footprint; i++)
            for (int j = y; j < y + footprint; j++)
                if (s.Roads.Covers(i, j)) return Loc.Get("error.CELL_OCCUPIED", lang);
            if (s.Wild.Covers(x, y, footprint)) return Loc.Get("error.CELL_OCCUPIED", lang);
            foreach (var b in s.Buildings)
            {
                if (b.Id == ignoreBuildingId) continue;
                int f = cat.Get(b.TypeId)?.Footprint ?? 3;
                bool overlap = x < b.X + f && b.X < x + footprint && y < b.Y + f && b.Y < y + footprint;
                if (overlap)
                    return Loc.Format("ui.place.overlap_building", lang, ("name", BuildingPresenter.Name(b, cat, lang)));
            }
            return null;
        }

        /// <summary>Ô trống hợp lệ gần (cx, cy) nhất, tìm theo vòng vuông nở dần (S24 §2.2).</summary>
        public static bool NearestFree(IslandState s, BuildingCatalog cat, int footprint, int cx, int cy, out int x, out int y)
        {
            for (int r = 0; r < BuildingCatalog.IslandSize; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    x = cx + dx;
                    y = cy + dy;
                    if (PlaceBlock(s, cat, footprint, x, y, Lang.Vi) == null) return true;
                }
            }
            x = y = 0;
            return false;
        }

        public static PlacementVM Placement(IslandState s, BuildingCatalog cat, string typeId, int x, int y, Lang lang)
        {
            var d = cat.Get(typeId);
            if (d == null) return null;
            var vm = new PlacementVM
            {
                TypeId = typeId,
                NameText = d.Name.Get(lang),
                Footprint = d.Footprint,
                X = x,
                Y = y,
                TimeText = Loc.Format("ui.bld.time", lang, ("t", Fmt.Duration(d.Level(1)?.SecondsEachStep ?? 0, lang))),
                HintText = Loc.Get("ui.place.drag_hint", lang),
            };
            foreach (var (res, amount) in NextCost(s, d))
            {
                long have = s.Balance(res);
                vm.Cost.Add(new CostLineVM
                {
                    ResourceId = res, Need = amount, Have = have, IsShort = have < amount,
                    NeedText = Fmt.Number(amount, NumberStyle.Full, lang), HaveText = Fmt.Number(have, NumberStyle.Hud, lang),
                    NameText = Loc.Get("res." + res, lang),
                });
            }
            string block = PlaceBlock(s, cat, d.Footprint, x, y, lang);
            vm.Valid = block == null;
            vm.ReasonText = vm.Valid ? "√ " + Loc.Get("ui.place.valid", lang) : "× " + block;
            vm.Confirm = DragonPresenter.WriteAction(s, lang, "place.confirm", BuildEndpoint, Loc.Get("ui.place.confirm", lang),
                "build:" + typeId, null);
            vm.Confirm.TargetId = typeId;
            string reason = block ?? BuildBlock(s, d, lang);
            if (vm.Confirm.Enabled && reason != null)
            {
                vm.Confirm.Enabled = false;
                vm.Confirm.DisabledReasonText = reason;
            }
            return vm;
        }

        /// <summary>Tham số lệnh UI_building_build (def_id, x, y, rotation) dạng chuỗi truy vấn cho CommandBus.</summary>
        public static string BuildPayload(string typeId, int x, int y, int rotation) =>
            $"type={typeId}&x={x}&y={y}&rot={rotation}";
    }
}
