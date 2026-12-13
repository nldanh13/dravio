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
    /// Kỹ năng một rồng, mẫu K5 (S34, H04 §5, UX08 C5, wireframe W07/W31). Thanh trên: ‹ · "Kỹ năng · {rồng}" · "Sách: n" · ×.
    /// Trái: 5 ô trang bị (ô khóa ghi cấp mở), lưới đã học (tối đa 8) + ô "Học" viền đứt. Phải: thẻ chi tiết hiện tại → cấp kế;
    /// dưới: Trang bị/Tháo (48) và Nâng cấp (64). Không gợi ý kỹ năng, không tự trang bị. Deeplink: <c>skills?id=DRG_x</c>.
    /// </summary>
    public sealed class SkillsScreen : ViewBase
    {
        const float SlotH = 80, CardH = 72;

        ScreenChrome _chrome;
        Text _books, _known;
        RectTransform _slots, _grid, _detail;
        UiButton _equip, _upgrade;
        string _dragonId, _selected, _signature;
        SkillsScreenVM _vm;

        protected override void Build()
        {
            _dragonId = Link.Arg("id");
            _chrome = ScreenChrome.Build((RectTransform)transform, "skills", Ctx.Root);
            _books = Ui.Text(_chrome.TopRight, "Books", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_books.gameObject, "skills.books");
            Ui.Size(_books, 120, 48);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.52f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space2, out _);
            Ui.Text(leftContent, "SlotsLabel", Loc.Get("ui.skills.slots"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            _slots = Ui.Node("Slots", leftContent);
            Ui.Column(_slots, Tokens.Space2);
            _known = Ui.Text(leftContent, "Known", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(_known.gameObject, "skills.known");
            _grid = Ui.Node("Grid", leftContent);
            Ui.Column(_grid, Tokens.Space2);

            var side = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(0.52f, 0);
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(Tokens.Space2, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "skills.detail");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12);
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _detail = Ui.Node("Values", sideContent);
            Ui.Column(_detail, Tokens.Space1);

            _equip = Ui.Button(sideContent, ButtonKind.Secondary, "", "skills.equip");
            Ui.Size(_equip, null, Tokens.TouchMin);
            _equip.Clicked += () => ActionBinder.Run(Ctx, _vm?.Equip);
            _upgrade = Ui.Button(sideContent, ButtonKind.Primary, "", "skills.upgrade");
            Ui.Size(_upgrade, null, Tokens.TouchPrimary);
            _upgrade.Clicked += () => ActionBinder.Run(Ctx, _vm?.Upgrade);
        }

        public override void Refresh()
        {
            _vm = SkillsPresenter.Screen(Ctx.State, _dragonId, _selected, Loc.Current, Ctx.Rules);
            if (_vm == null)
            {
                Ctx.Root.Back();
                return;
            }
            _chrome.Title.text = _vm.TitleText;
            _books.text = _vm.BooksText;
            _known.text = _vm.KnownText;
            _selected = _vm.Detail?.SkillId;
            _equip.gameObject.SetActive(_vm.Equip != null);
            if (_vm.Equip != null) ActionBinder.Apply(_equip, _vm.Equip);
            _upgrade.gameObject.SetActive(_vm.Upgrade != null);
            if (_vm.Upgrade != null) ActionBinder.Apply(_upgrade, _vm.Upgrade);

            var sb = new StringBuilder(_vm.BooksText);
            foreach (var x in _vm.Slots) sb.Append('|').Append(x.SkillId).Append(x.LevelText).Append(x.Selected).Append(x.Locked);
            foreach (var x in _vm.Known) sb.Append('|').Append(x.SkillId).Append(x.LevelText).Append(x.Equipped).Append(x.Selected);
            sb.Append(_vm.LearnSlot.Enabled);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildSlots();
            BuildGrid();
            BuildDetail();
        }

        void Select(string id)
        {
            if (id == null || id == _selected) return;
            _selected = id;
            Refresh();
        }

        void BuildSlots()
        {
            Pve.Clear(_slots);
            foreach (var x in _vm.Slots)
            {
                var box = Ui.Image(_slots, "Slot" + x.Index, x.Locked ? Tokens.BgPanelOpaque : x.SkillId != null ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(box, null, SlotH);
                UxId.Tag(box.gameObject, "skills.slot." + x.Index);
                var rt = box.rectTransform;
                var layout = Ui.Column(rt, Tokens.Space1);
                layout.padding = new RectOffset(8, 8, 8, 8);
                if (x.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                if (x.Locked)
                {
                    Ui.Text(rt, "Lock", x.LockText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    continue;
                }
                if (x.SkillId == null)
                {
                    Ui.Ring(rt, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 1);
                    Ui.Text(rt, "Empty", x.NameText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    continue;
                }
                var row = Ui.Node("Item", rt);
                Ui.Row(row, Tokens.Space2, TextAnchor.UpperLeft);
                var icon = Ui.Image(row, "Icon", Tokens.Placeholder, 8);
                Ui.Size(icon, 32, 32);
                var info = Ui.Node("Info", row);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", x.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Text(info, "Level", x.LevelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                string id = x.SkillId;
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Select(id));
            }
        }

        void BuildGrid()
        {
            Pve.Clear(_grid);
            foreach (var k in _vm.Known)
            {
                var card = Ui.Image(_grid, "Skill_" + k.SkillId, k.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(card, null, CardH);
                UxId.Tag(card.gameObject, "skills.known.card");
                var rt = card.rectTransform;
                var layout = Ui.Column(rt, Tokens.Space1);
                layout.padding = new RectOffset(8, 8, 8, 8);
                if (k.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                Ui.Text(rt, "Name", k.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Ui.Text(rt, "Info", k.LevelText + " · " + k.KindText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                if (k.Equipped)
                    Ui.Text(rt, "Equipped", "✓", Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                string id = k.SkillId;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Select(id));
            }
            var learn = Ui.Button(_grid, ButtonKind.Flat, "+ " + _vm.LearnSlot.LabelText, "skills.learn_slot");
            Ui.Size(learn, null, Tokens.TouchPrimary);
            ActionBinder.Apply(learn, _vm.LearnSlot);
            Ui.Ring((RectTransform)learn.transform, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 1);
            learn.Clicked += OpenLearn;
        }

        void BuildDetail()
        {
            Pve.Clear(_detail);
            var d = _vm.Detail;
            if (d == null)
            {
                Ui.Text(_detail, "Hint", Loc.Get("ui.skills.pick"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                return;
            }
            var title = Ui.Text(_detail, "Title", d.NameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(title.gameObject, "skills.detail.title");
            var chips = Ui.Node("Chips", _detail);
            Ui.Column(chips, Tokens.Space1);
            Chip(chips, d.LevelText, Tokens.BgRaised);
            Chip(chips, d.KindText, Tokens.Placeholder);
            Chip(chips, d.ContextText, Tokens.BgPanelOpaque);
            Ui.Text(_detail, "Desc", d.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            // Hiện tại → cấp kế: số tăng tô lục ▲.
            var table = Ui.Node("Compare", _detail);
            Ui.Column(table, Tokens.Space2);
            Column(table, Loc.Get("ui.skills.now"), d.EffectNow, d.CooldownNow, Tokens.TextPrimary);
            Column(table, d.NextLabel, d.EffectNext != null ? d.EffectNext + " ▲" : null, d.CooldownNext, Tokens.SuccessText);
            if (d.BooksText != null)
            {
                var books = Ui.Text(_detail, "Books", d.BooksText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                UxId.Tag(books.gameObject, "skills.upgrade_info");
            }
            Ui.Text(_detail, "Source", d.SourceText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
        }

        static void Column(RectTransform table, string head, string effect, string cooldown, Color accent)
        {
            var col = Ui.Node("Col", table);
            Ui.Column(col, Tokens.Space1);
            Ui.Text(col, "Head", head, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            if (effect != null) Ui.Text(col, "Effect", effect, Tokens.TypeCaption, accent, TextAnchor.MiddleLeft, true);
            if (cooldown != null) Ui.Text(col, "Cooldown", cooldown, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
        }

        static void Chip(RectTransform parent, string text, Color bg)
        {
            var chip = Ui.Image(parent, "Chip", bg, 12);
            var layout = Ui.Column(chip.rectTransform, 0);
            layout.padding = new RectOffset(8, 8, 4, 4);
            Ui.Text(chip.rectTransform, "Text", text, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
        }

        /// <summary>Hộp học (W31): chọn cuộn trong túi; học tức thời 100%, không tự trang bị.</summary>
        void OpenLearn()
        {
            if (_vm == null || !_vm.LearnSlot.Enabled) return;
            var options = _vm.LearnOptions;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "skills_learn",
                Title = Loc.Get("ui.skills.learn_title"),
                Body = Loc.Get("ui.skills.learn_note"),
                Width = 400,
                BuildBody = (body, c) =>
                {
                    foreach (var o in options)
                    {
                        var row = Ui.Image(body, "Scroll_" + o.ItemId, Tokens.BgRaised, Tokens.RadiusM);
                        Ui.Size(row, null, 56);
                        UxId.Tag(row.gameObject, "skills.learn.option");
                        var rt = row.rectTransform;
                        var layout = Ui.Column(rt, Tokens.Space1);
                        layout.padding = new RectOffset(10, 10, 8, 8);
                        Ui.Text(rt, "Name", o.NameText + "  " + o.QtyText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                        Ui.Text(rt, "Desc", o.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                        var b = Ui.Button(rt, ButtonKind.Secondary, o.Learn.LabelText, "skills.learn.confirm");
                        Ui.Size(b, null, Tokens.TouchMin);
                        ActionBinder.Apply(b, o.Learn);
                        var a = o.Learn;
                        b.Clicked += () =>
                        {
                            c.Root.CloseDialog();
                            ActionBinder.Run(c, a);
                        };
                    }
                },
            });
        }
    }
}
