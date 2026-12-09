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
    /// thứ tự hiện tại của lưới (giữ trong bộ nhớ phiên).
    /// </summary>
    public sealed class DragonListScreen : ViewBase
    {
        /// <summary>Thứ tự lưới hiện tại cho dprof.prev/next (L: phiên).</summary>
        public static readonly List<string> SessionOrder = new List<string>();

        ScreenChrome _chrome;
        RectTransform _grid;
        UiButton _feedAll;
        RectTransform _empty;
        Text _emptyText;
        UiButton _emptyHatch;
        sealed class CardEntry
        {
            public RectTransform Root;
            public DragonCardVM Model;
            public string SpeciesId;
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
                string f = id;
                b.Clicked += () =>
                {
                    if (_filter == f) return;
                    _filter = f;
                    Refresh();
                    _scroll.StopMovement();
                    _scroll.verticalNormalizedPosition = 1f;
                };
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
            g.cellSize = new Vector2(160, 200);
            g.spacing = new Vector2(Tokens.Space4, Tokens.Space4);
            g.childAlignment = TextAnchor.UpperLeft;
            _grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = _grid;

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
            // Giữ thẻ không đổi theo ID; chỉ dựng lại thẻ có dữ liệu hiển thị khác.
            _visibleIds.Clear();
            foreach (var card in _vm.Cards) _visibleIds.Add(card.DragonId);
            _removedIds.Clear();
            foreach (var id in _cards.Keys)
                if (!_visibleIds.Contains(id)) _removedIds.Add(id);
            foreach (var id in _removedIds) RemoveCard(id);

            SessionOrder.Clear();
            int index = 0;
            foreach (var card in _vm.Cards)
            {
                string id = card.DragonId;
                SessionOrder.Add(id);
                string species = Ctx.State.AnyDragon(id)?.SpeciesId;
                if (!_cards.TryGetValue(id, out var entry) ||
                    entry.SpeciesId != species || !SameVisual(entry.Model, card))
                {
                    RemoveCard(id);
                    var rt = DragonCard.Create(_grid, card, Ctx, species);
                    var btn = rt.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => Ctx.Root.Open("dragon_profile?id=" + id));
                    entry = new CardEntry { Root = rt, Model = card, SpeciesId = species };
                    _cards[id] = entry;
                }
                if (entry.Root.GetSiblingIndex() != index) entry.Root.SetSiblingIndex(index);
                index++;
            }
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
