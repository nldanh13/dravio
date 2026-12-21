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
    /// Thẻ chia đều bề ngang để cả tab vừa một màn (136–240 dp), nhiều hơn mới cuộn ngang; chiều cao theo nội dung; vùng danh mục cuộn để giữ cỡ chữ đã chọn.
    /// </summary>
    public sealed class BuildCatalogScreen : ViewBase
    {
        const float MaxCardW = 240, MinCardW = 136, MaxCardH = 272, MinCardH = 208;
        float CardH = MaxCardH;
        float CardW = MaxCardW;

        ScreenChrome _chrome;
        Text _builders;
        RectTransform _tabs;
        RectTransform _row;
        RectTransform _area;
        Vector2 _layoutSize;
        string _tab;
        string _signature;

        protected override void Build()
        {
            _tab = Link.Arg("tab");
            _chrome = ScreenChrome.Build((RectTransform)transform, "build_catalog", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.catalog.title");
            _builders = Ui.Text(_chrome.TopRight, "Builders", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_builders.gameObject, "catalog.builders");
            Ui.Size(_builders, 180, 48);

            _tabs = Ui.Node("Tabs", _chrome.Body);
            _tabs.anchorMin = new Vector2(0, 1);
            _tabs.anchorMax = new Vector2(1, 1);
            _tabs.pivot = new Vector2(0.5f, 1);
            _tabs.sizeDelta = new Vector2(0, Tokens.TabHeight);
            Ui.WrapRow(_tabs, Tokens.Space2);
            UxId.Tag(_tabs.gameObject, "catalog.tabs");

            var area = _area = Ui.Node("Cards", _chrome.Body);
            Ui.Stretch(area, 0, 0, Tokens.TabHeight + Tokens.Space2, 0);
            var scroll = area.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Ui.Node("Viewport", area);
            Ui.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            _row = Ui.Node("Content", viewport);
            _row.anchorMin = _row.anchorMax = new Vector2(0, 1);
            _row.pivot = new Vector2(0, 1);
            _row.offsetMin = _row.offsetMax = Vector2.zero;
            var h = Ui.Row(_row, Tokens.Space2, TextAnchor.UpperLeft);
            h.childControlHeight = true;
            h.childForceExpandHeight = true; // các thẻ cao bằng nhau dù số dòng giá khác nhau
            var fit = _row.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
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

            FitCards(vm.Cards.Count);
            Clear(_row);
            foreach (var c in vm.Cards) AddCard(c);
            LayoutTabs();
        }

        void LateUpdate()
        {
            if (_chrome == null || _chrome.Body.rect.size == _layoutSize) return;
            float before = CardW, beforeH = CardH;
            FitCards(_row.childCount);
            if (!Mathf.Approximately(before, CardW) || !Mathf.Approximately(beforeH, CardH)) { _signature = null; Refresh(); }
            else LayoutTabs();
        }

        void FitCards(int count)
        {
            float width = _chrome.Body.rect.width > 0 ? _chrome.Body.rect.width : Tokens.CanvasDp.x - 2 * Tokens.HudMargin;
            float min = MinCardW * DisplaySettings.TextScale;
            count = Mathf.Max(1, count);
            CardW = Mathf.Floor(Mathf.Clamp((width - (count - 1) * Tokens.Space2) / count, min, Mathf.Max(min, MaxCardW)));
            // Thẻ cao vừa vùng cuộn (màn ngang 16:9 thấp): không để đáy thẻ "Đã xây" bị cắt.
            float area = _area != null && _area.rect.height > 0 ? _area.rect.height
                : (_chrome.Body.rect.height > 0 ? _chrome.Body.rect.height : Tokens.CanvasDp.y - 120) - Tokens.TabHeight - Tokens.Space2;
            CardH = Mathf.Floor(Mathf.Clamp(area, MinCardH, MaxCardH));
        }

        void LayoutTabs()
        {
            _layoutSize = _chrome.Body.rect.size;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_tabs);
            float height = Mathf.Max(Tokens.TabHeight, LayoutUtility.GetPreferredHeight(_tabs));
            _tabs.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            Ui.Stretch(_area, 0, 0, height + Tokens.Space2, 0);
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
            var card = Ui.Skinned(_row, "Card_" + c.TypeId, "frame.raised", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            card.rectTransform.sizeDelta = new Vector2(CardW, CardH);
            Ui.Size(card, CardW, CardH);
            var column = Ui.Column(card.rectTransform, Tokens.Space2);
            column.padding = new RectOffset(12, 12, 12, 12);
            UxId.Tag(card.gameObject, c.UxId);

            var img = BuildingArt.Create(card.rectTransform, c.TypeId, c.NameText.Substring(0, 1), dim);
            Ui.Size(img, CardW - 24, 100);
            if (c.LockText != null || c.State == CatalogCardState.Owned)
            {
                var tag = Ui.Image(card.rectTransform, "Lock", Tokens.BgRaised, 12);
                var lt = Ui.Text(tag.rectTransform, "Text", c.LockText ?? c.CountText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, true);
                Ui.Stretch(lt.rectTransform, 8, 8, 4, 4);
                Ui.Size(tag, CardW - 24, Ui.TextHeight(lt, CardW - 40, 18) + 8);
            }

            var name = Ui.Text(card.rectTransform, "Name", c.NameText, Tokens.TypeHeading, dim ? Tokens.TextSecondary : Tokens.TextPrimary,
                TextAnchor.UpperLeft, true, FontStyle.Bold);
            Ui.Size(name, CardW - 24, 26);

            // Giá: biểu tượng + số, thiếu thì đỏ + × (S24 §1.3).
            var costs = Ui.Node("Cost", card.rectTransform);
            Ui.Column(costs, 2);
            if (c.FreeText != null)
            {
                var free = Ui.Text(costs, "Free", c.FreeText, Tokens.TypeBody, Tokens.SuccessText, TextAnchor.MiddleLeft, true);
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
                    l.IsShort ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                Ui.Size(t, null, 22, 1);
            }

            var time = Ui.Text(card.rectTransform, "Time", c.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Size(time, CardW - 24, 18);
            var count = Ui.Text(card.rectTransform, "Count", c.CountText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            Ui.Size(count, CardW - 24, 18);

            // Nội dung (giá nhiều dòng, nhãn khóa, chữ phóng to) dài hơn thẻ: thu ảnh lại trước, không cắt chữ dưới đáy.
            LayoutRebuilder.ForceRebuildLayoutImmediate(card.rectTransform);
            float over = LayoutUtility.GetPreferredHeight(card.rectTransform) - CardH;
            if (over > 0) Ui.Size(img, CardW - 24, Mathf.Max(48, 100 - over));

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
