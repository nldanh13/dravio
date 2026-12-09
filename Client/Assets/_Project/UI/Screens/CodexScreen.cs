using System;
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
    /// Codex loài, mẫu K3 (S53, H05 §8, UX08 E5, wireframe W40). Thanh trên: ‹ · "Codex" · lọc Họ · lọc Nguyên tố · ×.
    /// Dòng "Đã mở a/30 loài"; lưới ô nhóm theo họ (tiêu đề họ); phải: thẻ chi tiết 280 dp theo trạng thái. Deeplink: <c>codex</c>.
    /// </summary>
    public sealed class CodexScreen : ViewBase
    {
        const float SideW = 280, CellW = 96, CellH = 104;
        const int PerRow = 4;
        static readonly string[] Families = { null, "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" };

        ScreenChrome _chrome;
        UiButton _famBtn, _elemBtn;
        Text _progress;
        RectTransform _grid, _detail;
        UiButton _view;
        string _selected, _family, _element, _signature;
        CodexScreenVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "codex", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.codex.title");
            _famBtn = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "codex.filter.family");
            _famBtn.Clicked += () =>
            {
                _family = Families[(Array.IndexOf(Families, _family) + 1) % Families.Length];
                Refresh();
            };
            _elemBtn = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "codex.filter.element");
            _elemBtn.Clicked += () =>
            {
                int i = _element == null ? -1 : Array.IndexOf(CodexPresenter.Elements, _element);
                _element = i + 1 < CodexPresenter.Elements.Length ? CodexPresenter.Elements[i + 1] : null;
                Refresh();
            };

            var left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, SideW + Tokens.Space3, 0, 0);
            _progress = Ui.Text(left, "Progress", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(_progress.gameObject, "codex.progress");
            Ui.Place(_progress.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(360, 20));
            var area = Ui.Node("Grid", left);
            Ui.Stretch(area, 0, 0, 28, 0);
            _grid = Ui.ScrollV(area, Tokens.Space2, out _);

            var side = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            UxId.Tag(side.gameObject, "codex.detail");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchMin + Tokens.Space2);
            _detail = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _view = Ui.Button(srt, ButtonKind.Secondary, "", "codex.view_dragons");
            Ui.Place((RectTransform)_view.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(SideW - 24, Tokens.TouchMin));
            _view.Clicked += () => ActionBinder.Run(Ctx, _vm?.Detail?.ViewDragons);
        }

        public override void Refresh()
        {
            _vm = CodexPresenter.Screen(Ctx.State, _selected, _family, _element, Loc.Current, Ctx.Rules);
            _progress.text = _vm.ProgressText;
            _famBtn.SetLabel(_vm.FamilyFilterText);
            Ui.FitWidth(_famBtn, 120);
            _elemBtn.SetLabel(_vm.ElementFilterText);
            Ui.FitWidth(_elemBtn, 140);
            _selected = _vm.Detail?.SpeciesId;
            _view.gameObject.SetActive(_vm.Detail?.ViewDragons != null);
            if (_vm.Detail?.ViewDragons != null) ActionBinder.Apply(_view, _vm.Detail.ViewDragons);

            var sb = new StringBuilder(_vm.FamilyFilterText).Append(_vm.ElementFilterText);
            foreach (var g in _vm.Groups) foreach (var c in g.Cells) sb.Append('|').Append(c.SpeciesId).Append(c.State).Append(c.BadgeText).Append(c.Selected);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildGrid();
            BuildDetail();
        }

        void BuildGrid()
        {
            Pve.Clear(_grid);
            if (_vm.EmptyText != null)
            {
                Ui.Text(_grid, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                return;
            }
            foreach (var g in _vm.Groups)
            {
                var head = Ui.Text(_grid, "Family_" + g.FamilyId, g.HeaderText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                UxId.Tag(head.gameObject, "codex.family_header");
                Ui.Size(head, null, 28);
                RectTransform row = null;
                for (int i = 0; i < g.Cells.Count; i++)
                {
                    if (i % PerRow == 0)
                    {
                        row = Ui.Node("Row", _grid);
                        Ui.Row(row, Tokens.Space2);
                        Ui.Size(row, null, CellH);
                    }
                    AddCell(row, g.Cells[i]);
                }
            }
        }

        void AddCell(RectTransform row, CodexCellVM c)
        {
            bool unknown = c.State == CodexState.Unknown;
            var cell = Ui.Image(row, "Species_" + c.SpeciesId, c.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
            Ui.Size(cell, CellW, CellH);
            UxId.Tag(cell.gameObject, unknown ? "codex.cell.unknown" : "codex.cell");
            var rt = cell.rectTransform;
            if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            // Chưa biết: bóng đen, không lộ màu nguyên tố hay tên.
            var shape = Ui.Image(rt, "Shape", unknown ? Tokens.Pal("unknown", "#0E1418") : Tokens.Element(c.ElementId), 26);
            Ui.Place(shape.rectTransform, Ui.TopCenter, new Vector2(0, -8), new Vector2(52, 52));
            if (c.State == CodexState.Seen) shape.color = Color.Lerp(shape.color, Tokens.BgPanelOpaque, 0.5f);
            var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeCaption, unknown ? Tokens.TextTertiary : Tokens.TextPrimary, TextAnchor.UpperCenter, true);
            name.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -64), new Vector2(CellW - 6, 30));
            if (c.BadgeText != null)
            {
                var badge = Ui.Text(rt, "Badge", c.BadgeText, Tokens.TypeCaption,
                    c.State == CodexState.Owned ? Tokens.SuccessText : Tokens.TextSecondary, TextAnchor.MiddleRight, false, FontStyle.Bold);
                Ui.Place(badge.rectTransform, Ui.TopRight, new Vector2(-6, -4), new Vector2(CellW - 12, 16));
            }
            string id = c.SpeciesId;
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (_selected == id) return;
                _selected = id;
                Refresh();
            });
        }

        void BuildDetail()
        {
            Pve.Clear(_detail);
            var d = _vm.Detail;
            if (d == null) return;
            var title = Ui.Text(_detail, "Title", d.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(title.gameObject, "codex.detail.title");
            Ui.Text(_detail, "State", d.StateText, Tokens.TypeCaption, d.State == CodexState.Owned ? Tokens.SuccessText : Tokens.TextSecondary,
                TextAnchor.MiddleLeft, true);
            if (d.ElementId != null)
            {
                var chips = Ui.Node("Chips", _detail);
                Ui.Row(chips, Tokens.Space2);
                Ui.Size(chips, null, 24);
                Ui.ElementChip(chips, d.ElementId, d.ElementText);
            }
            foreach (var line in new[] { d.FamilyText, d.SizeText, d.NicheText, d.WhereText })
                if (line != null) Ui.Text(_detail, "Line", line, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
        }
    }
}
