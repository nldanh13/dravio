using System.Collections.Generic;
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
    /// Túi đồ, mẫu K3 (S52, H06 §7, UX08 E4). Thanh trên: ‹ · "Túi đồ" · "Sắp xếp: {kiểu}" · ×. Trái: tab dọc
    /// (chấm "Mới"). Giữa: lưới ô rộng 96, chiều cao theo số lượng (chấm "Mới"; cuộn kỹ năng gom một ô nhóm).
    /// Phải: thẻ chi tiết với nguồn kiếm "Đi tới" và nút theo loại; cả ba vùng cuộn độc lập.
    /// Tăng tốc mở hộp Sử dụng W39. Nút "Tìm" (bag.search) mở ô tìm trên lưới: gõ tới đâu lọc tới đó theo tên,
    /// không phân biệt dấu. Deeplink: <c>bag?tab=…</c>.
    /// </summary>
    public sealed class BagScreen : ViewBase
    {
        const float Cell = 96, MinCell = 76, SearchH = 48;
        /// <summary>Lưới đúng 4 cột ở cả 16:9 lẫn 20:9; ô giãn theo bề ngang cột giữa. Màn quá hẹp mới bớt cột.</summary>
        const int Columns = 4;
        // Ba cột cố định 18% · 47% · 35% (đặc tả 22/12): tab dọc · lưới 4 cột · chi tiết.
        const float TabsEnd = 0.18f, GridEnd = 0.65f;
        // Ô giãn để lưới phủ kín bề ngang cột giữa, không để dải trống bên phải (đánh giá 22/12).
        float _cellW = Cell, _gridWidth;

        ScreenChrome _chrome;
        UiButton _sort, _searchToggle;
        RectTransform _gridArea, _searchBar;
        InputField _search;
        string _query = "";
        RectTransform _tabs, _grid, _detail;
        string _tab, _group, _sortMode = "type", _selected;
        BagScreenVM _vm;
        ScrollRect _scroll;
        RectTransform _cellsRoot;
        readonly Dictionary<string, CellView> _cells = new Dictionary<string, CellView>();
        readonly Dictionary<string, (UiButton Button, Image Dot)> _tabViews = new Dictionary<string, (UiButton, Image)>();
        readonly HashSet<string> _visible = new HashSet<string>();
        readonly List<string> _removed = new List<string>();

        sealed class CellView
        {
            public RectTransform Root;
            public Image Icon, Glyph, Selection, Dot;
            public Text Initial, Qty;
            public BagCellVM Model;
        }

        protected override void Build()
        {
            _tab = Link.Arg("tab") ?? "all";
            _chrome = ScreenChrome.Build((RectTransform)transform, "bag", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.bag.title");
            _searchToggle = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.bag.search"), "bag.search");
            Ui.FitWidth(_searchToggle, 72);
            _searchToggle.Clicked += () => ShowSearch(!_searchBar.gameObject.activeSelf);
            _sort = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "bag.sort");
            _sort.Clicked += () =>
            {
                int i = System.Array.IndexOf(BagPresenter.Sorts, _sortMode);
                _sortMode = BagPresenter.Sorts[(i + 1) % BagPresenter.Sorts.Length];
                Refresh();
            };

            var tabArea = Ui.Node("Tabs", _chrome.Body);
            tabArea.anchorMin = Vector2.zero;
            tabArea.anchorMax = new Vector2(TabsEnd, 1);
            tabArea.offsetMin = Vector2.zero;
            tabArea.offsetMax = new Vector2(-Tokens.Space2, 0);
            _tabs = Ui.ScrollV(tabArea, Tokens.Space1, out _);
            UxId.Tag(_tabs.gameObject, "bag.tabs");

            var gridArea = _gridArea = Ui.Node("GridArea", _chrome.Body);
            gridArea.anchorMin = new Vector2(TabsEnd, 0);
            gridArea.anchorMax = new Vector2(GridEnd, 1);
            gridArea.offsetMin = new Vector2(Tokens.Space1, 0);
            gridArea.offsetMax = new Vector2(-Tokens.Space2, 0);
            _grid = Ui.ScrollV(gridArea, Tokens.Space2, out _scroll);
            BuildSearchBar();

            var detail = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusM);
            _detail = detail.rectTransform;
            _detail.anchorMin = new Vector2(GridEnd, 0);
            _detail.anchorMax = Vector2.one;
            _detail.offsetMin = new Vector2(Tokens.Space1, 0);
            _detail.offsetMax = Vector2.zero;
            UxId.Tag(detail.gameObject, "bag.detail");
        }

        public override void Tick() { }

        void LateUpdate()
        {
            if (_grid == null) return;
            float w = _grid.rect.width;
            if (w <= 0 || Mathf.Abs(w - _gridWidth) < 1) return;
            _gridWidth = w;
            float sp = Tokens.Space2;
            int cols = Mathf.Clamp(Mathf.FloorToInt((w + sp) / (MinCell + sp)), 1, Columns);
            _cellW = Mathf.Max(1, Mathf.Floor((w - sp * (cols - 1)) / cols));
            if (_cellsRoot != null && _vm != null) RefreshCells();
        }

        void BuildSearchBar()
        {
            _searchBar = Ui.Node("SearchBar", _chrome.Body);
            _searchBar.anchorMin = new Vector2(TabsEnd, 1);
            _searchBar.anchorMax = new Vector2(GridEnd, 1);
            _searchBar.pivot = new Vector2(0.5f, 1);
            _searchBar.offsetMin = new Vector2(Tokens.Space1, -SearchH);
            _searchBar.offsetMax = new Vector2(-Tokens.Space2, 0);

            var bg = Ui.Image(_searchBar, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Stretch(bg.rectTransform, 0, SearchH + Tokens.Space1, 0, 0);
            UxId.Tag(bg.gameObject, "bag.search.field");
            var text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Stretch(text.rectTransform, 12, 12, 4, 4);
            text.supportRichText = false;
            var hint = Ui.Text(bg.rectTransform, "Placeholder", Loc.Get("ui.bag.search.hint"), Tokens.TypeLabel, Tokens.TextDisabled, TextAnchor.MiddleLeft);
            Ui.Stretch(hint.rectTransform, 12, 12, 4, 4);
            _search = bg.gameObject.AddComponent<InputField>();
            _search.textComponent = text;
            _search.placeholder = hint;
            _search.lineType = InputField.LineType.SingleLine;
            _search.characterLimit = 32;
            _search.onValueChanged.AddListener(v =>
            {
                _query = v ?? "";
                Refresh();
            });

            var close = Ui.Button(_searchBar, ButtonKind.Secondary, "×", "bag.search.close");
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 0.5f);
            crt.pivot = new Vector2(1, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(SearchH, SearchH);
            close.Clicked += () => ShowSearch(false);
            _searchBar.gameObject.SetActive(false);
        }

        /// <summary>Mở/đóng ô tìm; đóng thì xóa chữ để lưới về như cũ.</summary>
        void ShowSearch(bool show)
        {
            _searchBar.gameObject.SetActive(show);
            _searchToggle.SetSelected(show);
            _gridArea.offsetMax = new Vector2(_gridArea.offsetMax.x, show ? -(SearchH + Tokens.Space2) : 0);
            if (show) _search.ActivateInputField();
            else if (_search.text.Length > 0) _search.text = "";
        }

        public override void Refresh()
        {
            var previous = _vm;
            _vm = BagPresenter.Screen(Ctx.State, _tab, _group, _sortMode, _selected, Ctx.Now, Loc.Current, Ctx.Rules, _query);
            _tab = _vm.Tab;
            _group = _vm.Group;
            _selected = _vm.Detail?.ItemId;
            _sort.SetLabel(_vm.SortText);
            Ui.FitWidth(_sort, 140);

            RefreshTabs();
            bool scopeChanged = previous == null || previous.Tab != _vm.Tab || previous.Group != _vm.Group ||
                previous.Searching != _vm.Searching;
            bool emptyChanged = previous == null || previous.EmptyText != _vm.EmptyText ||
                previous.EmptyGo?.LabelText != _vm.EmptyGo?.LabelText || previous.EmptyGo?.Target != _vm.EmptyGo?.Target;
            if (scopeChanged || emptyChanged)
            {
                Clear(_grid);
                _cells.Clear();
                _cellsRoot = null;
                BuildGrid();
                if (scopeChanged)
                {
                    _scroll.StopMovement();
                    _scroll.verticalNormalizedPosition = 1f;
                }
            }

            if (_cellsRoot != null) RefreshCells();
            if (!SameDetail(previous?.Detail, _vm.Detail))
            {
                Clear(_detail);
                if (_vm.Detail != null) BuildDetail(_vm.Detail);
            }
            if (_vm.Detail != null && Ctx.State.SeenItems.Add(_vm.Detail.ItemId))
                Ctx.State.NotifyPresentationChanged();
        }

        void RefreshTabs()
        {
            _visible.Clear();
            int index = 0;
            foreach (var t in _vm.Tabs)
            {
                _visible.Add(t.Id);
                if (!_tabViews.TryGetValue(t.Id, out var view))
                {
                    var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "bag.tab." + t.Id);
                    Ui.Size(b, null, Tokens.TabHeight);
                    // Chấm mới màu đỏ san hô như huy hiệu ngoài đảo.
                    var dot = Ui.Image(b.transform, "New", Tokens.DangerBg, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
                    string id = t.Id;
                    b.Clicked += () =>
                    {
                        if (_tab == id && _group == null) return;
                        _tab = id;
                        _group = null;
                        _selected = null;
                        Refresh();
                    };
                    _tabViews[id] = view = (b, dot);
                }
                view.Button.SetLabel(t.LabelText);
                view.Button.SetSelected(t.Selected);
                view.Dot.gameObject.SetActive(t.Dot);
                if (view.Button.transform.GetSiblingIndex() != index)
                    view.Button.transform.SetSiblingIndex(index);
                index++;
            }
            _removed.Clear();
            foreach (var id in _tabViews.Keys)
                if (!_visible.Contains(id)) _removed.Add(id);
            foreach (var id in _removed)
            {
                var go = _tabViews[id].Button.gameObject;
                go.SetActive(false);
                Destroy(go);
                _tabViews.Remove(id);
            }
        }

        void BuildGrid()
        {
            if (_vm.EmptyText != null)
            {
                var empty = Ui.Text(_grid, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Size(empty, null, 96);
                UxId.Tag(empty.gameObject, "bag.empty");
                var go = Ui.Button(_grid, ButtonKind.Secondary, _vm.EmptyGo.LabelText, _vm.EmptyGo.UxId);
                Ui.Size(go, null, 48);
                go.Clicked += () =>
                {
                    if (_vm.EmptyGo.Target == null) _search.text = "";
                    else Ctx.Root.Open(_vm.EmptyGo.Target);
                };
                return;
            }
            if (_vm.Group != null)
            {
                var back = Ui.Button(_grid, ButtonKind.Secondary, "‹ " + Loc.Get("ui.bag.back_group"), "bag.group.back");
                Ui.Size(back, null, 48);
                back.Clicked += () => { _group = null; Refresh(); };
            }
            _cellsRoot = Ui.Node("Grid", _grid);
            var g = _cellsRoot.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(_cellW, Cell);
            g.spacing = new Vector2(Tokens.Space2, Tokens.Space2);
            g.startCorner = GridLayoutGroup.Corner.UpperLeft;
        }

        void RefreshCells()
        {
            _visible.Clear();
            foreach (var c in _vm.Cells) _visible.Add(c.ItemId);
            _removed.Clear();
            foreach (var id in _cells.Keys)
                if (!_visible.Contains(id)) _removed.Add(id);
            foreach (var id in _removed)
            {
                var go = _cells[id].Root.gameObject;
                go.SetActive(false);
                Destroy(go);
                _cells.Remove(id);
            }
            int index = 0;
            float cellHeight = Cell;
            foreach (var c in _vm.Cells)
            {
                if (!_cells.TryGetValue(c.ItemId, out var view))
                    _cells[c.ItemId] = view = AddCell(_cellsRoot, c);
                view.Model = c;
                view.Icon.color = CategoryColor(c.Category);
                view.Initial.text = c.Initial;
                ApplyGlyph(view);
                view.Qty.text = c.QtyText;
                float qtyHeight = Ui.TextHeight(view.Qty, _cellW - 12, 20);
                view.Qty.rectTransform.sizeDelta = new Vector2(_cellW - 12, qtyHeight);
                cellHeight = Mathf.Max(cellHeight, 10 + 56 + Tokens.Space1 + qtyHeight + 4);
                view.Selection.gameObject.SetActive(c.Selected);
                view.Dot.gameObject.SetActive(c.New);
                if (view.Root.GetSiblingIndex() != index) view.Root.SetSiblingIndex(index);
                index++;
            }
            _cellsRoot.GetComponent<GridLayoutGroup>().cellSize = new Vector2(_cellW, cellHeight);
        }

        static bool SameDetail(BagDetailVM a, BagDetailVM b)
        {
            if (a == null || b == null) return a == b;
            if (a.ItemId != b.ItemId || a.NameText != b.NameText || a.CategoryText != b.CategoryText ||
                a.DescText != b.DescText || a.OwnedText != b.OwnedText || a.MoreSourcesText != b.MoreSourcesText ||
                a.OpensUseDialog != b.OpensUseDialog || a.Sources.Count != b.Sources.Count) return false;
            for (int i = 0; i < a.Sources.Count; i++)
                if (a.Sources[i].Text != b.Sources[i].Text || a.Sources[i].Target != b.Sources[i].Target) return false;
            var x = a.Action;
            var y = b.Action;
            if (x == null || y == null) return x == y;
            return x.UxId == y.UxId && x.LabelText == y.LabelText && x.Enabled == y.Enabled &&
                x.DisabledReasonText == y.DisabledReasonText && x.Pending == y.Pending && x.Target == y.Target &&
                x.Endpoint == y.Endpoint && x.TargetId == y.TargetId && x.PendingKey == y.PendingKey && x.Payload == y.Payload;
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

        static void ApplyGlyph(CellView view)
        {
            var c = view.Model;
            var sprite = c.IsGroup ? null : SpriteFactory.ItemIcon(c.Category);
            view.Glyph.sprite = sprite;
            view.Glyph.color = Tokens.On(view.Icon.color, Tokens.TextPrimary);
            view.Glyph.gameObject.SetActive(sprite != null);
            view.Initial.gameObject.SetActive(sprite == null);
        }

        CellView AddCell(RectTransform grid, BagCellVM c)
        {
            var cell = Ui.Image(grid, "Cell_" + c.ItemId, Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            UxId.Tag(cell.gameObject, c.IsGroup ? "bag.cell.group" : "bag.cell");
            var rt = cell.rectTransform;
            var selection = Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            var icon = Ui.Image(rt, "Icon", CategoryColor(c.Category), 12);
            Ui.Place(icon.rectTransform, Ui.TopCenter, new Vector2(0, -10), new Vector2(56, 56));
            var initial = Ui.Text(icon.rectTransform, "Initial", c.Initial, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(initial.rectTransform);
            var qty = Ui.Text(rt, "Qty", c.QtyText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.LowerRight, true, FontStyle.Bold);
            Ui.Place(qty.rectTransform, Ui.BottomRight, new Vector2(-6, 4), new Vector2(_cellW - 12, 20));
            var dot = Ui.Image(rt, "New", Tokens.DangerBg, 5);
            Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-6, -6), new Vector2(10, 10));
            // Code-drawn category glyph; the initial stays for groups and as a fallback.
            var glyph = Ui.Image(icon.rectTransform, "Glyph", Color.white);
            glyph.type = Image.Type.Simple;
            glyph.preserveAspect = true;
            glyph.raycastTarget = false;
            Ui.Stretch(glyph.rectTransform, 10, 10, 10, 10);
            var view = new CellView { Root = rt, Icon = icon, Glyph = glyph, Initial = initial, Qty = qty, Selection = selection, Dot = dot, Model = c };
            ApplyGlyph(view);
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                var model = view.Model;
                if (model.IsGroup) { _group = model.ItemId; _selected = null; }
                else if (_selected == model.ItemId) return;
                else _selected = model.ItemId;
                Refresh();
            });
            return view;
        }

        void BuildDetail(BagDetailVM d)
        {
            // Nút dùng đứng yên dưới khung; nguồn kiếm và "Đi tới" chung một dòng.
            var column = Ui.Stretch(Ui.Node("Body", _detail), 14, 14, 12, 12);
            Ui.Column(column, Tokens.Space2);
            var area = Ui.Node("Content", column);
            Ui.Le(area).flexibleHeight = 1;
            var col = Ui.ScrollV(area, Tokens.Space1, out _);
            var name = Ui.Text(col, "Name", d.NameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(name, null, 28);
            var catText = Ui.Text(col, "Category", d.CategoryText + " · " + d.OwnedText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Size(catText, null, 18);
            var desc = Ui.Text(col, "Desc", d.DescText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(desc, null, 22);

            if (d.Sources.Count > 0)
            {
                var head = Ui.Text(col, "SourcesHead", Loc.Get("ui.bag.sources"), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Size(head, null, 18);
                var list = Ui.Node("Sources", col);
                Ui.Column(list, Tokens.Space1);
                UxId.Tag(list.gameObject, "bag.sources");
                foreach (var s in d.Sources)
                {
                    // Mỗi nguồn là một hàng nền thẻ nhẹ, có pill "Đi tới ›" rõ ràng bên phải.
                    var row = Ui.Card(list, "Source", Tokens.RadiusM).rectTransform;
                    if (BottomCard.Beside) Ui.Row(row, Tokens.Space2).padding = new RectOffset(10, 4, 0, 0);
                    else Ui.Column(row, Tokens.Space1).padding = new RectOffset(10, 10, 4, 4);
                    Ui.Size(row, null, s.Target != null ? Tokens.TouchMin : 24);
                    var t = Ui.Text(row, "Text", s.Text, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                    if (BottomCard.Beside) Ui.Size(t, 0, 20, 1);
                    else Ui.Size(t, null, 20);
                    if (s.Target != null)
                    {
                        var go = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.quest.go") + " ›", "bag.sources.go");
                        if (BottomCard.Beside) Ui.FitWidth(go, 88);
                        else Ui.Size(go, null, Tokens.TouchMin);
                        string target = s.Target;
                        go.Clicked += () => Ctx.Root.Open(target);
                    }
                }
                if (d.MoreSourcesText != null)
                {
                    var more = Ui.Text(col, "More", d.MoreSourcesText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    Ui.Size(more, null, 16);
                }
            }

            // Đang khóa: một dòng lý do ngắn ngay trên nút (nút xám ấm), không bắt người chơi bấm để biết.
            if (!d.Action.Enabled && !string.IsNullOrEmpty(d.Action.DisabledReasonText))
            {
                var why = Ui.Text(column, "Reason", d.Action.DisabledReasonText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Size(why, null, 18);
            }
            var action = Ui.Button(column, ButtonKind.Primary, d.Action.LabelText, "bag.action");
            ActionBinder.Apply(action, d.Action);
            Ui.Size(action, null, Tokens.TouchPrimary);
            action.Clicked += () =>
            {
                var current = _vm.Detail;
                if (current == null || current.ItemId != d.ItemId) return;
                if (current.OpensUseDialog) OpenUse(current.ItemId);
                else ActionBinder.Run(Ctx, current.Action);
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
                minus.SetEnabled(qty > 1, Loc.Get("ui.reason.quantity_min"));
                minus.Clicked += () => { qty--; Rebuild(body, ctx); };
                var n = Ui.Text(row, "Value", current.QtyText, Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleCenter);
                Ui.Size(n, null, 48, 1);
                var plus = Ui.Button(row, ButtonKind.Secondary, "+", "bag.use.plus");
                Ui.Size(plus, 48, 48);
                plus.SetEnabled(qty < current.MaxQty, Loc.Get("ui.reason.quantity_max"));
                plus.Clicked += () => { qty++; Rebuild(body, ctx); };
                var max = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.bag.max"), "bag.use.max");
                Ui.FitWidth(max, 72);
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
                    var w = Ui.Text(body, "Waste", current.WasteText, Tokens.TypeBody, Tokens.Warning, TextAnchor.MiddleLeft, true);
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
