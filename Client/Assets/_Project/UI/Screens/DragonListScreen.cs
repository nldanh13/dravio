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
        UiButton _feedAll;
        RectTransform _empty;
        string _signature;
        DragonListVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_list", Ctx.Root);
            UxId.Tag(_chrome.Title.gameObject, "dlist.count");

            var area = Ui.Node("Grid", _chrome.Body);
            Ui.Stretch(area, 0, 0, 0, Tokens.TouchPrimary + Tokens.Space2);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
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
            Ui.Stretch(_empty);
            UxId.Tag(_empty.gameObject, "dlist.empty");
            var col = Ui.Column(_empty, Tokens.Space3, TextAnchor.MiddleCenter);
            col.childForceExpandWidth = false;
            var emptyText = Ui.Text(_empty, "Text", Loc.Get("ui.dlist.empty"), Tokens.TypeHeading, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Size(emptyText, 320, 32);
            var hatch = Ui.Button(_empty, ButtonKind.Primary, Loc.Get("ui.btn.hatch"), "dlist.empty.hatch");
            Ui.FitWidth(hatch, 160);
            hatch.Clicked += () => Ctx.Root.Open("hatch");
        }

        public override void Tick() { }

        public override void Refresh()
        {
            _vm = DragonPresenter.List(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.CountText;

            bool hasFeed = _vm.FeedAll != null;
            _feedAll.gameObject.SetActive(hasFeed);
            if (hasFeed)
            {
                ActionBinder.Apply(_feedAll, _vm.FeedAll);
                Ui.FitWidth(_feedAll, 176);
            }

            _empty.gameObject.SetActive(_vm.Cards.Count == 0);
            var sig = new StringBuilder();
            foreach (var c in _vm.Cards) sig.Append(c.DragonId).Append(c.NameText).Append(c.LevelText).Append(c.Badge).Append('|');
            if (sig.ToString() == _signature) return;
            _signature = sig.ToString();

            for (int i = _grid.childCount - 1; i >= 0; i--)
            {
                var child = _grid.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            SessionOrder.Clear();
            foreach (var card in _vm.Cards)
            {
                SessionOrder.Add(card.DragonId);
                var d = Ctx.State.Dragon(card.DragonId);
                var rt = DragonCard.Create(_grid, card, Ctx, d?.SpeciesId);
                var btn = rt.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                string id = card.DragonId;
                btn.onClick.AddListener(() => Ctx.Root.Open("dragon_profile?id=" + id));
            }
        }
    }
}
