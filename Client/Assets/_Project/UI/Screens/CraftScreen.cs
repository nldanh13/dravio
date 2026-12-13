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
    /// Chế tạo, mẫu K3 (S28, H05 §9, UX08 E9, wireframe W71). Thanh trên: ‹ · "Chế tạo" · tab trạm · ×. Trái: lọc
    /// Tất cả · Làm được · Trang bị · Vật phẩm + danh sách công thức dòng 72 ("Làm được ×n" / "Cần Nhà chính n").
    /// Phải: ô đầu ra 96, nguyên liệu "cần · có" (thiếu: đỏ ✕ "thiếu n", chạm → nguồn kiếm), bộ chọn số lần C-23,
    /// dòng xem trước; nút chính Chế tạo (64) → hộp confirm_cost. Deeplink: <c>craft?station=BLD_x</c>, <c>craft?recipe=REC_x</c>.
    /// </summary>
    public sealed class CraftScreen : ViewBase
    {
        const float RowH = 72;

        ScreenChrome _chrome;
        RectTransform _filters, _list, _detail;
        UiButton _confirm;
        string _station, _filter = "all", _recipe, _signature;
        int _qty = 1;
        CraftScreenVM _vm;

        protected override void Build()
        {
            _station = Link.Arg("station");
            _recipe = Link.Arg("recipe");
            _chrome = ScreenChrome.Build((RectTransform)transform, "craft", Ctx.Root);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.52f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space2, out _);
            _filters = Ui.Node("Filters", leftContent);
            Ui.Column(_filters, Tokens.Space1);
            _list = Ui.Node("List", leftContent);
            Ui.Column(_list, Tokens.Space2);

            var side = Ui.Panel(_chrome.Body, "Recipe", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.52f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space2, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "craft.detail");
            var sideArea = Ui.Node("Body", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12);
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _detail = Ui.Node("Values", sideContent);
            Ui.Column(_detail, Tokens.Space1);

            _confirm = Ui.Button(sideContent, ButtonKind.Primary, "", "craft.confirm");
            Ui.Size(_confirm, null, Tokens.TouchPrimary);
            _confirm.Clicked += OpenConfirm;
        }

        public override void Refresh()
        {
            _vm = CraftPresenter.Screen(Ctx.State, _station, _filter, _recipe, _qty, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.TitleText;
            var d = _vm.Detail;
            _recipe = d?.RecipeId;
            _qty = d?.Qty ?? 1;
            foreach (var t in _vm.Stations) if (t.Selected) _station = t.Id;
            _confirm.gameObject.SetActive(d != null);
            if (d != null) ActionBinder.Apply(_confirm, d.Confirm);

            var sb = new StringBuilder(_station).Append(_filter).Append(_vm.EmptyText);
            foreach (var r in _vm.Rows) sb.Append('|').Append(r.RecipeId).Append(r.CanMakeText).Append(r.LockText).Append(r.Selected);
            if (d != null)
            {
                sb.Append(d.QtyText).Append(d.MaxQty);
                foreach (var x in d.Inputs) sb.Append('|').Append(x.Text);
            }
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildTabs();
            BuildList();
            BuildDetail();
        }

        void BuildTabs()
        {
            Pve.Clear(_chrome.TopRight);
            foreach (var t in _vm.Stations)
            {
                var b = Ui.Button(_chrome.TopRight, ButtonKind.Flat, t.LabelText, "craft.station." + t.Id, new Vector2(96, Tokens.TouchMin));
                Ui.FitWidth(b, 96);
                b.SetSelected(t.Selected);
                string id = t.Id;
                b.Clicked += () =>
                {
                    if (id == _station) return;
                    _station = id;
                    _recipe = null;
                    _qty = 1;
                    Refresh();
                };
            }
            Pve.Clear(_filters);
            RectTransform filterRow = null;
            int filterIndex = 0;
            foreach (var f in _vm.Filters)
            {
                if (filterIndex++ % 2 == 0)
                {
                    filterRow = Ui.Node("Row", _filters);
                    Ui.Row(filterRow, Tokens.Space1);
                }
                var b = Ui.Button(filterRow, ButtonKind.Flat, f.LabelText, "craft.filter." + f.Id);
                Ui.Size(b, Tokens.TouchMin, Tokens.TouchMin, 1);
                b.SetSelected(f.Selected);
                string id = f.Id;
                b.Clicked += () =>
                {
                    if (id == _filter) return;
                    _filter = id;
                    Refresh();
                };
            }
        }

        void BuildList()
        {
            Pve.Clear(_list);
            if (_vm.EmptyText != null)
            {
                var t = Ui.Text(_list, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                UxId.Tag(t.gameObject, "craft.empty");
                return;
            }
            foreach (var r in _vm.Rows)
            {
                var row = Ui.Image(_list, "Recipe_" + r.RecipeId, r.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "craft.row");
                var rt = row.rectTransform;
                var layout = Ui.Row(rt, Tokens.Space2, TextAnchor.UpperLeft);
                layout.padding = new RectOffset(10, 10, 10, 10);
                if (r.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var icon = Ui.Image(rt, "Icon", r.RarityId != null ? Tokens.Rarity(r.RarityId) : Tokens.Placeholder, 8);
                Ui.Size(icon, 52, 52);
                var info = Ui.Node("Info", rt);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", r.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Text(info, "Kind", r.KindText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                string state = r.LockText ?? r.CanMakeText;
                if (state != null)
                {
                    var st = Ui.Text(info, "State", (r.LockText == null ? "● " : "") + state, Tokens.TypeCaption,
                        r.LockText != null ? Tokens.TextTertiary : Tokens.SuccessText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(st.gameObject, r.LockText != null ? "craft.row.locked" : "craft.row.can");
                }
                string id = r.RecipeId;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (id == _recipe) return;
                    _recipe = id;
                    _qty = 1;
                    Refresh();
                });
            }
        }

        void BuildDetail()
        {
            Pve.Clear(_detail);
            var d = _vm.Detail;
            if (d == null) return;
            var head = Ui.Node("Output", _detail);
            Ui.Row(head, Tokens.Space2, TextAnchor.UpperLeft);
            Ui.Size(head, null, 96);
            var box = Ui.Image(head, "Box", d.RarityId != null ? Tokens.Rarity(d.RarityId) : Tokens.Placeholder, Tokens.RadiusM);
            Ui.Size(box, 96, 96);
            UxId.Tag(box.gameObject, "craft.output");
            var info = Ui.Node("Info", head);
            Ui.Size(info, 0, null, 1);
            Ui.Column(info, Tokens.Space1);
            Ui.Text(info, "Name", d.OutputText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            if (d.RarityText != null) Ui.Text(info, "Rarity", d.RarityText, Tokens.TypeCaption, Tokens.Rarity(d.RarityId), TextAnchor.MiddleLeft, true);
            if (d.StatText != null) Ui.Text(info, "Stat", d.StatText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            if (d.SubText != null)
            {
                var sub = Ui.Text(info, "Sub", d.SubText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(sub.gameObject, "craft.output.sub");
            }

            Pve.Header(_detail, Loc.Get("ui.craft.inputs"), null);
            foreach (var x in d.Inputs)
            {
                var row = Ui.Node("Input_" + x.ItemId, _detail);
                Ui.Column(row, Tokens.Space1);
                Ui.Size(row, null, x.Short && x.SourceTarget != null ? Tokens.TouchMin : 28);
                UxId.Tag(row.gameObject, x.Short ? "craft.input.short" : "craft.input");
                Ui.Text(row, "Text", (x.Short ? "✕ " : "√ ") + x.Text, Tokens.TypeCaption,
                    x.Short ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                if (x.Short)
                {
                    Ui.Text(row, "Short", x.ShortText, Tokens.TypeCaption, Tokens.DangerText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    if (x.SourceTarget != null)
                    {
                        var btn = row.gameObject.AddComponent<Button>();
                        var hit = row.gameObject.AddComponent<Image>();
                        hit.color = new Color(0, 0, 0, 0);
                        btn.targetGraphic = hit;
                        string target = x.SourceTarget;
                        btn.onClick.AddListener(() => Ctx.Root.Open(target));
                    }
                }
            }

            // C-23: − ×n + Tối đa.
            var qty = Ui.Node("Qty", _detail);
            Ui.Row(qty, Tokens.Space2);
            Ui.Size(qty, null, Tokens.TouchMin);
            UxId.Tag(qty.gameObject, "craft.qty");
            var minus = Ui.Button(qty, ButtonKind.Secondary, "−", "craft.qty.minus", new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            Ui.Size(minus, Tokens.TouchMin, Tokens.TouchMin);
            minus.SetEnabled(d.Qty > 1, Loc.Get("ui.reason.quantity_min"));
            minus.Clicked += () => SetQty(_qty - 1);
            var n = Ui.Text(qty, "N", d.QtyText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Size(n, Tokens.TouchMin, Tokens.TouchMin, 1);
            var plus = Ui.Button(qty, ButtonKind.Secondary, "+", "craft.qty.plus", new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            Ui.Size(plus, Tokens.TouchMin, Tokens.TouchMin);
            plus.SetEnabled(d.Qty < d.MaxQty, Loc.Get("ui.reason.quantity_max"));
            plus.Clicked += () => SetQty(_qty + 1);
            var max = Ui.Button(_detail, ButtonKind.Flat, Loc.Get("ui.craft.max"), "craft.qty.max");
            Ui.Size(max, null, Tokens.TouchMin);
            max.SetEnabled(d.Qty < d.MaxQty, Loc.Get("ui.reason.quantity_max"));
            max.Clicked += () => SetQty(d.MaxQty);

            var prev = Ui.Text(_detail, "Preview", d.PreviewText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            UxId.Tag(prev.gameObject, "craft.preview");
        }

        void SetQty(int q)
        {
            _qty = q;
            Refresh();
        }

        /// <summary>confirm_cost (C-14): liệt kê nguyên liệu trừ và đầu ra rồi mới gửi.</summary>
        void OpenConfirm()
        {
            var d = _vm?.Detail;
            if (d == null || !d.Confirm.Enabled) return;
            var a = d.Confirm;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "craft_confirm",
                Title = Loc.Get("ui.craft.confirm_title"),
                Body = d.ConfirmBodyText,
                PrimaryLabel = Loc.Get("ui.craft.confirm"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                OnPrimary = () => ActionBinder.Run(Ctx, a),
            });
        }
    }
}
