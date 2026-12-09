using System.Collections.Generic;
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
    /// Đàn rồng, mẫu K3 dạng lưới (H01 §4, H04 §2, UX08 C1). Chạm thẻ mở hồ sơ; ‹ › trong hồ sơ đi theo
    /// thứ tự hiện tại của lưới (giữ trong bộ nhớ phiên).
    /// </summary>
    public sealed class DragonListScreen : ViewBase
    {
        /// <summary>Thứ tự lưới hiện tại cho dprof.prev/next (L: phiên).</summary>
        public static readonly List<string> SessionOrder = new List<string>();

        ScreenChrome _chrome;
        RectTransform _grid;
        ScrollRect _scroll;
        RectTransform _pager;
        UiButton _prevPage, _nextPage;
        Text _pageText;
        const int PageSize = 24; // local fixture paging; server cursor integration remains separate.
        int _page;
        UiButton _feedAll;
        RectTransform _empty;
        Text _emptyText;
        UiButton _emptyHatch;
        string _signature;
        DragonListVM _vm;
        /// <summary>Tab S30 đang chọn (all | active | preserved), giữ trong phiên.</summary>
        static string _filter = "active";
        RectTransform _tabs;
        readonly List<UiButton> _tabButtons = new List<UiButton>();

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_list", Ctx.Root);
            UxId.Tag(_chrome.Title.gameObject, "dlist.count");

            if (Link.Arg("tab") != null) _filter = Link.Arg("tab");
            // Tab S30 §9: Tất cả · Hoạt động · Bảo tồn, kèm số sở hữu và số hoạt động.
            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 1);
            _tabs.anchorMax = new Vector2(1, 1);
            _tabs.pivot = new Vector2(0, 1);
            _tabs.offsetMin = new Vector2(0, -Tokens.TabHeight);
            _tabs.offsetMax = Vector2.zero;
            Ui.Row(_tabs, Tokens.Space2, TextAnchor.MiddleLeft).childForceExpandWidth = false;
            UxId.Tag(_tabs.gameObject, "dlist.tabs");
            foreach (var id in new[] { "all", "active", "preserved" })
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, "", "dlist.tab." + id, new Vector2(160, Tokens.TabHeight));
                Ui.Size(b, 160, Tokens.TabHeight);
                string f = id;
                b.Clicked += () => { _filter = f; _page = 0; _signature = null; Refresh(); };
                _tabButtons.Add(b);
            }

            var area = Ui.Node("Grid", _chrome.Body);
            Ui.Stretch(area, 0, Tokens.TabHeight + Tokens.Space2, 0, Tokens.TouchPrimary + Tokens.Space2);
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
            var g = _grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = DragonCard.CardSize;
            g.spacing = new Vector2(Tokens.Space4, Tokens.Space4);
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

            _feedAll = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "dlist.feed_all");
            _feedAll.Clicked += () => ActionBinder.Run(Ctx, _vm?.FeedAll);

            _empty = Ui.Node("Empty", _chrome.Body);
            Ui.Stretch(_empty, 0, Tokens.TabHeight + Tokens.Space2, 0, 0);
            UxId.Tag(_empty.gameObject, "dlist.empty");
            var col = Ui.Column(_empty, Tokens.Space3, TextAnchor.MiddleCenter);
            col.childForceExpandWidth = false;
            _emptyText = Ui.Text(_empty, "Text", Loc.Get("ui.dlist.empty"), Tokens.TypeHeading, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Size(_emptyText, 320, 32);
            var hatch = _emptyHatch = Ui.Button(_empty, ButtonKind.Primary, Loc.Get("ui.btn.hatch"), "dlist.empty.hatch");
            Ui.FitWidth(hatch, 160);
            hatch.Clicked += () => Ctx.Root.Open("hatch");
        }

        void ChangePage(int delta)
        {
            _page += delta;
            _signature = null;
            Refresh();
            _scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1;
        }

        public override void Tick() { }

        public override void Refresh()
        {
            _vm = DragonPresenter.List(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules, _filter);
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
                Ui.FitWidth(_feedAll, 176);
            }

            _empty.gameObject.SetActive(_vm.Cards.Count == 0);
            _emptyText.text = _vm.EmptyText;
            _emptyHatch.gameObject.SetActive(_filter != "preserved");
            int pages = Mathf.Max(1, (_vm.Cards.Count + PageSize - 1) / PageSize);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _pager.gameObject.SetActive(pages > 1);
            _pageText.text = Fmt.Number(_page + 1, NumberStyle.Full, Loc.Current) + " / " + Fmt.Number(pages, NumberStyle.Full, Loc.Current);
            _prevPage.gameObject.SetActive(_page > 0);
            _nextPage.gameObject.SetActive(_page + 1 < pages);
            // The profile's previous/next order spans all locally available pages.
            SessionOrder.Clear();
            foreach (var c in _vm.Cards) SessionOrder.Add(c.DragonId);
            var sig = new StringBuilder(_filter).Append('#').Append(_page).Append('#')
                .Append(DragonPresenter.RepresentativeOf(Ctx.State)).Append('#');
            int start = _page * PageSize;
            int end = Mathf.Min(start + PageSize, _vm.Cards.Count);
            for (int i = start; i < end; i++)
            {
                var c = _vm.Cards[i];
                sig.Append(c.DragonId).Append('|').Append(c.NameText).Append('|').Append(c.LevelText).Append('|')
                    .Append(c.BadgeText).Append('|').Append(c.PreservedText).Append('|').Append(c.Rarity).Append('|')
                    .Append(c.ElementIds[0]).Append('|').Append(Ctx.State.AnyDragon(c.DragonId)?.SpeciesId).Append(';');
            }
            if (sig.ToString() == _signature) return;
            _signature = sig.ToString();

            for (int i = _grid.childCount - 1; i >= 0; i--)
            {
                var child = _grid.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            for (int i = start; i < end; i++)
            {
                var card = _vm.Cards[i];
                var d = Ctx.State.AnyDragon(card.DragonId);
                var rt = DragonCard.Create(_grid, card, Ctx, d?.SpeciesId);
                var btn = rt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string id = card.DragonId;
                btn.onClick.AddListener(() => Ctx.Root.Open("dragon_profile?id=" + id));
            }
        }
    }
}
