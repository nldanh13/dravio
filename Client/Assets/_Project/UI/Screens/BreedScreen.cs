using System.Text;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Lai tạo, mẫu K5 (S37, H04 §8, UX08 C9, wireframe W10). Thanh trên: ‹ · "Lai tạo" · "Kho trứng c/d" · ×.
    /// Trái: ô Bố · + · Mẹ, dưới là danh sách ứng viên (mờ + một lý do; đã chọn một bên thì chỉ hiện cùng họ).
    /// Phải: dự báo (loài con, độ hiếm, nguyên tố, câu "không đảm bảo"), giá, thời gian, hồi phục; mỗi vùng cuộn và thẻ tự tăng chiều cao. Nút chính
    /// Bắt đầu lai → hộp xác nhận giá → <c>UI_breed_confirm</c>. Deeplink: <c>breed?a=DRG_x</c>.
    /// </summary>
    public sealed class BreedScreen : ViewBase
    {
        const float ParentH = 168, RowH = 64;

        ScreenChrome _chrome;
        Text _storage, _filter;
        RectTransform _parents, _list, _side;
        UiButton _start;
        string _a, _b, _parentsSignature, _candidatesSignature, _forecastSignature;
        readonly List<Text> _reasonBindings = new List<Text>();
        readonly List<Text> _runningBindings = new List<Text>();
        readonly Dictionary<string, Text> _costBindings = new Dictionary<string, Text>();
        BreedScreenVM _vm;

        protected override void Build()
        {
            _a = Link.Arg("a");
            _b = Link.Arg("b");
            _chrome = ScreenChrome.Build((RectTransform)transform, "breed", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.breed.title");
            _storage = Ui.Text(_chrome.TopRight, "Storage", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_storage.gameObject, "breed.storage");
            Ui.Size(_storage, 200, 48);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.55f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space2, out _);
            _parents = Ui.Node("Parents", leftContent);
            Ui.Row(_parents, Tokens.Space2);
            Ui.Text(leftContent, "Candidates", Loc.Get("ui.breed.candidates"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            _filter = Ui.Text(leftContent, "Filter", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            _list = Ui.Node("List", leftContent);
            Ui.Column(_list, Tokens.Space1);
            UxId.Tag(_list.gameObject, "breed.candidates");

            var side = Ui.Panel(_chrome.Body, "Forecast", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.55f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space2, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "breed.forecast");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12);
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _side = Ui.Node("Values", sideContent);
            Ui.Column(_side, Tokens.Space1);
            _start = Ui.Button(sideContent, ButtonKind.Primary, "", "breed.confirm");
            Ui.Size(_start, null, Tokens.TouchPrimary);
            _start.Clicked += Confirm;
        }

        public override void Refresh()
        {
            _vm = BreedPresenter.Screen(Ctx.State, _a, _b, Ctx.Now, Loc.Current, Ctx.Rules);
            _storage.text = _vm.StorageText;
            _filter.text = _vm.FilterText ?? "";
            ActionBinder.Apply(_start, _vm.Start);

            // Invalid deep-link IDs must not occupy an empty parent slot.
            _a = _vm.ParentA.DragonId;
            _b = _vm.ParentB.DragonId;
            string ParentKey(BreedParentVM p) => string.Join("|", p.DragonId, p.NameText, p.LevelText,
                p.RarityId, p.ElementId, Ctx.State.Dragon(p.DragonId)?.SpeciesId);
            string sig = ParentKey(_vm.ParentA) + ";" + ParentKey(_vm.ParentB);
            if (_parentsSignature != sig) { _parentsSignature = sig; BuildParents(); }

            var sb = new StringBuilder();
            foreach (var c in _vm.Candidates)
                sb.Append(c.DragonId).Append('|').Append(c.NameText).Append('|').Append(c.InfoText).Append('|')
                    .Append(c.ElementId).Append('|').Append(c.Eligible).Append('|').Append(c.Selected)
                    .Append('|').Append(c.ReasonText != null).Append(';');
            sig = sb.ToString();
            if (_candidatesSignature != sig) { _candidatesSignature = sig; BuildList(); }
            for (int i = 0; i < _reasonBindings.Count; i++)
                if (_reasonBindings[i] != null) _reasonBindings[i].text = _vm.Candidates[i].ReasonText;

            sb = new StringBuilder().Append(_vm.Running.Count).Append('|').Append(_vm.TimeText).Append('|')
                .Append(_vm.RestText).Append('|').Append(_vm.DisclaimerText).Append('|').Append(_vm.SureEggText);
            foreach (var rows in new[] { _vm.Outcomes, _vm.Rarities, _vm.Elements })
            {
                sb.Append('#');
                foreach (var o in rows)
                    sb.Append(o.Id).Append('|').Append(o.NameText).Append('|').Append(o.ElementId)
                        .Append('|').Append(o.Value01).Append('|').Append(o.PercentText).Append(';');
            }
            foreach (var c in _vm.Cost) sb.Append('|').Append(c.ResourceId);
            sig = sb.ToString();
            if (_forecastSignature != sig) { _forecastSignature = sig; BuildSide(); }
            for (int i = 0; i < _runningBindings.Count; i++) _runningBindings[i].text = _vm.Running[i];
            foreach (var c in _vm.Cost)
                if (_costBindings.TryGetValue(c.ResourceId, out var t)) BindCost(t, c);
        }

        void BuildParents()
        {
            Pve.Clear(_parents);
            AddParent(_vm.ParentA, "breed.parent_a", () => _a = null);
            var plus = Ui.Text(_parents, "Plus", "+", Tokens.TypeTitle, Tokens.TextSecondary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Size(plus, Mathf.Max(24, plus.preferredWidth), Tokens.TouchMin);
            AddParent(_vm.ParentB, "breed.parent_b", () => _b = null);
        }

        void AddParent(BreedParentVM p, string uxId, System.Action clear)
        {
            var card = Ui.Image(_parents, "Parent", p.DragonId == null ? Tokens.BgPanel : Tokens.BgRaised, Tokens.RadiusL, raycast: true);
            Ui.Size(card, Tokens.TouchMin, ParentH, 1);
            UxId.Tag(card.gameObject, uxId);
            var rt = card.rectTransform;
            var layout = Ui.Column(rt, Tokens.Space1);
            layout.padding = new RectOffset(8, 8, 8, 8);
            Ui.Text(rt, "Label", p.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            if (p.DragonId == null)
            {
                Ui.Ring(rt, "Dashed", Tokens.TextTertiary, Tokens.RadiusL, 2);
                Ui.Text(rt, "Empty", p.EmptyText, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                return;
            }
            var portraitRow = Ui.Node("PortraitRow", rt);
            Ui.Row(portraitRow, 0, TextAnchor.MiddleCenter);
            var frame = Ui.Image(portraitRow, "PortraitFrame", Tokens.BgPanelOpaque, Tokens.RadiusM);
            Ui.Size(frame, 60, 60);
            Ui.Ring(frame.rectTransform, "Rarity", Tokens.Rarity(p.RarityId), Tokens.RadiusM, 2);
            var portrait = Ui.Image(frame.rectTransform, "Portrait", Color.clear);
            Ui.Stretch(portrait.rectTransform, 3, 3, 3, 3);
            portrait.preserveAspect = true;
            var dragon = Ctx.State.Dragon(p.DragonId);
            if (dragon != null)
                Ctx.Portraits?.Request(new PortraitRecipe
                {
                    SpeciesId = dragon.SpeciesId, Element = p.ElementId, Rarity = p.RarityId, SizePx = 96,
                }, portrait, urgent: true);
            Ui.Text(rt, "Name", p.NameText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Text(rt, "Level", p.LevelText + " · " + p.ElementText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            var chipHost = Ui.Node("Rarity", rt);
            Ui.Column(chipHost, 0);
            HatchScreen.RarityChip(chipHost, p.RarityId, p.RarityText);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { clear(); Refresh(); });
        }

        void BuildList()
        {
            Pve.Clear(_list);
            _reasonBindings.Clear();
            foreach (var c in _vm.Candidates)
            {
                var row = Ui.Image(_list, "Cand_" + c.DragonId,
                    c.Selected || !c.Eligible ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM, raycast: true);
                Ui.Size(row, null, RowH);
                UxId.Tag(row.gameObject, "breed.candidate");
                var rt = row.rectTransform;
                var layout = Ui.Row(rt, Tokens.Space2, TextAnchor.UpperLeft);
                layout.padding = new RectOffset(12, 12, 8, 8);
                if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var color = Tokens.Element(c.ElementId);
                if (!c.Eligible && !c.Selected) color.a = 0.45f;
                var dot = Ui.Image(rt, "Element", color, 12);
                Ui.Size(dot, 24, 24);
                var info = Ui.Node("Info", rt);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", c.NameText, Tokens.TypeBody,
                    c.Eligible || c.Selected ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Ui.Text(info, "Info", c.InfoText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                Text reason = null;
                if (c.ReasonText != null)
                    reason = Ui.Text(info, "Reason", c.ReasonText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleLeft, true);
                _reasonBindings.Add(reason);
                string id = c.DragonId;
                var btn = row.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    var current = _vm.Candidates.Find(x => x.DragonId == id);
                    if (current != null) Pick(current);
                });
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
            _runningBindings.Clear();
            _costBindings.Clear();
            foreach (var r in _vm.Running)
                _runningBindings.Add(Ui.Text(_side, "Running", r, Tokens.TypeCaption, Tokens.Info, TextAnchor.MiddleLeft, true));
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
            foreach (var c in _vm.Cost) _costBindings[c.ResourceId] = CostLine(_side, c);
            Ui.Text(_side, "Time", _vm.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            Ui.Text(_side, "Rest", _vm.RestText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
        }

        static void Odds(RectTransform parent, OddsRowVM o, string uxId)
        {
            var row = Ui.Node("Odds_" + o.Id, parent);
            Ui.Column(row, Tokens.Space1);
            Ui.Size(row, null, 32);
            UxId.Tag(row.gameObject, uxId);
            var labels = Ui.Node("Labels", row);
            Ui.Row(labels, Tokens.Space2, TextAnchor.UpperLeft);
            var name = Ui.Text(labels, "Name", o.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            Ui.Size(name, 0, null, 1);
            var pct = Ui.Text(labels, "Pct", o.PercentText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperRight, true, FontStyle.Bold);
            Ui.Size(pct, Mathf.Max(48, pct.preferredWidth), null);
            var bar = Ui.Bar(row, "Bar", o.ElementId != null ? Tokens.Element(o.ElementId) : Tokens.BrandPrimary, 6);
            Ui.Size(bar, null, 6);
            bar.Set(o.Value01);
        }

        static Text CostLine(RectTransform parent, CostLineVM c)
        {
            var line = Ui.Node("Cost_" + c.ResourceId, parent);
            Ui.Size(line, null, Mathf.Max(24, 22 * DisplaySettings.TextScale));
            Ui.Row(line, Tokens.Space2);
            var icon = ResourceIcon.Create(line, c.ResourceId, 18);
            Ui.Size(icon, 18, 18);
            // Cần / có; thiếu thì đỏ + ×, không chỉ dựa vào màu (C-16).
            var t = Ui.Text(line, "Amount", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(t, null, Mathf.Max(24, 22 * DisplaySettings.TextScale), 1);
            BindCost(t, c);
            return t;
        }

        static void BindCost(Text t, CostLineVM c)
        {
            t.text = c.NeedText + " / " + c.HaveText + (c.IsShort ? "  ×" : "");
            t.color = c.IsShort ? Tokens.DangerText : Tokens.TextPrimary;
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
                    Refresh();
                }, a.Payload),
            });
        }
    }
}
