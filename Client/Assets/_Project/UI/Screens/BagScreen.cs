using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Túi đồ, mẫu K3 (S52, H06 §7, UX08 E4). Thanh trên: ‹ · "Túi đồ" · "Sắp xếp: {kiểu}" · ×. Trái: tab dọc 132 × 56
    /// (chấm "Mới"). Giữa: lưới ô 96 (×n góc dưới phải, chấm "Mới"; cuộn kỹ năng gom một ô nhóm). Phải: thẻ chi tiết
    /// 280 rộng (S52 ghi 560; khung 768 dp không đủ chỗ cho lưới) với nguồn kiếm "Đi tới" và nút theo loại.
    /// Tăng tốc mở hộp Sử dụng W39. Chưa có ô tìm (cần bàn phím ảo). Deeplink: <c>bag?tab=…</c>.
    /// </summary>
    public sealed class BagScreen : ViewBase
    {
        const float Cell = 96, TabW = 132, DetailW = 280;

        ScreenChrome _chrome;
        UiButton _sort;
        RectTransform _tabs, _grid, _detail;
        string _tab, _group, _sortMode = "type", _selected, _signature;
        BagScreenVM _vm;

        protected override void Build()
        {
            _tab = Link.Arg("tab") ?? "all";
            _chrome = ScreenChrome.Build((RectTransform)transform, "bag", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.bag.title");
            _sort = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "bag.sort");
            _sort.Clicked += () =>
            {
                int i = System.Array.IndexOf(BagPresenter.Sorts, _sortMode);
                _sortMode = BagPresenter.Sorts[(i + 1) % BagPresenter.Sorts.Length];
                Refresh();
            };

            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 0);
            _tabs.anchorMax = new Vector2(0, 1);
            _tabs.pivot = new Vector2(0, 1);
            _tabs.offsetMin = Vector2.zero;
            _tabs.offsetMax = new Vector2(TabW, 0);
            Ui.Column(_tabs, Tokens.Space1);
            UxId.Tag(_tabs.gameObject, "bag.tabs");

            var gridArea = Ui.Node("GridArea", _chrome.Body);
            gridArea.anchorMin = new Vector2(0, 0);
            gridArea.anchorMax = new Vector2(1, 1);
            gridArea.offsetMin = new Vector2(TabW + Tokens.Space3, 0);
            gridArea.offsetMax = new Vector2(-(DetailW + Tokens.Space3), 0);
            _grid = Ui.ScrollV(gridArea, Tokens.Space2, out _);

            var detail = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusM);
            _detail = detail.rectTransform;
            _detail.anchorMin = new Vector2(1, 0);
            _detail.anchorMax = new Vector2(1, 1);
            _detail.pivot = new Vector2(1, 0.5f);
            _detail.offsetMin = new Vector2(-DetailW, 0);
            _detail.offsetMax = Vector2.zero;
            UxId.Tag(detail.gameObject, "bag.detail");
        }

        public override void Tick() { }

        public override void Refresh()
        {
            _vm = BagPresenter.Screen(Ctx.State, _tab, _group, _sortMode, _selected, Ctx.Now, Loc.Current, Ctx.Rules);
            _tab = _vm.Tab;
            _group = _vm.Group;
            _selected = _vm.Detail?.ItemId;
            _sort.SetLabel(_vm.SortText);
            Ui.FitWidth(_sort, 140);

            string sig = Signature(_vm);
            if (sig == _signature) return;
            _signature = sig;

            Clear(_tabs);
            foreach (var t in _vm.Tabs)
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "bag.tab." + t.Id);
                Ui.Size(b, null, Tokens.TabHeight);
                b.SetSelected(t.Selected);
                if (t.Dot)
                {
                    var dot = Ui.Image(b.transform, "New", Tokens.BrandPrimary, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
                }
                string id = t.Id;
                b.Clicked += () =>
                {
                    if (_tab == id && _group == null) return;
                    _tab = id;
                    _group = null;
                    _selected = null;
                    Refresh();
                };
            }

            Clear(_grid);
            Clear(_detail);
            if (_vm.EmptyText != null)
            {
                var empty = Ui.Text(_grid, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Size(empty, null, 96);
                UxId.Tag(empty.gameObject, "bag.empty");
                var go = Ui.Button(_grid, ButtonKind.Secondary, _vm.EmptyGo.LabelText, _vm.EmptyGo.UxId);
                Ui.Size(go, null, 48);
                string target = _vm.EmptyGo.Target;
                go.Clicked += () => Ctx.Root.Open(target);
                return;
            }

            if (_vm.Group != null)
            {
                var back = Ui.Button(_grid, ButtonKind.Flat, "‹ " + Loc.Get("ui.bag.back_group"), "bag.group.back");
                Ui.Size(back, null, 48);
                back.Clicked += () =>
                {
                    _group = null;
                    Refresh();
                };
            }
            var grid = Ui.Node("Grid", _grid);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(Cell, Cell);
            g.spacing = new Vector2(Tokens.Space2, Tokens.Space2);
            g.startCorner = GridLayoutGroup.Corner.UpperLeft;
            foreach (var c in _vm.Cells) AddCell(grid, c);
            if (_vm.Detail != null)
            {
                BuildDetail(_vm.Detail);
                // Chấm "Mới" mất khi xem (L:seen_items, cục bộ, không đổi tài sản).
                if (Ctx.State.SeenItems.Add(_vm.Detail.ItemId)) Ctx.State.NotifyChanged();
            }
        }

        static string Signature(BagScreenVM vm)
        {
            var sb = new StringBuilder(vm.Tab).Append(vm.Group).Append(vm.SortText);
            foreach (var t in vm.Tabs) sb.Append('|').Append(t.LabelText).Append(t.Dot);
            foreach (var c in vm.Cells) sb.Append('|').Append(c.ItemId).Append(c.QtyText).Append(c.New).Append(c.Selected);
            var d = vm.Detail;
            if (d != null) sb.Append('|').Append(d.ItemId).Append(d.OwnedText).Append(d.Action.Enabled).Append(d.Action.LabelText);
            return sb.ToString();
        }

        static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var child = rt.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        static Color CategoryColor(string category)
        {
            switch (BagPresenter.TabOf(category))
            {
                case "skill": return Tokens.Pal("item.skill", "#7E5BB5");
                case "evolution": return Tokens.Pal("item.evolution", "#C0563B");
                case "material": return Tokens.Pal("item.material", "#6F7A83");
                case "speedup": return Tokens.Pal("item.speedup", "#2E86DE");
                default: return Tokens.Pal("item.other", "#4F7C93");
            }
        }

        void AddCell(RectTransform grid, BagCellVM c)
        {
            var cell = Ui.Image(grid, "Cell_" + c.ItemId, Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            UxId.Tag(cell.gameObject, c.IsGroup ? "bag.cell.group" : "bag.cell");
            var rt = cell.rectTransform;
            if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            // Biểu tượng giữ chỗ: khối màu theo loại + chữ đầu (chưa có icon_key art).
            var icon = Ui.Image(rt, "Icon", CategoryColor(c.Category), 12);
            Ui.Place(icon.rectTransform, Ui.TopCenter, new Vector2(0, -10), new Vector2(56, 56));
            var initial = Ui.Text(icon.rectTransform, "Initial", c.Initial, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(initial.rectTransform);
            var qty = Ui.Text(rt, "Qty", c.QtyText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.LowerRight, false, FontStyle.Bold);
            Ui.Place(qty.rectTransform, Ui.BottomRight, new Vector2(-6, 4), new Vector2(Cell - 12, 20));
            if (c.New)
            {
                var dot = Ui.Image(rt, "New", Tokens.BrandPrimary, 5);
                Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-6, -6), new Vector2(10, 10));
            }
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            string id = c.ItemId;
            bool isGroup = c.IsGroup;
            btn.onClick.AddListener(() =>
            {
                // UI_bag_inspect / mở nhóm cuộn: cục bộ.
                if (isGroup) { _group = id; _selected = null; }
                else _selected = id;
                Refresh();
            });
        }

        void BuildDetail(BagDetailVM d)
        {
            var col = Ui.Node("Content", _detail);
            Ui.Stretch(col, 14, 14, 12, 64 + 20);
            Ui.Column(col, Tokens.Space1);
            var name = Ui.Text(col, "Name", d.NameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(name, null, 28);
            var catText = Ui.Text(col, "Category", d.CategoryText + " · " + d.OwnedText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft);
            Ui.Size(catText, null, 18);
            var desc = Ui.Text(col, "Desc", d.DescText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(desc, null, 44);

            if (d.Sources.Count > 0)
            {
                var head = Ui.Text(col, "SourcesHead", Loc.Get("ui.bag.sources"), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Size(head, null, 18);
                var list = Ui.Node("Sources", col);
                Ui.Column(list, 2);
                UxId.Tag(list.gameObject, "bag.sources");
                foreach (var s in d.Sources)
                {
                    var row = Ui.Node("Source", list);
                    Ui.Row(row, Tokens.Space2);
                    Ui.Size(row, null, 48);
                    var t = Ui.Text(row, "Text", s.Text, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                    Ui.Size(t, null, 40, 1);
                    if (s.Target != null)
                    {
                        var go = Ui.Button(row, ButtonKind.Flat, Loc.Get("ui.quest.go"), "bag.sources.go");
                        Ui.Size(go, 80, 48);
                        string target = s.Target;
                        go.Clicked += () => Ctx.Root.Open(target);
                    }
                }
                if (d.MoreSourcesText != null)
                {
                    var more = Ui.Text(col, "More", d.MoreSourcesText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft);
                    Ui.Size(more, null, 16);
                }
            }

            var action = Ui.Button(_detail, ButtonKind.Primary, d.Action.LabelText, "bag.action");
            ActionBinder.Apply(action, d.Action);
            Ui.FitWidth(action, DetailW - 28);
            Ui.Place((RectTransform)action.transform, Ui.BottomCenter, new Vector2(0, 12), ((RectTransform)action.transform).sizeDelta);
            var a = d.Action;
            bool dialog = d.OpensUseDialog;
            string itemId = d.ItemId;
            action.Clicked += () =>
            {
                if (dialog) OpenUse(itemId);
                else ActionBinder.Run(Ctx, a);
            };
        }

        // ── Hộp Sử dụng (W39) ────────────────────────────────────────────────────

        void OpenUse(string itemId)
        {
            int qty = 1;
            string target = null;
            BagUseVM current = null;
            DialogSpec spec = null;
            void Build(RectTransform body, GameContext ctx)
            {
                current = BagPresenter.Use(ctx.State, itemId, qty, target, ctx.Now, Loc.Current, ctx.Rules);
                qty = current.Qty;
                target = current.TargetId;

                // C-23: − [n] + · Tối đa
                var row = Ui.Node("Qty", body);
                Ui.Row(row, Tokens.Space2);
                Ui.Size(row, null, 48);
                UxId.Tag(row.gameObject, "bag.use.qty");
                var minus = Ui.Button(row, ButtonKind.Secondary, "−", "bag.use.minus");
                Ui.Size(minus, 48, 48);
                minus.SetEnabled(qty > 1, null);
                minus.Clicked += () => { qty--; Rebuild(body, ctx); };
                var n = Ui.Text(row, "Value", current.QtyText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleCenter);
                Ui.Size(n, null, 48, 1);
                var plus = Ui.Button(row, ButtonKind.Secondary, "+", "bag.use.plus");
                Ui.Size(plus, 48, 48);
                plus.SetEnabled(qty < current.MaxQty, null);
                plus.Clicked += () => { qty++; Rebuild(body, ctx); };
                var max = Ui.Button(row, ButtonKind.Flat, Loc.Get("ui.bag.max"), "bag.use.max");
                Ui.Size(max, 72, 48);
                max.Clicked += () => { qty = current.MaxQty; Rebuild(body, ctx); };

                foreach (var (jobId, text, selected) in current.Targets)
                {
                    var b = Ui.Button(body, ButtonKind.Flat, text, "bag.use.target");
                    Ui.Size(b, null, 48);
                    b.SetSelected(selected);
                    string id = jobId;
                    b.Clicked += () => { target = id; Rebuild(body, ctx); };
                }
                if (current.PreviewText != null)
                {
                    var p = Ui.Text(body, "Preview", current.PreviewText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                    UxId.Tag(p.gameObject, "bag.use.preview");
                    Ui.Size(p, null, 40);
                }
                if (current.WasteText != null)
                {
                    var w = Ui.Text(body, "Waste", current.WasteText, Tokens.TypeBody, Tokens.Warning, TextAnchor.MiddleLeft);
                    UxId.Tag(w.gameObject, "bag.use.waste");
                    Ui.Size(w, null, 22);
                    var enough = Ui.Button(body, ButtonKind.Secondary, Loc.Get("ui.bag.just_enough"), "bag.use.enough");
                    Ui.Size(enough, null, 48);
                    enough.Clicked += () => { qty = current.EnoughQty; Rebuild(body, ctx); };
                }
            }
            void Rebuild(RectTransform body, GameContext ctx)
            {
                for (int i = body.childCount - 1; i >= 0; i--)
                {
                    var child = body.GetChild(i).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
                Build(body, ctx);
            }
            spec = new DialogSpec
            {
                Id = "bag.use.dialog",
                Title = Ctx.Rules.Items.Get(itemId)?.Name.Get(Loc.Current),
                BuildBody = Build,
                PrimaryLabel = Loc.Get("ui.bag.use"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                OnPrimary = () =>
                {
                    var a = current?.Use;
                    if (a == null || !a.Enabled)
                    {
                        if (a?.DisabledReasonText != null) Ctx.Root.Toast(a.DisabledReasonText, ToastKind.Info);
                        return;
                    }
                    int used = current.Qty;
                    string name = current.TitleText;
                    Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
                    {
                        if (r.Accepted)
                            Ctx.Root.Toast(Loc.Format("ui.toast.item_used", ("n", used.ToString()), ("item", name)), ToastKind.Success);
                    }, a.Payload);
                },
            };
            Ctx.Root.ShowDialog(spec);
        }
    }
}
