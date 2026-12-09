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
    /// Lai tạo, mẫu K5 (S37, H04 §8, UX08 C9, wireframe W10). Thanh trên: ‹ · "Lai tạo" · "Kho trứng c/d" · ×.
    /// Trái: ô Bố · + · Mẹ (144 × 168), dưới là danh sách ứng viên (mờ + một lý do; đã chọn một bên thì chỉ hiện cùng họ).
    /// Phải 300 dp: dự báo (loài con, độ hiếm, nguyên tố, câu "không đảm bảo"), giá, thời gian, hồi phục; nút chính
    /// Bắt đầu lai → hộp xác nhận giá → <c>UI_breed_confirm</c>. Deeplink: <c>breed?a=DRG_x</c>.
    /// </summary>
    public sealed class BreedScreen : ViewBase
    {
        const float SideW = 300, ParentW = 144, ParentH = 168, RowH = 48;

        ScreenChrome _chrome;
        Text _storage, _filter;
        RectTransform _parents, _list, _side;
        UiButton _start;
        string _a, _b, _signature;
        BreedScreenVM _vm;

        protected override void Build()
        {
            _a = Link.Arg("a");
            _b = Link.Arg("b");
            _chrome = ScreenChrome.Build((RectTransform)transform, "breed", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.breed.title");
            _storage = Ui.Text(_chrome.TopRight, "Storage", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            UxId.Tag(_storage.gameObject, "breed.storage");
            Ui.Size(_storage, 200, 48);

            var left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, SideW + Tokens.Space3, 0, 0);
            _parents = Ui.Node("Parents", left);
            Ui.Place(_parents, Ui.TopLeft, Vector2.zero, new Vector2(2 * ParentW + 40, ParentH));
            Ui.Row(_parents, Tokens.Space2);

            var head = Ui.Text(left, "Candidates", Loc.Get("ui.breed.candidates"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Place(head.rectTransform, Ui.TopLeft, new Vector2(0, -(ParentH + Tokens.Space2)), new Vector2(120, 20));
            _filter = Ui.Text(left, "Filter", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            _filter.rectTransform.anchorMin = new Vector2(0, 1);
            _filter.rectTransform.anchorMax = new Vector2(1, 1);
            _filter.rectTransform.pivot = new Vector2(1, 1);
            _filter.rectTransform.sizeDelta = new Vector2(-128, 20);
            _filter.rectTransform.anchoredPosition = new Vector2(0, -(ParentH + Tokens.Space2));

            var area = Ui.Node("List", left);
            Ui.Stretch(area, 0, 0, ParentH + Tokens.Space2 + 24, 0);
            _list = Ui.ScrollV(area, Tokens.Space1, out _);
            UxId.Tag(area.gameObject, "breed.candidates");

            var side = Ui.Panel(_chrome.Body, "Forecast", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            UxId.Tag(side.gameObject, "breed.forecast");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _side = Ui.ScrollV(sideArea, Tokens.Space1, out _);

            _start = Ui.Button(srt, ButtonKind.Primary, "", "breed.confirm");
            Ui.Place((RectTransform)_start.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(SideW - 24, Tokens.TouchPrimary));
            _start.Clicked += Confirm;
        }

        public override void Refresh()
        {
            _vm = BreedPresenter.Screen(Ctx.State, _a, _b, Ctx.Now, Loc.Current, Ctx.Rules);
            _storage.text = _vm.StorageText;
            _filter.text = _vm.FilterText ?? "";
            ActionBinder.Apply(_start, _vm.Start);

            var sb = new StringBuilder(_a).Append('|').Append(_b);
            foreach (var c in _vm.Candidates) sb.Append('|').Append(c.DragonId).Append(c.ReasonText).Append(c.Selected);
            foreach (var c in _vm.Cost) sb.Append('|').Append(c.IsShort);
            foreach (var r in _vm.Running) sb.Append('|').Append(r);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildParents();
            BuildList();
            BuildSide();
        }

        void BuildParents()
        {
            Pve.Clear(_parents);
            AddParent(_vm.ParentA, "breed.parent_a", () => _a = null);
            var plus = Ui.Text(_parents, "Plus", "+", Tokens.TypeTitle, Tokens.TextSecondary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Size(plus, 24, ParentH);
            AddParent(_vm.ParentB, "breed.parent_b", () => _b = null);
        }

        void AddParent(BreedParentVM p, string uxId, System.Action clear)
        {
            var card = Ui.Image(_parents, "Parent", p.DragonId == null ? Tokens.BgPanel : Tokens.BgRaised, Tokens.RadiusL, raycast: true);
            Ui.Size(card, ParentW, ParentH);
            UxId.Tag(card.gameObject, uxId);
            var rt = card.rectTransform;
            var label = Ui.Text(rt, "Label", p.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Place(label.rectTransform, Ui.TopCenter, new Vector2(0, -6), new Vector2(ParentW - 12, 16));
            if (p.DragonId == null)
            {
                Ui.Ring(rt, "Dashed", Tokens.TextTertiary, Tokens.RadiusL, 2);
                var t = Ui.Text(rt, "Empty", p.EmptyText, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter);
                Ui.Stretch(t.rectTransform);
                return;
            }
            var portrait = Ui.Image(rt, "Portrait", Tokens.Element(p.ElementId), 28);
            Ui.Place(portrait.rectTransform, Ui.TopCenter, new Vector2(0, -26), new Vector2(56, 56));
            var name = Ui.Text(rt, "Name", p.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -88), new Vector2(ParentW - 8, 20));
            var lv = Ui.Text(rt, "Level", p.LevelText + " · " + p.ElementText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Place(lv.rectTransform, Ui.TopCenter, new Vector2(0, -110), new Vector2(ParentW - 8, 16));
            var chipHost = Ui.Node("Rarity", rt);
            Ui.Place(chipHost, Ui.BottomCenter, new Vector2(0, 12), new Vector2(ParentW - 16, 24));
            Ui.Row(chipHost, 0, TextAnchor.MiddleCenter);
            HatchScreen.RarityChip(chipHost, p.RarityId, p.RarityText);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { clear(); Refresh(); });
        }

        void BuildList()
        {
            Pve.Clear(_list);
            foreach (var c in _vm.Candidates)
            {
                var row = Ui.Image(_list, "Cand_" + c.DragonId, c.Selected ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "breed.candidate");
                var rt = row.rectTransform;
                row.gameObject.AddComponent<CanvasGroup>().alpha = c.Eligible || c.Selected ? 1f : 0.5f;
                if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var dot = Ui.Image(rt, "Element", Tokens.Element(c.ElementId), 12);
                Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(24, 24));
                var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(44, -4), new Vector2(200, 20));
                var info = Ui.Text(rt, "Info", c.InfoText, Tokens.TypeCaption, Tokens.TextSecondary);
                Ui.Place(info.rectTransform, Ui.BottomLeft, new Vector2(44, 6), new Vector2(220, 16));
                if (c.ReasonText != null)
                {
                    var reason = Ui.Text(rt, "Reason", c.ReasonText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleRight, true);
                    Ui.Place(reason.rectTransform, Ui.MiddleRight, new Vector2(-12, 0), new Vector2(140, 40));
                }
                var vm = c;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Pick(vm));
            }
        }

        void Pick(BreedCandidateVM c)
        {
            if (c.Selected)
            {
                if (_a == c.DragonId) _a = null;
                if (_b == c.DragonId) _b = null;
            }
            else if (!c.Eligible)
            {
                Ctx.Root.Toast(c.ReasonText, ToastKind.Info);
                return;
            }
            else if (_a == null) _a = c.DragonId;
            else _b = c.DragonId;
            Refresh();
        }

        void BuildSide()
        {
            Pve.Clear(_side);
            foreach (var r in _vm.Running)
                Ui.Text(_side, "Running", r, Tokens.TypeCaption, Tokens.Info, TextAnchor.MiddleLeft, true);
            if (_vm.Outcomes.Count == 0)
            {
                Ui.Text(_side, "Hint", Loc.Get("ui.breed.need_pair"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                return;
            }
            Pve.Header(_side, Loc.Get("ui.breed.outcomes"), null);
            foreach (var o in _vm.Outcomes) Odds(_side, o, "breed.outcome");
            Pve.Header(_side, Loc.Get("ui.breed.rarity"), null);
            foreach (var o in _vm.Rarities) Odds(_side, o, "breed.rarity");
            Pve.Header(_side, Loc.Get("ui.breed.element"), null);
            foreach (var o in _vm.Elements) Odds(_side, o, "breed.element");
            var disc = Ui.Text(_side, "Disclaimer", _vm.DisclaimerText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(disc.gameObject, "breed.disclaimer");
            Ui.Text(_side, "Sure", _vm.SureEggText, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.UpperLeft, true);
            foreach (var c in _vm.Cost) CostLine(_side, c);
            Ui.Text(_side, "Time", _vm.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Text(_side, "Rest", _vm.RestText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
        }

        static void Odds(RectTransform parent, OddsRowVM o, string uxId)
        {
            var row = Ui.Node("Odds_" + o.Id, parent);
            Ui.Size(row, null, 20);
            UxId.Tag(row.gameObject, uxId);
            var name = Ui.Text(row, "Name", o.NameText, Tokens.TypeCaption, Tokens.TextPrimary);
            Ui.Place(name.rectTransform, Ui.MiddleLeft, Vector2.zero, new Vector2(120, 20));
            var bar = Ui.Bar(row, "Bar", o.ElementId != null ? Tokens.Element(o.ElementId) : Tokens.BrandPrimary, 8);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(0, 0.5f);
            brt.anchorMax = new Vector2(1, 0.5f);
            brt.offsetMin = new Vector2(124, -4);
            brt.offsetMax = new Vector2(-52, 4);
            bar.Set(o.Value01);
            var pct = Ui.Text(row, "Pct", o.PercentText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Place(pct.rectTransform, Ui.MiddleRight, Vector2.zero, new Vector2(48, 20));
        }

        static void CostLine(RectTransform parent, CostLineVM c)
        {
            var line = Ui.Node("Cost_" + c.ResourceId, parent);
            Ui.Size(line, null, 22);
            Ui.Row(line, Tokens.Space2);
            var icon = ResourceIcon.Create(line, c.ResourceId, 18);
            Ui.Size(icon, 18, 18);
            // Cần / có; thiếu thì đỏ + ×, không chỉ dựa vào màu (C-16).
            var t = Ui.Text(line, "Amount", c.NeedText + " / " + c.HaveText + (c.IsShort ? "  ×" : ""), Tokens.TypeBody,
                c.IsShort ? Tokens.DangerText : Tokens.TextPrimary);
            Ui.Size(t, null, 22, 1);
        }

        /// <summary>confirm_cost (S37 §4): giá, thời gian bận/nghỉ, giữ 1 ô kho trứng.</summary>
        void Confirm()
        {
            var a = _vm?.Start;
            if (a == null || !a.Enabled) return;
            var lines = _vm.ConfirmLines;
            var cost = _vm.Cost;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "breed_confirm",
                Title = Loc.Get("ui.breed.confirm_title"),
                PrimaryLabel = Loc.Get("ui.breed.start"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                BuildBody = (body, c) =>
                {
                    foreach (var line in cost) CostLine(body, line);
                    foreach (var line in lines) Ui.Text(body, "Line", line, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                },
                OnPrimary = () => Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
                {
                    if (!r.Accepted) return;
                    Ctx.Root.Toast(Loc.Get("ui.toast.breed_started"), ToastKind.Success);
                    _a = _b = null;
                    _signature = null;
                    Refresh();
                }, a.Payload),
            });
        }
    }
}
