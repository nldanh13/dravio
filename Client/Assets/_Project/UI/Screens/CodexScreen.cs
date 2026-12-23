using System;
using System.Text;
using Dravio.Core.Skin;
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
        // Hai cột 62% · 38%; lưới 4 thẻ/hàng cùng kích thước cho loài đã mở lẫn chưa mở (đặc tả 22/12).
        const float SideShare = 0.38f, MaxSideW = 320, CellH = 116;
        const int Columns = 4;
        float SideW = 280, CellW = 96;
        static readonly string[] Families = { null, "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" };

        ScreenChrome _chrome;
        UiButton _famBtn, _elemBtn;
        Text _progress;
        Image _progressChip;
        RectTransform _grid, _detail;
        RectTransform _left, _gridArea, _side, _sideArea;
        Vector2 _layoutSize;
        UiButton _view;
        string _selected, _family, _element, _signature;
        CodexScreenVM _vm;

        protected override void Build()
        {
            string species = Link.Arg("species");
            if (species != null && CodexPresenter.State(Ctx.State, species, out _) != CodexState.Unknown)
                _selected = species;
            _chrome = ScreenChrome.Build((RectTransform)transform, "codex", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.codex.title");
            // "Đã mở n/30 loài" thành chip nhỏ cạnh tiêu đề, không chiếm một dòng của lưới.
            var chip = Ui.Card(_chrome.TopBar, "ProgressChip", Tokens.RadiusPill);
            _chrome.TitleChip = chip.rectTransform;
            _progress = Ui.Text(chip.rectTransform, "Progress", "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
            UxId.Tag(_progress.gameObject, "codex.progress");
            Ui.Stretch(_progress.rectTransform, 12, 12, 0, 0);
            _progressChip = chip;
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

            var left = _left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, SideW + Tokens.Space3, 0, 0);
            var area = _gridArea = Ui.Node("Grid", left);
            Ui.Stretch(area, 0, 0, 0, 0);
            _grid = Ui.ScrollV(area, Tokens.Space2, out _);

            var side = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusL);
            var srt = _side = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            UxId.Tag(side.gameObject, "codex.detail");
            var sideArea = _sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchMin + Tokens.Space2);
            _detail = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _view = Ui.Button(srt, ButtonKind.Primary, "", "codex.view_dragons");
            BottomCard.Slim(_view, 2); // nhìn cao ~44 dp
            Ui.Place((RectTransform)_view.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(SideW - 24, Tokens.TouchMin));
            _view.Clicked += () => ActionBinder.Run(Ctx, _vm?.Detail?.ViewDragons);
        }

        public override void Refresh()
        {
            _vm = CodexPresenter.Screen(Ctx.State, _selected, _family, _element, Loc.Current, Ctx.Rules);
            _progress.text = _vm.ProgressText;
            Ui.Size(_progressChip, Mathf.Ceil(_progress.preferredWidth) + 24, Mathf.Max(28, _progress.preferredHeight + 8));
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
            Layout();
        }

        void LateUpdate()
        {
            if (_chrome != null && _chrome.Body.rect.size != _layoutSize) Layout();
        }

        void Layout()
        {
            _layoutSize = _chrome.Body.rect.size;
            float available = _chrome.Body.rect.width > 0 ? _chrome.Body.rect.width : Tokens.CanvasDp.x - 32;
            float sideWidth = Mathf.Min(MaxSideW, Mathf.Max(120, available * SideShare));
            SideW = sideWidth;
            _side.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sideWidth);
            Ui.Stretch(_left, 0, sideWidth + Tokens.Space3, 0, 0);
            float leftWidth = Mathf.Max(1, available - sideWidth - Tokens.Space3);
            Ui.Stretch(_gridArea, 0, 0, 0, 0);
            float cellW = Mathf.Max(80, Mathf.Floor((leftWidth - 8 - (Columns - 1) * Tokens.Space2) / Columns));
            if (Mathf.Abs(cellW - CellW) >= 1)
            {
                CellW = cellW;
                if (_vm != null) { BuildGrid(); }
            }
            var action = (RectTransform)_view.transform;
            action.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, sideWidth - 24);
            float actionHeight = _view.gameObject.activeSelf ? _view.preferredHeight : 0;
            Ui.Place(action, Ui.BottomCenter, new Vector2(0, 12), new Vector2(sideWidth - 24, actionHeight));
            Ui.Stretch(_sideArea, 12, 12, 12, 12 + (actionHeight > 0 ? actionHeight + Tokens.Space2 : 0));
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
                var head = Ui.Text(_grid, "Family_" + g.FamilyId, g.HeaderText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UxId.Tag(head.gameObject, "codex.family_header");
                Ui.Size(head, null, 28);
                var row = Ui.Node("FamilyCells", _grid);
                Ui.WrapRow(row, Tokens.Space2);
                for (int i = 0; i < g.Cells.Count; i++)
                {
                    AddCell(row, g.Cells[i]);
                }
            }
        }

        void AddCell(RectTransform row, CodexCellVM c)
        {
            bool unknown = c.State == CodexState.Unknown;
            var cell = Ui.Image(row, "Species_" + c.SpeciesId, Ui.CellFill(unknown), Tokens.RadiusM, raycast: true);
            // Mọi thẻ cùng một khung cố định, đã mở hay chưa; chữ phóng to thì cả lưới cao thêm như nhau.
            float nameHeight = Mathf.Ceil(DisplaySettings.Sp(Tokens.TypeCaption) * 1.4f) * 2;
            Ui.Size(cell, CellW, Mathf.Max(CellH, 52 + 20 + nameHeight));
            UxId.Tag(cell.gameObject, unknown ? "codex.cell.unknown" : "codex.cell");
            var rt = cell.rectTransform;
            var column = Ui.Column(rt, Tokens.Space1, TextAnchor.UpperCenter);
            column.padding = new RectOffset(6, 6, 8, 8);
            column.childForceExpandWidth = false;
            if (c.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            // Nhãn "Đã thả" (hoặc số dài) rộng hơn khoảng trống cạnh hình: nhãn đứng trên, hình thu nhỏ xuống dưới.
            // Thẻ vẫn cùng cỡ và nhãn không đè lên chân dung.
            Text badge = null;
            float shapeSize = 52;
            if (c.BadgeText != null)
            {
                badge = Ui.Text(rt, "Badge", c.BadgeText, Tokens.TypeCaption,
                    c.State == CodexState.Owned ? Tokens.SuccessText : Tokens.TextSecondary, TextAnchor.UpperRight, false, FontStyle.Bold);
                Ui.Le(badge).ignoreLayout = true;
                var size = new Vector2(Mathf.Ceil(badge.preferredWidth), Mathf.Ceil(badge.preferredHeight));
                Ui.Place(badge.rectTransform, Ui.TopRight, new Vector2(-8, -4), size);
                if (size.x + 8 > (CellW - shapeSize) / 2)
                {
                    column.padding.top = (int)size.y + 6;
                    shapeSize = Mathf.Max(28, 60 - column.padding.top);
                }
            }
            // Chưa biết: bóng nâu đậm, không lộ màu nguyên tố hay tên.
            var shape = Ui.Image(rt, "Shape", unknown ? Tokens.Pal("unknown", "#0E1418") : Tokens.Element(c.ElementId), 26);
            Ui.Size(shape, shapeSize, shapeSize);
            if (!unknown && Skin.Apply(shape, SkinCatalog.SpeciesPortraitPrefix + c.SpeciesId))
            {
                shape.preserveAspect = true;
                Ui.Le(shape).preferredHeight = shapeSize;
                if (c.State == CodexState.Seen) shape.color = new Color(1, 1, 1, 0.5f);
            }
            else if (!unknown)
            {
                // Chưa có chân dung: hình nguyên tố trên nền màu, để ô không chỉ khác nhau bằng màu.
                if (c.State == CodexState.Seen) shape.color = Color.Lerp(shape.color, Tokens.BgPanelOpaque, 0.5f);
                Ui.ElementGlyph(shape.rectTransform, c.ElementId, shapeSize * 0.58f);
            }
            var name = Ui.Text(rt, "Name", c.NameText, Tokens.TypeCaption, unknown ? Tokens.TextTertiary : Tokens.TextPrimary, TextAnchor.UpperCenter, true);
            Ui.BalanceLines(name, CellW - 12);
            Ui.Size(name, CellW - 12, nameHeight);
            if (badge != null) badge.transform.SetAsLastSibling();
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
                Ui.WrapRow(chips, Tokens.Space2);
                Ui.Size(chips, null, 24);
                Ui.ElementChip(chips, d.ElementId, d.ElementText);
            }
            foreach (var line in new[] { d.FamilyText, d.SizeText, d.NicheText, d.WhereText })
                if (line != null) Ui.Text(_detail, "Line", line, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
        }
    }
}
