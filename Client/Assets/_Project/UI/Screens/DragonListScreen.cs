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
    /// Đàn rồng, mẫu K3 dạng lưới (H01 §4, H04 §2, UX08 C1). Chạm thẻ mở hồ sơ; ‹ › trong hồ sơ đi theo
    /// thứ tự hiện tại của lưới (giữ trong bộ nhớ phiên). Nút "Tìm" (dlist.search) mở ô tìm cạnh tab: lọc theo tên,
    /// loài, nguyên tố, không cần gõ dấu.
    /// </summary>
    public sealed class DragonListScreen : ViewBase
    {
        /// <summary>Thứ tự lưới hiện tại cho dprof.prev/next (L: phiên).</summary>
        public static readonly List<string> SessionOrder = new List<string>();

        ScreenChrome _chrome;
        RectTransform _gridArea;
        RectTransform _grid;
        GridLayoutGroup _cells;
        RectTransform _pager;
        UiButton _prevPage, _nextPage;
        Text _pageText;
        const int PageSize = 24;
        int _page;
        UiButton _feedAll;
        RectTransform _empty;
        Text _emptyText;
        UiButton _emptyHatch;
        sealed class CardEntry
        {
            public RectTransform Root;
            public DragonCardVM Model;
            public string SpeciesId;
            public bool Representative;
        }
        readonly Dictionary<string, CardEntry> _cards = new Dictionary<string, CardEntry>();
        readonly HashSet<string> _visibleIds = new HashSet<string>();
        readonly List<string> _removedIds = new List<string>();
        ScrollRect _scroll;
        DragonListVM _vm;
        /// <summary>Tab S30 đang chọn (all | active | preserved), giữ trong phiên.</summary>
        static string _filter = "active";
        RectTransform _tabs;
        readonly List<UiButton> _tabButtons = new List<UiButton>();
        UiButton _searchToggle, _clearSearch;
        SearchField _search;
        Text _searchHint;
        string _query = "";

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_list", Ctx.Root);
            UxId.Tag(_chrome.Title.gameObject, "dlist.count");
            _searchToggle = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.bag.search"), "dlist.search");
            Ui.FitWidth(_searchToggle, 72);
            // "Cho ăn tất cả" nằm cạnh "Tìm" trên thanh tiêu đề: không chiếm một hàng riêng dưới lưới.
            _feedAll = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "dlist.feed_all");
            _feedAll.Clicked += () => ActionBinder.Run(Ctx, _vm?.FeedAll);

            if (Link.Arg("tab") != null) _filter = Link.Arg("tab");
            // Tab S30 §9: Tất cả · Hoạt động · Bảo tồn, kèm số sở hữu và số hoạt động.
            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 1);
            _tabs.anchorMax = new Vector2(1, 1);
            _tabs.pivot = new Vector2(0, 1);
            _tabs.offsetMin = new Vector2(0, -Tokens.TabHeight);
            _tabs.offsetMax = Vector2.zero;
            Ui.Row(_tabs, Tokens.Space2, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            // TabHeight is a floor. At large text the row can compress tab
            // widths, so its height must follow the labels after they wrap.
            _tabs.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UxId.Tag(_tabs.gameObject, "dlist.tabs");
            foreach (var id in new[] { "all", "active", "preserved" })
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, "", "dlist.tab." + id, new Vector2(160, Tokens.TabHeight));
                Ui.Size(b, 160, Tokens.TabHeight);
                string f = id;
                b.Clicked += () =>
                {
                    if (_filter == f) return;
                    _filter = f;
                    _page = 0;
                    Refresh();
                    _scroll.StopMovement();
                    _scroll.verticalNormalizedPosition = 1f;
                };
                _tabButtons.Add(b);
            }

            _search = SearchField.Build(_chrome.Body, Loc.Get("ui.dlist.search.hint"), "dlist.search", Tokens.TouchMin);
            _searchHint = (Text)_search.Input.placeholder;
            _searchHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            _search.Changed += q =>
            {
                _query = q;
                _page = 0;
                Refresh();
                _scroll.StopMovement();
                _scroll.verticalNormalizedPosition = 1f;
            };
            _search.Toggled += open => { _searchToggle.SetSelected(open); ReflowContent(); };
            _searchToggle.Clicked += () => _search.Show(!_search.Open);

            var area = _gridArea = Ui.Node("Grid", _chrome.Body);
            Ui.Stretch(area, top: Tokens.TabHeight + Tokens.Space2);
            var scroll = _scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Ui.Node("Viewport", area);
            Ui.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            _grid = Ui.Node("Content", viewport);
            _grid.anchorMin = new Vector2(0, 1);
            _grid.anchorMax = new Vector2(1, 1);
            _grid.pivot = new Vector2(0.5f, 1);
            _grid.offsetMin = _grid.offsetMax = Vector2.zero;
            var g = _cells = _grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = DragonCard.CardSize;
            g.spacing = new Vector2(Tokens.Space3, Tokens.Space3);
            g.childAlignment = TextAnchor.UpperLeft;
            _grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = _grid;

            _pager = Ui.Node("Pager", _chrome.Safe);
            Ui.Place(_pager, Ui.BottomLeft, new Vector2(Tokens.HudMargin, Tokens.HudMargin), new Vector2(264, Tokens.TouchMin));
            var prev = _prevPage = Ui.Button(_pager, ButtonKind.Icon, "‹", "dlist.page.prev");
            Ui.Place((RectTransform)prev.transform, Ui.MiddleLeft, Vector2.zero, new Vector2(48, 48));
            prev.Clicked += () => ChangePage(-1);
            _pageText = Ui.Text(_pager, "Page", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Stretch(_pageText.rectTransform, 56, 56);
            UxId.Tag(_pageText.gameObject, "dlist.page.count");
            var next = _nextPage = Ui.Button(_pager, ButtonKind.Icon, "›", "dlist.page.next");
            Ui.Place((RectTransform)next.transform, Ui.MiddleRight, Vector2.zero, new Vector2(48, 48));
            next.Clicked += () => ChangePage(1);

            _empty = Ui.Node("Empty", _chrome.Body);
            Ui.Stretch(_empty, top: Tokens.TabHeight + Tokens.Space2);
            UxId.Tag(_empty.gameObject, "dlist.empty");
            var col = Ui.Column(_empty, Tokens.Space3, TextAnchor.MiddleCenter);
            col.childForceExpandWidth = false;
            _emptyText = Ui.Text(_empty, "Text", Loc.Get("ui.dlist.empty"), Tokens.TypeHeading, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            Ui.Size(_emptyText, 420, 56);
            var hatch = _emptyHatch = Ui.Button(_empty, ButtonKind.Primary, Loc.Get("ui.btn.hatch"), "dlist.empty.hatch");
            Ui.FitWidth(hatch, 160);
            hatch.Clicked += () => Ctx.Root.Open("hatch");
            var clear = _clearSearch = Ui.Button(_empty, ButtonKind.Secondary, Loc.Get("ui.bag.search.clear"), "dlist.search.clear");
            Ui.FitWidth(clear, 160);
            clear.Clicked += () => _search.Clear();
        }

        void ChangePage(int delta)
        {
            _page += delta;
            Refresh();
            _scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1;
        }

        public override void Tick() { }

        void LateUpdate() => ReflowContent();

        void ReflowContent()
        {
            if (_tabs == null || _gridArea == null || _empty == null) return;
            _chrome.RefreshLayout();
            // Assign horizontal layout before the fitter reads preferred
            // height. Repeating after a resize also lets a two-line row shrink.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_tabs);
            float top = _tabs.rect.height + Tokens.Space2;
            float width = Mathf.Max(Tokens.TouchMin, _chrome.Body.rect.width);
            float textWidth = Mathf.Max(1, width - Tokens.TouchMin - Tokens.Space1 - 24);
            float searchHeight = Mathf.Max(Tokens.TouchMin, Ui.TextHeight(_searchHint, textWidth) + 8);
            Ui.Place(_search.Root, Ui.TopLeft, new Vector2(0, -top), new Vector2(width, searchHeight));
            if (_search.Open) top += searchHeight + Tokens.Space2;
            // Search occupies its own row; neither its raycast target nor the
            // card/empty regions may cover the tabs' expanded lower edge.
            Ui.Stretch(_gridArea, top: top, bottom: _pager.gameObject.activeSelf ? Tokens.TouchMin + Tokens.Space2 : 0);
            // Chia đều bề ngang cho số cột vừa được, không để trống bên phải.
            var min = DragonCard.CardSize;
            int columns = Mathf.Max(1, Mathf.FloorToInt((width + _cells.spacing.x) / (min.x + _cells.spacing.x)));
            var cell = new Vector2(Mathf.Max(min.x, (width - (columns - 1) * _cells.spacing.x) / columns), min.y);
            if (_cells.cellSize != cell) _cells.cellSize = cell;
            Ui.Stretch(_empty, top: top);
        }

        public override void Refresh()
        {
            _vm = DragonPresenter.List(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules, _filter, _query);
            _filter = _vm.Filter;
            _chrome.Title.text = _vm.CountText;
            for (int i = 0; i < _tabButtons.Count && i < _vm.Tabs.Count; i++)
            {
                _tabButtons[i].SetLabel(_vm.Tabs[i].Label);
                Ui.FitWidth(_tabButtons[i], 120);
                _tabButtons[i].SetSelected(_vm.Tabs[i].Id == _filter);
            }

            bool hasFeed = _vm.FeedAll != null;
            _feedAll.gameObject.SetActive(hasFeed);
            if (hasFeed)
            {
                ActionBinder.Apply(_feedAll, _vm.FeedAll);
                Ui.FitWidth(_feedAll, 120);
            }

            _empty.gameObject.SetActive(_vm.Cards.Count == 0);
            _emptyText.text = _vm.EmptyText;
            _emptyHatch.gameObject.SetActive(_filter != "preserved" && !_vm.Searching);
            _clearSearch.gameObject.SetActive(_vm.Searching);
            int pages = Mathf.Max(1, (_vm.Cards.Count + PageSize - 1) / PageSize);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _pager.gameObject.SetActive(pages > 1);
            _pageText.text = Fmt.Number(_page + 1, NumberStyle.Full, Loc.Current) + " / " + Fmt.Number(pages, NumberStyle.Full, Loc.Current);
            _prevPage.gameObject.SetActive(_page > 0);
            _nextPage.gameObject.SetActive(_page + 1 < pages);
            int start = _page * PageSize;
            int end = Mathf.Min(start + PageSize, _vm.Cards.Count);
            // Preserve profile navigation across all pages and reuse unchanged visible cards.
            SessionOrder.Clear();
            foreach (var card in _vm.Cards) SessionOrder.Add(card.DragonId);
            _visibleIds.Clear();
            for (int i = start; i < end; i++) _visibleIds.Add(_vm.Cards[i].DragonId);
            _removedIds.Clear();
            foreach (var id in _cards.Keys)
                if (!_visibleIds.Contains(id)) _removedIds.Add(id);
            foreach (var id in _removedIds) RemoveCard(id);

            int index = 0;
            string representative = DragonPresenter.RepresentativeOf(Ctx.State);
            for (int i = start; i < end; i++)
            {
                var card = _vm.Cards[i];
                string id = card.DragonId;
                string species = Ctx.State.AnyDragon(id)?.SpeciesId;
                bool isRepresentative = representative == id && card.PreservedText == null;
                if (!_cards.TryGetValue(id, out var entry) ||
                    entry.SpeciesId != species || entry.Representative != isRepresentative || !SameVisual(entry.Model, card))
                {
                    RemoveCard(id);
                    var rt = DragonCard.Create(_grid, card, Ctx, species);
                    var btn = rt.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => Ctx.Root.Open("dragon_profile?id=" + id));
                    entry = new CardEntry { Root = rt, Model = card, SpeciesId = species, Representative = isRepresentative };
                    _cards[id] = entry;
                }
                if (entry.Root.GetSiblingIndex() != index) entry.Root.SetSiblingIndex(index);
                index++;
            }
            ReflowContent();
        }

        void RemoveCard(string id)
        {
            if (!_cards.TryGetValue(id, out var entry)) return;
            entry.Root.gameObject.SetActive(false);
            Destroy(entry.Root.gameObject);
            _cards.Remove(id);
        }

        static bool SameVisual(DragonCardVM a, DragonCardVM b)
        {
            if (a.NameText != b.NameText || a.LevelText != b.LevelText ||
                a.Rarity != b.Rarity || a.Badge != b.Badge || a.BadgeText != b.BadgeText ||
                a.PreservedText != b.PreservedText || a.ElementIds.Length != b.ElementIds.Length)
                return false;
            for (int i = 0; i < a.ElementIds.Length; i++)
                if (a.ElementIds[i] != b.ElementIds[i]) return false;
            return true;
        }
    }
}
