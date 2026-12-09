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
    /// Danh mục xây, mẫu K3 (S24 §1, H03 §6, UX08 B6): thanh trên "Xây" + "Thợ rảnh a/b", 5 tab ngang 56 (tab không có
    /// mục thì ẩn), một hàng thẻ cuộn ngang. Thẻ mở → chế độ đặt; thẻ khóa/đủ/có sẵn → toast lý do.
    /// Thẻ 240 × 280 (UX08 ghi 300; trừ thanh trên và tab thì khung 432 dp chỉ còn ~296 dp).
    /// </summary>
    public sealed class BuildCatalogScreen : ViewBase
    {
        const float CardW = 240, CardH = 280;

        ScreenChrome _chrome;
        Text _builders;
        RectTransform _tabs;
        RectTransform _row;
        string _tab;
        string _signature;

        protected override void Build()
        {
            _tab = Link.Arg("tab");
            _chrome = ScreenChrome.Build((RectTransform)transform, "build_catalog", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.catalog.title");
            _builders = Ui.Text(_chrome.TopRight, "Builders", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleRight);
            UxId.Tag(_builders.gameObject, "catalog.builders");
            Ui.Size(_builders, 180, 48);

            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 1);
            _tabs.anchorMax = new Vector2(1, 1);
            _tabs.pivot = new Vector2(0.5f, 1);
            _tabs.sizeDelta = new Vector2(0, Tokens.TabHeight);
            Ui.Row(_tabs, Tokens.Space2);
            UxId.Tag(_tabs.gameObject, "catalog.tabs");

            var area = Ui.Node("Cards", _chrome.Body);
            Ui.Stretch(area, 0, 0, Tokens.TabHeight + Tokens.Space2, 0);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Ui.Node("Viewport", area);
            Ui.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            _row = Ui.Node("Content", viewport);
            _row.anchorMin = new Vector2(0, 0);
            _row.anchorMax = new Vector2(0, 1);
            _row.pivot = new Vector2(0, 0.5f);
            _row.offsetMin = _row.offsetMax = Vector2.zero;
            var h = Ui.Row(_row, Tokens.Space4, TextAnchor.UpperLeft);
            h.childControlHeight = false;
            _row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = _row;
        }

        public override void Tick() { }

        public override void Refresh()
        {
            var vm = CatalogPresenter.Catalog(Ctx.State, _tab, Loc.Current, Ctx.Rules.Buildings);
            _tab = vm.Tab;
            _builders.text = vm.BuildersText;

            var sig = new StringBuilder(vm.Tab);
            foreach (var c in vm.Cards)
            {
                sig.Append('|').Append(c.TypeId).Append(c.State).Append(c.CountText).Append(c.BlockText);
                foreach (var l in c.Cost) sig.Append(l.HaveText).Append(l.IsShort);
            }
            if (sig.ToString() == _signature) return;
            _signature = sig.ToString();

            Clear(_tabs);
            foreach (var t in vm.Tabs)
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "catalog.tab." + t.Id);
                Ui.FitWidth(b, 112);
                b.SetSelected(t.Selected);
                string id = t.Id;
                b.Clicked += () =>
                {
                    if (_tab == id) return;
                    _tab = id;
                    _signature = null;
                    Refresh();
                };
            }

            Clear(_row);
            foreach (var c in vm.Cards) AddCard(c);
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

        void AddCard(CatalogCardVM c)
        {
            bool dim = c.State != CatalogCardState.Open;
            var card = Ui.Image(_row, "Card_" + c.TypeId, Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            card.rectTransform.sizeDelta = new Vector2(CardW, CardH);
            Ui.Size(card, CardW, CardH);
            UxId.Tag(card.gameObject, c.UxId);

            // Ảnh giữ chỗ: khối màu theo loại + chữ cái đầu; xám khi khóa.
            var color = IslandScene.ColorOf(c.TypeId);
            var img = Ui.Image(card.rectTransform, "Image", dim ? Color.Lerp(color, Tokens.BgPanelOpaque, 0.6f) : color, Tokens.RadiusM);
            Ui.Place(img.rectTransform, Ui.TopCenter, new Vector2(0, -12), new Vector2(CardW - 24, 112));
            var initial = Ui.Text(img.rectTransform, "Initial", c.NameText.Substring(0, 1), Tokens.TypeDisplay, Tokens.TextPrimary,
                TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(initial.rectTransform);
            if (c.LockText != null || c.State == CatalogCardState.Owned)
            {
                var tag = Ui.Image(img.rectTransform, "Lock", Tokens.BgPanelOpaque, 12);
                Ui.Place(tag.rectTransform, Ui.BottomCenter, new Vector2(0, 8), new Vector2(CardW - 56, 26));
                var lt = Ui.Text(tag.rectTransform, "Text", c.LockText ?? c.CountText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
                Ui.Stretch(lt.rectTransform);
            }

            var name = Ui.Text(card.rectTransform, "Name", c.NameText, Tokens.TypeHeading, dim ? Tokens.TextSecondary : Tokens.TextPrimary,
                TextAnchor.UpperLeft, false, FontStyle.Bold);
            Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(12, -132), new Vector2(CardW - 24, 26));

            // Giá: biểu tượng + số, thiếu thì đỏ + × (S24 §1.3).
            var costs = Ui.Node("Cost", card.rectTransform);
            Ui.Place(costs, Ui.TopLeft, new Vector2(12, -164), new Vector2(CardW - 24, 48));
            Ui.Column(costs, 2);
            if (c.FreeText != null)
            {
                var free = Ui.Text(costs, "Free", c.FreeText, Tokens.TypeBody, Tokens.SuccessText, TextAnchor.MiddleLeft);
                Ui.Size(free, null, 22);
            }
            foreach (var l in c.Cost)
            {
                var line = Ui.Node("Cost_" + l.ResourceId, costs);
                Ui.Size(line, null, 22);
                Ui.Row(line, Tokens.Space2);
                var icon = ResourceIcon.Create(line, l.ResourceId, 18);
                Ui.Size(icon, 18, 18);
                var t = Ui.Text(line, "Amount", l.NeedText + (l.IsShort ? "  ×" : ""), Tokens.TypeBody,
                    l.IsShort ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft);
                Ui.Size(t, null, 22, 1);
            }

            var time = Ui.Text(card.rectTransform, "Time", c.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.LowerLeft);
            Ui.Place(time.rectTransform, Ui.BottomLeft, new Vector2(12, 12), new Vector2(110, 18));
            var count = Ui.Text(card.rectTransform, "Count", c.CountText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.LowerRight);
            Ui.Place(count.rectTransform, Ui.BottomRight, new Vector2(-12, 12), new Vector2(110, 18));

            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            string target = c.Target, reason = c.LockText ?? c.BlockText;
            btn.onClick.AddListener(() =>
            {
                if (target != null)
                {
                    Ctx.Root.CloseAllScreens();
                    Ctx.Root.Open(target);
                }
                else if (!string.IsNullOrEmpty(reason)) Ctx.Root.Toast(reason, ToastKind.Info);
            });
        }
    }
}
