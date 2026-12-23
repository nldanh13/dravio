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
    /// Ba vùng cuộn độc lập: ô trang bị (ô khóa ghi cấp mở), túi lọc theo ô đang chọn, so sánh và hành động.
    /// Thẻ và chữ tăng chiều cao theo nội dung. Menu ⋯ (khảm ngọc, nâng độ hiếm P2; phân rã thiếu
    /// thao tác) chưa hiện. Deeplink: <c>gear?id=DRG_x</c>.
    /// </summary>
    public sealed class GearScreen : ViewBase
    {
        // Each pane scrolls independently; cards grow with localized text.
        const float SlotH = 80;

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
                var b = Ui.Button(_chrome.TopRight, ButtonKind.Flat, "", "gear.preset." + (i + 1), new Vector2(64, Tokens.TouchMin));
                Ui.Size(b, 64, Tokens.TouchMin);
                b.Clicked += () =>
                {
                    if (_vm == null || index == _vm.ActivePreset) return;
                    ActionBinder.Run(Ctx, _vm.Presets[index]);
                };
                _presets[i] = b;
            }

            var slotArea = Ui.Node("Slots", _chrome.Body);
            slotArea.anchorMin = Vector2.zero;
            slotArea.anchorMax = new Vector2(0.25f, 1);
            slotArea.offsetMin = Vector2.zero;
            slotArea.offsetMax = new Vector2(-Tokens.Space2, 0);
            _slots = Ui.ScrollV(slotArea, Tokens.Space2, out _);

            var mid = Ui.Node("Bag", _chrome.Body);
            mid.anchorMin = new Vector2(0.25f, 0);
            mid.anchorMax = new Vector2(0.63f, 1);
            mid.offsetMin = new Vector2(Tokens.Space1, 0);
            mid.offsetMax = new Vector2(-Tokens.Space2, 0);
            var bagContent = Ui.ScrollV(mid, Tokens.Space2, out _);
            _listTitle = Ui.Text(bagContent, "Title", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(_listTitle.gameObject, "gear.list");
            _grid = Ui.Node("Items", bagContent);
            Ui.Column(_grid, Tokens.Space2);

            var side = Ui.Panel(_chrome.Body, "Compare", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.63f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space1, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "gear.compare");
            // Nút đứng yên dưới khung, chỉ phần thông tin cuộn khi quá dài.
            var column = Ui.Stretch(Ui.Node("Body", srt), 12, 12, 12, 12);
            Ui.Column(column, Tokens.Space2);
            var sideArea = Ui.Node("List", column);
            Ui.Le(sideArea).flexibleHeight = 1;
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _compare = Ui.Node("Values", sideContent);
            Ui.Column(_compare, Tokens.Space2);

            var actions = Ui.Node("Actions", column);
            if (BottomCard.Beside) Ui.Row(actions, Tokens.Space2);
            else Ui.Column(actions, Tokens.Space2);
            _enhance = Ui.Button(actions, ButtonKind.Secondary, "", "gear.enhance");
            Ui.Size(_enhance, BottomCard.Beside ? 88 : (float?)null, Tokens.TouchMin, 1);
            _enhance.Clicked += OpenEnhance;
            _primary = Ui.Button(actions, ButtonKind.Primary, "", "gear.equip");
            Ui.Size(_primary, BottomCard.Beside ? 88 : (float?)null, Tokens.TouchPrimary, 1);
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
                var box = Ui.Image(_slots, "Slot_" + x.Slot, Ui.CellFill(x.Locked), Tokens.RadiusM, raycast: true);
                Ui.Size(box, null, SlotH);
                UxId.Tag(box.gameObject, "gear.slot." + x.Slot);
                var rt = box.rectTransform;
                var layout = Ui.Column(rt, Tokens.Space1);
                layout.padding = new RectOffset(10, 10, 8, 8);
                if (x.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                Ui.Text(rt, "Label", x.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                var row = Ui.Node("Item", rt);
                Ui.Row(row, Tokens.Space2, TextAnchor.UpperLeft);
                var icon = Ui.Image(row, "Icon", x.RarityId != null ? Tokens.Rarity(x.RarityId) : Tokens.BgPanelOpaque, 8);
                Ui.Size(icon, 44, 44);
                var info = Ui.Node("Info", row);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                if (x.Locked)
                {
                    Ui.Text(info, "Lock", x.LockText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                    continue;
                }
                Ui.Text(info, "Name", x.GearId != null ? x.NameText + " " + x.LevelText : x.NameText, Tokens.TypeBody,
                    x.GearId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                if (x.StatText != null)
                    Ui.Text(info, "Stat", x.StatText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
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
            foreach (var g in _vm.Items)
            {
                var card = Ui.Image(_grid, "Gear_" + g.GearId, Ui.CellFill(false), Tokens.RadiusM, raycast: true);
                Ui.Size(card, null, SlotH);
                UxId.Tag(card.gameObject, "gear.list.card");
                var rt = card.rectTransform;
                var layout = Ui.Column(rt, Tokens.Space1);
                layout.padding = new RectOffset(18, 8, 8, 8);
                // Độ hiếm là vạch màu bên trái (kèm chữ độ hiếm), không kẻ viền quanh ô; viền chỉ dành cho ô đang chọn.
                var rarity = Ui.Image(rt, "Rarity", Tokens.Rarity(g.RarityId), 2);
                Ui.Le(rarity).ignoreLayout = true;
                rarity.rectTransform.anchorMin = Vector2.zero;
                rarity.rectTransform.anchorMax = new Vector2(0, 1);
                rarity.rectTransform.offsetMin = new Vector2(8, 10);
                rarity.rectTransform.offsetMax = new Vector2(12, -10);
                if (g.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                Ui.Text(rt, "Name", g.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Ui.Text(rt, "Level", g.LevelText + " · " + g.RarityText, Tokens.TypeCaption, Tokens.Rarity(g.RarityId), TextAnchor.MiddleLeft, true);
                Ui.Text(rt, "Stat", g.StatText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                if (g.WornText != null)
                {
                    var worn = Ui.Text(rt, "Worn", g.WornText, Tokens.TypeCaption, g.OnThis ? Tokens.SuccessText : Tokens.Warning, TextAnchor.MiddleLeft, true);
                    UxId.Tag(worn.gameObject, "gear.list.worn");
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
            Column(_compare, _vm.Current);
            if (_vm.Chosen != null) Column(_compare, _vm.Chosen);
            if (_vm.DeltaText != null)
            {
                var color = _vm.DeltaSign > 0 ? Tokens.SuccessText : _vm.DeltaSign < 0 ? Tokens.DangerText : Tokens.TextPrimary;
                var delta = Ui.Text(_compare, "Delta", _vm.DeltaText, Tokens.TypeBody, color, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                UxId.Tag(delta.gameObject, "gear.compare.delta");
            }
        }

        static void Column(RectTransform parent, GearColumnVM c)
        {
            var col = Ui.Node("Col", parent);
            Ui.Column(col, Tokens.Space1);
            Ui.Text(col, "Head", c.HeadText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            if (c.EmptyText != null)
            {
                Ui.Text(col, "Empty", c.EmptyText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                return;
            }
            Ui.Text(col, "Name", c.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Text(col, "Rarity", c.RarityText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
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
                    var chance = Ui.Text(body, "Chance", e.ChanceText, Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                    UxId.Tag(chance.gameObject, "gear.enh.chance");
                    if (e.PityText != null)
                    {
                        var pity = Ui.Text(body, "Pity", e.PityText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                        UxId.Tag(pity.gameObject, "gear.enh.pity");
                    }
                    Ui.Text(body, "Note", Loc.Get("ui.gear.enh_note"), Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                },
                // Nút ghim dưới hộp: chữ dài cuộn ở trên, không đẩy nút ra khỏi mép.
                BuildFooter = (actions, c) =>
                {
                    var g = c.State.GearById(gearId);
                    var def = c.Rules.Gear.Get(g?.DefId);
                    if (def == null || g.Enhance >= Domain.State.GearCatalog.MaxEnhance) return;
                    var e = GearPresenter.EnhanceDialog(c.State, g, def, Loc.Current);
                    var b = Ui.Button(actions, ButtonKind.Primary, e.Confirm.LabelText, e.Confirm.UxId, new Vector2(200, Tokens.TouchPrimary));
                    ActionBinder.Apply(b, e.Confirm);
                    var a = e.Confirm;
                    b.Clicked += () => ActionBinder.Run(c, a);
                },
            });
        }
    }
}
