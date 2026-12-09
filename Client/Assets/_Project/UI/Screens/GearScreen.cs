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
    /// Trang bị một rồng (S35, H04 §6, UX08 C6, wireframe W08/W32). Thanh trên: ‹ · "Trang bị · {rồng}" · tab Bộ 1/2/3 · ×.
    /// Trái: 3 ô dọc 200 × 80 (ô khóa ghi cấp mở). Giữa: lưới túi lọc theo ô đang chọn, 3 cột. Phải: thẻ so sánh 2 cột +
    /// dòng thay đổi lên rồng; dưới: Cường hóa (48) và Mặc/Tháo (64). Menu ⋯ (khảm ngọc, nâng độ hiếm P2; phân rã thiếu
    /// thao tác) chưa hiện. Deeplink: <c>gear?id=DRG_x</c>.
    /// </summary>
    public sealed class GearScreen : ViewBase
    {
        // Lưới giữa 3 cột 88 dp (S35 ghi 120 dp): thân 736 dp không đủ cho 200 + 3 × 120 + thẻ so sánh.
        const float SlotW = 200, SlotH = 80, SideW = 232, CardW = 88, CardH = 88;
        const int PerRow = 3;

        ScreenChrome _chrome;
        RectTransform _slots, _grid, _compare;
        Text _listTitle;
        UiButton _enhance, _primary;
        readonly UiButton[] _presets = new UiButton[3];
        string _dragonId, _selected, _signature;
        int _slot;
        GearScreenVM _vm;

        protected override void Build()
        {
            _dragonId = Link.Arg("id");
            _chrome = ScreenChrome.Build((RectTransform)transform, "gear", Ctx.Root);
            for (int i = 0; i < _presets.Length; i++)
            {
                int index = i;
                var b = Ui.Button(_chrome.TopRight, ButtonKind.Flat, "", "gear.preset." + (i + 1), new Vector2(64, 40));
                Ui.Size(b, 64, 40);
                b.Clicked += () =>
                {
                    if (_vm == null || index == _vm.ActivePreset) return;
                    ActionBinder.Run(Ctx, _vm.Presets[index]);
                };
                _presets[i] = b;
            }

            _slots = Ui.Node("Slots", _chrome.Body);
            Ui.Place(_slots, Ui.TopLeft, Vector2.zero, new Vector2(SlotW, 3 * SlotH + 2 * Tokens.Space2));
            Ui.Column(_slots, Tokens.Space2);

            var mid = Ui.Node("Bag", _chrome.Body);
            Ui.Stretch(mid, SlotW + Tokens.Space3, SideW + Tokens.Space3, 0, 0);
            _listTitle = Ui.Text(mid, "Title", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(_listTitle.gameObject, "gear.list");
            Ui.Place(_listTitle.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(280, 20));
            var area = Ui.Node("Grid", mid);
            Ui.Stretch(area, 0, 0, 24, 0);
            _grid = Ui.ScrollV(area, Tokens.Space2, out _);

            var side = Ui.Panel(_chrome.Body, "Compare", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            UxId.Tag(side.gameObject, "gear.compare");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _compare = Ui.ScrollV(sideArea, Tokens.Space1, out _);

            _enhance = Ui.Button(srt, ButtonKind.Secondary, "", "gear.enhance");
            Ui.Place((RectTransform)_enhance.transform, Ui.BottomLeft, new Vector2(12, 12 + 8), new Vector2(96, Tokens.TouchMin));
            _enhance.Clicked += OpenEnhance;
            _primary = Ui.Button(srt, ButtonKind.Primary, "", "gear.equip");
            Ui.Place((RectTransform)_primary.transform, Ui.BottomRight, new Vector2(-12, 12), new Vector2(SideW - 96 - 32, Tokens.TouchPrimary));
            _primary.Clicked += OnPrimary;
        }

        public override void Refresh()
        {
            _vm = GearPresenter.Screen(Ctx.State, _dragonId, _slot, _selected, Loc.Current, Ctx.Rules);
            if (_vm == null)
            {
                Ctx.Root.Back();
                return;
            }
            _chrome.Title.text = _vm.TitleText;
            for (int i = 0; i < _presets.Length; i++)
            {
                ActionBinder.Apply(_presets[i], _vm.Presets[i]);
                _presets[i].SetEnabled(true, null);
                _presets[i].SetSelected(i == _vm.ActivePreset);
            }
            _listTitle.text = _vm.ListTitleText;
            _selected = _vm.SelectedGearId;
            ActionBinder.Apply(_primary, _vm.Primary);
            _enhance.gameObject.SetActive(_vm.Enhance != null);
            if (_vm.Enhance != null)
            {
                _enhance.SetLabel(_vm.Enhance.LabelText);
                _enhance.SetEnabled(_vm.Enhance.Enabled, _vm.Enhance.DisabledReasonText);
            }

            var sb = new StringBuilder(_vm.ListTitleText).Append(_vm.ActivePreset).Append(_vm.DeltaText);
            foreach (var x in _vm.Slots) sb.Append('|').Append(x.GearId).Append(x.LevelText).Append(x.Selected).Append(x.Locked);
            foreach (var x in _vm.Items) sb.Append('|').Append(x.GearId).Append(x.LevelText).Append(x.WornText).Append(x.Selected);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildSlots();
            BuildGrid();
            BuildCompare();
        }

        void BuildSlots()
        {
            Pve.Clear(_slots);
            foreach (var x in _vm.Slots)
            {
                var box = Ui.Image(_slots, "Slot_" + x.Slot, x.Locked ? Tokens.BgPanelOpaque : x.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(box, SlotW, SlotH);
                UxId.Tag(box.gameObject, "gear.slot." + x.Slot);
                var rt = box.rectTransform;
                if (x.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var label = Ui.Text(rt, "Label", x.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(label.rectTransform, Ui.TopLeft, new Vector2(10, -6), new Vector2(SlotW - 20, 16));
                var icon = Ui.Image(rt, "Icon", x.RarityId != null ? Tokens.Rarity(x.RarityId) : Tokens.BgPanelOpaque, 8);
                Ui.Place(icon.rectTransform, Ui.BottomLeft, new Vector2(10, 8), new Vector2(44, 44));
                if (x.Locked)
                {
                    var t = Ui.Text(rt, "Lock", x.LockText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                    Ui.Place(t.rectTransform, Ui.BottomLeft, new Vector2(62, 8), new Vector2(SlotW - 72, 44));
                    continue;
                }
                var name = Ui.Text(rt, "Name", x.GearId != null ? x.NameText + " " + x.LevelText : x.NameText, Tokens.TypeBody,
                    x.GearId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(name.rectTransform, Ui.BottomLeft, new Vector2(62, 28), new Vector2(SlotW - 72, 24));
                if (x.StatText != null)
                {
                    var stat = Ui.Text(rt, "Stat", x.StatText, Tokens.TypeCaption, Tokens.TextSecondary);
                    Ui.Place(stat.rectTransform, Ui.BottomLeft, new Vector2(62, 8), new Vector2(SlotW - 72, 18));
                }
                int index = x.Index;
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (index == _slot) return;
                    _slot = index;
                    _selected = null;
                    Refresh();
                });
            }
        }

        void BuildGrid()
        {
            Pve.Clear(_grid);
            if (_vm.ListEmptyText != null)
            {
                var t = Ui.Text(_grid, "Empty", _vm.ListEmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                UxId.Tag(t.gameObject, _vm.Empty ? "gear.empty" : "gear.list.empty");
                if (_vm.GoPve != null)
                {
                    var go = Ui.Button(_grid, ButtonKind.Secondary, _vm.GoPve.LabelText, _vm.GoPve.UxId);
                    Ui.Size(go, 160, Tokens.TouchMin);
                    var a = _vm.GoPve;
                    go.Clicked += () => ActionBinder.Run(Ctx, a);
                }
                return;
            }
            RectTransform row = null;
            int n = 0;
            foreach (var g in _vm.Items)
            {
                if (n++ % PerRow == 0)
                {
                    row = Ui.Node("Row", _grid);
                    Ui.Row(row, Tokens.Space2);
                    Ui.Size(row, null, CardH);
                }
                var card = Ui.Image(row, "Gear_" + g.GearId, g.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(card, CardW, CardH);
                UxId.Tag(card.gameObject, "gear.list.card");
                var rt = card.rectTransform;
                Ui.Ring(rt, "Rarity", Tokens.Rarity(g.RarityId), Tokens.RadiusM, g.Selected ? 3 : 1);
                var name = Ui.Text(rt, "Name", g.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(6, -4), new Vector2(CardW - 12, 30));
                var lv = Ui.Text(rt, "Level", g.LevelText + " · " + g.RarityText, Tokens.TypeCaption, Tokens.Rarity(g.RarityId));
                lv.horizontalOverflow = HorizontalWrapMode.Wrap;
                lv.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(lv.rectTransform, Ui.TopLeft, new Vector2(6, -34), new Vector2(CardW - 12, 16));
                var stat = Ui.Text(rt, "Stat", g.StatText, Tokens.TypeCaption, Tokens.TextSecondary);
                stat.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(stat.rectTransform, Ui.TopLeft, new Vector2(6, -50), new Vector2(CardW - 12, 16));
                if (g.WornText != null)
                {
                    var w = Ui.Text(rt, "Worn", g.WornText, Tokens.TypeCaption, g.OnThis ? Tokens.SuccessText : Tokens.Warning);
                    w.verticalOverflow = VerticalWrapMode.Truncate;
                    UxId.Tag(w.gameObject, "gear.list.worn");
                    Ui.Place(w.rectTransform, Ui.BottomLeft, new Vector2(6, 4), new Vector2(CardW - 12, 16));
                }
                string id = g.GearId;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (id == _selected) return;
                    _selected = id;
                    Refresh();
                });
            }
        }

        void BuildCompare()
        {
            Pve.Clear(_compare);
            var table = Ui.Node("Columns", _compare);
            Ui.Size(table, null, 92);
            Column(table, 0f, 0.5f, _vm.Current);
            if (_vm.Chosen != null) Column(table, 0.5f, 1f, _vm.Chosen);
            if (_vm.DeltaText != null)
            {
                var color = _vm.DeltaSign > 0 ? Tokens.SuccessText : _vm.DeltaSign < 0 ? Tokens.DangerText : Tokens.TextPrimary;
                var delta = Ui.Text(_compare, "Delta", _vm.DeltaText, Tokens.TypeBody, color, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UxId.Tag(delta.gameObject, "gear.compare.delta");
            }
        }

        static void Column(RectTransform table, float from, float to, GearColumnVM c)
        {
            var col = Ui.Node("Col", table);
            col.anchorMin = new Vector2(from, 0);
            col.anchorMax = new Vector2(to, 1);
            col.offsetMin = Vector2.zero;
            col.offsetMax = new Vector2(-4, 0);
            var v = Ui.Column(col, 2);
            v.childForceExpandHeight = false;
            Ui.Text(col, "Head", c.HeadText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            if (c.EmptyText != null)
            {
                Ui.Text(col, "Empty", c.EmptyText, Tokens.TypeCaption, Tokens.TextTertiary);
                return;
            }
            Ui.Text(col, "Name", c.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Text(col, "Rarity", c.RarityText, Tokens.TypeCaption, Tokens.TextSecondary);
            Ui.Text(col, "Stat", c.StatText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
        }

        void OnPrimary()
        {
            if (_vm?.Primary == null) return;
            var a = _vm.Primary;
            if (_vm.MoveConfirmText == null || a.Endpoint != GearPresenter.EquipEndpoint)
            {
                ActionBinder.Run(Ctx, a);
                return;
            }
            // Món đang ở rồng khác: hỏi trước rồi mới gửi (S35 §4).
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "gear_move",
                Title = Loc.Get("ui.gear.move_title"),
                Body = _vm.MoveConfirmText,
                PrimaryLabel = Loc.Get("ui.gear.equip"),
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                OnPrimary = () => ActionBinder.Run(Ctx, a),
            });
        }

        /// <summary>Hộp cường hóa (W32): dựng lại từ kho sau mỗi biên nhận để cấp, giá, bảo hộ luôn đúng.</summary>
        void OpenEnhance()
        {
            if (_vm?.Enhance == null || !_vm.Enhance.Enabled) return;
            string gearId = _vm.SelectedGearId;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "gear_enhance",
                Width = 360,
                BuildBody = (body, c) =>
                {
                    var g = c.State.GearById(gearId);
                    var def = c.Rules.Gear.Get(g?.DefId);
                    if (def == null) return;
                    if (g.Enhance >= Domain.State.GearCatalog.MaxEnhance)
                    {
                        Ui.Text(body, "Max", Loc.Get("ui.gear.enh_max"), Tokens.TypeHeading, Tokens.SuccessText, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                        return;
                    }
                    var e = GearPresenter.EnhanceDialog(c.State, g, def, Loc.Current);
                    var title = Ui.Text(body, "Title", e.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(title.gameObject, "gear.enh.title");
                    Ui.Text(body, "Now", Loc.Get("ui.gear.enh_now") + ": " + e.BeforeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    Ui.Text(body, "Next", Loc.Get("ui.gear.enh_next") + ": " + e.AfterText + " ▲", Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, true);
                    Ui.Text(body, "Cost", Loc.Get("ui.gear.enh_cost") + ": " + e.GoldText + " · " + e.StoneText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                    Ui.Text(body, "After", e.BalanceText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                    var chance = Ui.Text(body, "Chance", e.ChanceText, Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    UxId.Tag(chance.gameObject, "gear.enh.chance");
                    if (e.PityText != null)
                    {
                        var pity = Ui.Text(body, "Pity", e.PityText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                        UxId.Tag(pity.gameObject, "gear.enh.pity");
                    }
                    Ui.Text(body, "Note", Loc.Get("ui.gear.enh_note"), Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    var b = Ui.Button(body, ButtonKind.Primary, e.Confirm.LabelText, e.Confirm.UxId, new Vector2(200, Tokens.TouchPrimary));
                    Ui.Size(b, null, Tokens.TouchPrimary);
                    ActionBinder.Apply(b, e.Confirm);
                    var a = e.Confirm;
                    b.Clicked += () => ActionBinder.Run(c, a);
                },
            });
        }
    }
}
