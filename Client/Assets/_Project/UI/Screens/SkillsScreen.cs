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
        const float SideW = 324, SlotW = 72, SlotH = 80, CardW = 88, CardH = 72;
        const int PerRow = 4;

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
            _books = Ui.Text(_chrome.TopRight, "Books", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            UxId.Tag(_books.gameObject, "skills.books");
            Ui.Size(_books, 120, 48);

            var left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, SideW + Tokens.Space3, 0, 0);
            var slotsLabel = Ui.Text(left, "SlotsLabel", Loc.Get("ui.skills.slots"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Place(slotsLabel.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(200, 20));
            _slots = Ui.Node("Slots", left);
            Ui.Place(_slots, Ui.TopLeft, new Vector2(0, -24), new Vector2(5 * SlotW + 4 * Tokens.Space2, SlotH));
            Ui.Row(_slots, Tokens.Space2);

            float knownTop = 24 + SlotH + Tokens.Space3;
            _known = Ui.Text(left, "Known", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(_known.gameObject, "skills.known");
            Ui.Place(_known.rectTransform, Ui.TopLeft, new Vector2(0, -knownTop), new Vector2(200, 20));
            var area = Ui.Node("Grid", left);
            Ui.Stretch(area, 0, 0, knownTop + 24, 0);
            _grid = Ui.ScrollV(area, Tokens.Space2, out _);

            var side = Ui.Panel(_chrome.Body, "Detail", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(SideW, 0);
            srt.anchoredPosition = Vector2.zero;
            UxId.Tag(side.gameObject, "skills.detail");
            var sideArea = Ui.Node("List", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _detail = Ui.ScrollV(sideArea, Tokens.Space1, out _);

            _equip = Ui.Button(srt, ButtonKind.Secondary, "", "skills.equip");
            Ui.Place((RectTransform)_equip.transform, Ui.BottomLeft, new Vector2(12, 12 + 8), new Vector2(104, Tokens.TouchMin));
            _equip.Clicked += () => ActionBinder.Run(Ctx, _vm?.Equip);
            _upgrade = Ui.Button(srt, ButtonKind.Primary, "", "skills.upgrade");
            Ui.Place((RectTransform)_upgrade.transform, Ui.BottomRight, new Vector2(-12, 12), new Vector2(SideW - 104 - 36, Tokens.TouchPrimary));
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
                Ui.Size(box, SlotW, SlotH);
                UxId.Tag(box.gameObject, "skills.slot." + x.Index);
                var rt = box.rectTransform;
                if (x.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                if (x.Locked)
                {
                    var t = Ui.Text(rt, "Lock", x.LockText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    Ui.Stretch(t.rectTransform, 4, 4, 4, 4);
                    continue;
                }
                if (x.SkillId == null)
                {
                    Ui.Ring(rt, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 1);
                    var t = Ui.Text(rt, "Empty", x.NameText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    Ui.Stretch(t.rectTransform, 4, 4, 4, 4);
                    continue;
                }
                var icon = Ui.Image(rt, "Icon", Tokens.Hex("#4F7C93"), 8);
                Ui.Place(icon.rectTransform, Ui.TopCenter, new Vector2(0, -6), new Vector2(32, 32));
                var name = Ui.Text(rt, "Name", x.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperCenter, true);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(name.rectTransform, Ui.TopCenter, new Vector2(0, -40), new Vector2(SlotW - 6, 24));
                var lv = Ui.Text(rt, "Level", x.LevelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Place(lv.rectTransform, Ui.BottomCenter, new Vector2(0, 2), new Vector2(SlotW - 6, 14));
                string id = x.SkillId;
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Select(id));
            }
        }

        void BuildGrid()
        {
            Pve.Clear(_grid);
            RectTransform row = null;
            int n = 0;
            foreach (var k in _vm.Known)
            {
                if (n++ % PerRow == 0) row = NewRow();
                var card = Ui.Image(row, "Skill_" + k.SkillId, k.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
                Ui.Size(card, CardW, CardH);
                UxId.Tag(card.gameObject, "skills.known.card");
                var rt = card.rectTransform;
                if (k.Selected) Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var name = Ui.Text(rt, "Name", k.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(6, -4), new Vector2(CardW - 12, 32));
                var info = Ui.Text(rt, "Info", k.LevelText + " · " + k.KindText, Tokens.TypeCaption, Tokens.TextSecondary);
                Ui.Place(info.rectTransform, Ui.BottomLeft, new Vector2(6, 18), new Vector2(CardW - 12, 14));
                if (k.Equipped)
                {
                    var eq = Ui.Text(rt, "Equipped", "✓", Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                    Ui.Place(eq.rectTransform, Ui.BottomLeft, new Vector2(6, 2), new Vector2(20, 14));
                }
                string id = k.SkillId;
                var btn = card.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Select(id));
            }
            if (n % PerRow == 0) row = NewRow();
            var learn = Ui.Button(row, ButtonKind.Flat, "+ " + _vm.LearnSlot.LabelText, "skills.learn_slot", new Vector2(CardW, CardH));
            Ui.Size(learn, CardW, CardH);
            ActionBinder.Apply(learn, _vm.LearnSlot);
            Ui.Ring((RectTransform)learn.transform, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 1);
            learn.Clicked += OpenLearn;
        }

        RectTransform NewRow()
        {
            var row = Ui.Node("Row", _grid);
            Ui.Row(row, Tokens.Space2);
            Ui.Size(row, null, CardH);
            return row;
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
            Ui.Row(chips, Tokens.Space2);
            Ui.Size(chips, null, 24);
            Chip(chips, d.LevelText, Tokens.BgRaised);
            Chip(chips, d.KindText, Tokens.Hex("#4F7C93"));
            Chip(chips, d.ContextText, Tokens.BgPanelOpaque);
            Ui.Text(_detail, "Desc", d.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);

            // Hiện tại → cấp kế: số tăng tô lục ▲.
            var table = Ui.Node("Compare", _detail);
            Ui.Size(table, null, d.CooldownNow != null ? 64 : 44);
            Column(table, 0f, 0.5f, Loc.Get("ui.skills.now"), d.EffectNow, d.CooldownNow, Tokens.TextPrimary);
            Column(table, 0.5f, 1f, d.NextLabel, d.EffectNext != null ? d.EffectNext + " ▲" : null, d.CooldownNext, Tokens.SuccessText);
            if (d.BooksText != null)
            {
                var books = Ui.Text(_detail, "Books", d.BooksText, Tokens.TypeCaption, Tokens.TextPrimary);
                UxId.Tag(books.gameObject, "skills.upgrade_info");
            }
            Ui.Text(_detail, "Source", d.SourceText, Tokens.TypeCaption, Tokens.TextTertiary);
        }

        static void Column(RectTransform table, float from, float to, string head, string effect, string cooldown, Color accent)
        {
            var col = Ui.Node("Col", table);
            col.anchorMin = new Vector2(from, 0);
            col.anchorMax = new Vector2(to, 1);
            col.offsetMin = col.offsetMax = Vector2.zero;
            var v = Ui.Column(col, 2);
            v.childForceExpandHeight = false;
            Ui.Text(col, "Head", head, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            if (effect != null) Ui.Text(col, "Effect", effect, Tokens.TypeCaption, accent, TextAnchor.MiddleLeft, true);
            if (cooldown != null) Ui.Text(col, "Cooldown", cooldown, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
        }

        static void Chip(RectTransform parent, string text, Color bg)
        {
            var c = Ui.Image(parent, "Chip", bg, 12);
            var t = Ui.Text(c.rectTransform, "Text", text, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            Ui.Stretch(t.rectTransform, 8, 8, 0, 0);
            var le = Ui.Le(c);
            le.preferredWidth = t.preferredWidth + 16;
            le.preferredHeight = 24;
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
                        var name = Ui.Text(rt, "Name", o.NameText + "  " + o.QtyText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                        Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(10, -4), new Vector2(240, 22));
                        var desc = Ui.Text(rt, "Desc", o.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                        desc.verticalOverflow = VerticalWrapMode.Truncate;
                        Ui.Place(desc.rectTransform, Ui.TopLeft, new Vector2(10, -26), new Vector2(250, 28));
                        var b = Ui.Button(rt, ButtonKind.Secondary, o.Learn.LabelText, "skills.learn.confirm", new Vector2(96, Tokens.TouchMin));
                        ActionBinder.Apply(b, o.Learn);
                        Ui.Place((RectTransform)b.transform, Ui.MiddleRight, new Vector2(-4, 0), new Vector2(96, Tokens.TouchMin));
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
