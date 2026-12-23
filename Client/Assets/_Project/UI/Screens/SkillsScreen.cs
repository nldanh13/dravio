using System.Text;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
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
    /// Trái: học, 5 ô trang bị (ô khóa ghi cấp mở), lưới đã học (tối đa 8). Phải: thẻ chi tiết hiện tại → cấp kế;
    /// dưới: Trang bị/Tháo (48) và Nâng cấp (64). Không gợi ý kỹ năng, không tự trang bị. Deeplink: <c>skills?id=DRG_x</c>.
    /// </summary>
    public sealed class SkillsScreen : ViewBase
    {
        const float CardH = 64;

        ScreenChrome _chrome;
        Text _books, _known;
        RectTransform _slots, _grid, _detail, _upgradeHost;
        UiButton _equip, _learn, _move;
        string _dragonId, _selected, _signature;
        long _epoch;
        SkillsScreenVM _vm;
        DeepLink _returnToPrep;

        public override bool OnBack()
        {
            if (_returnToPrep == null || Ctx.GameState != null) return false;
            Ctx.Root.Open(_returnToPrep);
            return true;
        }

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
            _returnToPrep = Ctx.GameState == null ? PveSquadDraft.TrainingReturn(Link, Ctx.Rules) : null;
            if (_returnToPrep != null)
            {
                var back = Ui.Button(leftContent, ButtonKind.Secondary, Loc.Get("ui.skills.to_prep"), "skills.prep");
                Ui.Size(back, null, Tokens.TouchMin);
                back.Clicked += () =>
                {
                    if (isActiveAndEnabled && back.gameObject.activeInHierarchy && Ctx.GameState == null)
                        OnBack();
                };
            }
            else if (Link.Arg("from") == "growth")
            {
                var back = Ui.Button(leftContent, ButtonKind.Secondary, Loc.Get("ui.skills.to_growth"), "skills.growth");
                Ui.Size(back, null, Tokens.TouchMin);
                back.Clicked += () =>
                {
                    if (isActiveAndEnabled && Ctx.State.Dragon(_dragonId) != null)
                        Ctx.Root.Open(DeepLink.Destination("dragon_growth", _dragonId));
                };
            }
            _learn = Ui.Button(leftContent, ButtonKind.Secondary, "", "skills.learn_slot");
            Ui.Size(_learn, null, Tokens.TouchMin);
            _learn.Clicked += OpenLearn;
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
            // Nút đứng yên dưới khung, chỉ phần thông tin cuộn khi quá dài.
            var column = Ui.Stretch(Ui.Node("Body", srt), 12, 12, 12, 12);
            Ui.Column(column, Tokens.Space2);
            var sideArea = Ui.Node("List", column);
            Ui.Le(sideArea).flexibleHeight = 1;
            var sideContent = Ui.ScrollV(sideArea, Tokens.Space2, out _);
            _detail = Ui.Node("Values", sideContent);
            Ui.Column(_detail, Tokens.Space1);

            var actions = Ui.Node("Actions", column);
            if (BottomCard.Beside) Ui.Row(actions, Tokens.Space2);
            else Ui.Column(actions, Tokens.Space2);
            _equip = Ui.Button(actions, ButtonKind.Secondary, "", "skills.equip");
            Ui.Size(_equip, BottomCard.Beside ? 88 : (float?)null, Tokens.TouchMin, 1);
            _equip.Clicked += () => ReviewSlots(_vm, _epoch, _vm?.Equip);
            _move = Ui.Button(actions, ButtonKind.Secondary, Loc.Get("ui.skills.change_slot"), "skills.change_slot");
            Ui.Size(_move, BottomCard.Beside ? 88 : (float?)null, Tokens.TouchMin, 1);
            _move.Clicked += OpenSlots;
            // Nút Nâng cấp ghim dưới khung cùng Trang bị/Đổi ô, không nằm cuối vùng cuộn.
            _upgradeHost = Ui.Node("Upgrade", column);
            Ui.Column(_upgradeHost, Tokens.Space1);
        }

        public override void Refresh()
        {
            _epoch = Ctx.State.SessionEpoch;
            _vm = SkillsPresenter.Screen(Ctx.State, _dragonId, _selected, Loc.Current, Ctx.Rules, Ctx.Now);
            if (_vm == null)
            {
                if (_returnToPrep == null) { Ctx.Root.Back(); return; }
                // Ownership may change after a server refresh. Keep the return
                // route visible, retire stale mutation controls, and do not
                // navigate while UiRoot is iterating its refresh listeners.
                if (_signature == "missing-pve-member") return;
                _signature = "missing-pve-member";
                _chrome.Title.text = Loc.Get("ui.toast.focus_missing");
                _books.text = _known.text = "";
                _learn.SetEnabled(false, Loc.Get("ui.toast.focus_missing"));
                _equip.gameObject.SetActive(false);
                _move.gameObject.SetActive(false);
                Pve.Clear(_slots);
                Pve.Clear(_grid);
                Pve.Clear(_detail);
                Pve.Clear(_upgradeHost);
                return;
            }
            _chrome.Title.text = _vm.TitleText;
            _books.text = _vm.BooksText;
            _known.text = _vm.KnownText;
            _selected = _vm.Detail?.SkillId;
            ActionBinder.Apply(_learn, _vm.LearnSlot);
            _move.gameObject.SetActive(_selected != null);
            if (_selected != null)
            {
                var move = MoveTo(_vm.Slots[0].Selected ? 2 : 1);
                _move.SetEnabled(move?.Enabled == true, move?.DisabledReasonText ?? Loc.Get("ui.skills.pick"));
                _move.SetPending(move?.Pending == true);
            }
            _equip.gameObject.SetActive(_vm.Equip != null);
            if (_vm.Equip != null) ActionBinder.Apply(_equip, _vm.Equip);
            var sb = new StringBuilder(_vm.BooksText).Append('|').Append(_epoch).Append('|').Append(_vm.TitleText);
            sb.Append('|').Append(_vm.Upgrade?.Pending).Append(_vm.Upgrade?.Enabled)
                .Append(_vm.Upgrade?.DisabledReasonText).Append(_vm.Upgrade?.Payload);
            foreach (var x in _vm.Slots) sb.Append('|').Append(x.SkillId).Append(x.LevelText).Append(x.Selected).Append(x.Locked);
            foreach (var x in _vm.Known) sb.Append('|').Append(x.SkillId).Append(x.LevelText).Append(x.Equipped).Append(x.Selected);
            sb.Append(_vm.LearnSlot.Enabled).Append(_vm.Detail?.SkillId);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildSlots();
            BuildGrid();
            BuildDetail();
            BuildUpgrade(_vm, _epoch);
        }

        void BuildUpgrade(SkillsScreenVM shown, long epoch)
        {
            // S34 §5: the inline preview and the 100% upgrade button are one
            // quote. Retire them together if the price changes under a pointer.
            Pve.Clear(_upgradeHost);
            _upgradeHost.gameObject.SetActive(shown.Upgrade != null);
            if (shown.Upgrade == null) return;
            var button = Ui.Button(_upgradeHost, ButtonKind.Primary, "", "skills.upgrade");
            Ui.Size(button, null, Tokens.TouchPrimary);
            ActionBinder.Apply(button, shown.Upgrade);
            button.Clicked += () =>
            {
                if (button != null && button.gameObject.activeInHierarchy) Submit(shown, epoch, shown.Upgrade);
            };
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
            RectTransform locked = null;
            foreach (var x in _vm.Slots)
            {
                if (x.Locked && locked == null)
                {
                    locked = Ui.Node("Locked", _slots);
                    Ui.WrapRow(locked, Tokens.Space2);
                }
                var box = Ui.Image(x.Locked ? locked : _slots, "Slot" + x.Index, Ui.CellFill(x.Locked || x.SkillId == null), Tokens.RadiusM, raycast: !x.Locked);
                if (x.Locked) Ui.Size(box, 90, Tokens.TouchMin);
                else Ui.Size(box, null, Tokens.TouchMin);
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
                    Ui.Text(rt, "Empty", x.Index + "  ·  " + x.NameText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                    continue;
                }
                var row = Ui.Node("Item", rt);
                Ui.Row(row, Tokens.Space2, TextAnchor.UpperLeft);
                var icon = Ui.Image(row, "SlotNumber", Tokens.BgPanelOpaque, 12);
                var number = Ui.Text(icon.transform, "Number", x.Index.ToString(), Tokens.TypeBody,
                    Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(number.rectTransform);
                float side = Mathf.Max(32, number.preferredHeight + 4);
                Ui.Size(icon, side, side);
                var info = Ui.Node("Info", row);
                Ui.Size(info, 0, null, 1);
                Ui.Column(info, Tokens.Space1);
                Ui.Text(info, "Name", x.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Text(info, "Level", x.LevelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                string id = x.SkillId;
                var btn = box.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { if (btn != null && btn.gameObject.activeInHierarchy) Select(id); });
            }
        }

        void BuildGrid()
        {
            Pve.Clear(_grid);
            foreach (var k in _vm.Known)
            {
                var card = Ui.Image(_grid, "Skill_" + k.SkillId, Ui.CellFill(false), Tokens.RadiusM, raycast: true);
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
                btn.onClick.AddListener(() => { if (btn != null && btn.gameObject.activeInHierarchy) Select(id); });
            }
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
            Ui.WrapRow(chips, Tokens.Space1);
            Chip(chips, d.LevelText, Tokens.BgRaised);
            Chip(chips, d.KindText, Tokens.BgPanelOpaque);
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
                var progress = Ui.Bar(_detail, "BooksProgress", Tokens.BrandPrimary, 7);
                Ui.Size(progress, null, 7);
                int level = Ctx.State.Dragon(_dragonId).Skills.Find(k => k.Id == d.SkillId).Level;
                progress.Set(Mathf.Clamp01((float)SkillsPresenter.Books(Ctx.State) / SkillCatalog.BooksForLevel[level + 1]));
                UxId.Tag(progress.gameObject, "skills.books_progress");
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

        bool Current(SkillsScreenVM shown, long epoch, ActionVM action, int destination = 0)
        {
            if (this == null || !isActiveAndEnabled || action == null || Ctx.GameState != null) return false;
            if (action.TargetId == _dragonId && _selected == shown?.Detail?.SkillId &&
                SkillsPresenter.Current(Ctx.State, epoch, shown, action, Loc.Current, Ctx.Rules, Ctx.Now, destination))
                return true;
            Refresh();
            Ctx.Root.Toast(Loc.Get("ui.skills.review_changed"), ToastKind.Info);
            return false;
        }

        void Submit(SkillsScreenVM shown, long epoch, ActionVM action, int destination = 0, string learned = null)
        {
            if (!Current(shown, epoch, action, destination)) return;
            ActionBinder.Run(Ctx, action, _ =>
            {
                // Show the new skill only after acceptance; leave slot choice to the player.
                if (learned != null && this != null && isActiveAndEnabled) Select(learned);
            });
        }

        ActionVM MoveTo(int index) =>
            SkillsPresenter.Move(Ctx.State, _dragonId, _selected, index, Loc.Current, Ctx.Now);

        void OpenSlots()
        {
            var shown = _vm;
            if (shown?.Detail == null || !isActiveAndEnabled || !_move.Interactable) return;
            long epoch = _epoch;
            var choices = shown.Slots.ConvertAll(slot => slot.Locked ? null : MoveTo(slot.Index));
            var dialog = new DialogSpec { Id = "skills_slots", Title = Loc.Get("ui.skills.change_slot"),
                Body = shown.Detail.NameText, Width = 400 };
            dialog.BuildBody = (body, c) =>
            {
                foreach (var slot in shown.Slots)
                {
                    var action = choices[slot.Index - 1];
                    if (action == null) continue;
                    var button = Ui.Button(body, ButtonKind.Secondary, action.LabelText + "  ·  " + slot.NameText,
                        action.UxId);
                    Ui.Size(button, null, Tokens.TouchMin);
                    button.Clicked += () =>
                    {
                        if (button != null && button.gameObject.activeInHierarchy && c.Root.CloseDialog(dialog))
                            ReviewSlots(shown, epoch, action, slot.Index);
                    };
                }
            };
            Ctx.Root.ShowDialog(dialog);
        }

        void ReviewSlots(SkillsScreenVM shown, long epoch, ActionVM action, int destination = 0)
        {
            if (!Current(shown, epoch, action, destination)) return;
            var slots = SkillsPresenter.ProposedSlots(Ctx.State.Dragon(_dragonId), _selected, destination);
            if (slots == null) return;
            var lines = new StringBuilder(shown.TitleText);
            for (int i = 0; i < slots.Length; i++)
            {
                string title = Loc.Format("ui.skills.slot_number", ("n", (i + 1).ToString()));
                var skill = Ctx.Rules.Skills.Get(slots[i]);
                lines.Append('\n').Append(title).Append("  ·  ").Append(
                    skill?.Name.Get(Loc.Current) ?? Loc.Get("ui.skills.slot_empty"));
            }
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "skills_review", Title = Loc.Get("ui.skills.confirm_slots"), Body = lines.ToString(),
                PrimaryLabel = Loc.Get("ui.btn.confirm"), SecondaryLabel = Loc.Get("ui.btn.cancel"), Width = 400,
                OnPrimary = () => Submit(shown, epoch, action, destination),
            });
        }

        void ReviewScroll(SkillsScreenVM shown, long epoch, LearnOptionVM option)
        {
            if (!Current(shown, epoch, option.Learn)) return;
            var skill = Ctx.Rules.Skills.ByScroll(option.ItemId);
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "skills_review", Title = Loc.Get("ui.skills.learn_title"),
                Body = string.Join("\n", shown.TitleText, Loc.Format("ui.skills.use_scroll", ("name", option.NameText)),
                    option.DescText, SkillsPresenter.Effect(skill, 1, Loc.Current), Loc.Get("ui.skills.learn_note")),
                PrimaryLabel = Loc.Get("ui.btn.confirm"), SecondaryLabel = Loc.Get("ui.btn.cancel"), Width = 400,
                OnPrimary = () => Submit(shown, epoch, option.Learn, learned: skill.Id),
            });
        }

        /// <summary>Hộp học (W31): chọn cuộn trong túi; học tức thời 100%, không tự trang bị.</summary>
        void OpenLearn()
        {
            if (_vm == null || !_learn.Interactable || !isActiveAndEnabled) return;
            var shown = _vm;
            long epoch = _epoch;
            DialogSpec dialog = null;
            dialog = new DialogSpec
            {
                Id = "skills_learn",
                Title = Loc.Get("ui.skills.learn_title"),
                Body = Loc.Get("ui.skills.learn_note"),
                Width = 400,
                BuildBody = (body, c) =>
                {
                    foreach (var o in shown.LearnOptions)
                    {
                        var row = Ui.Image(body, "Scroll_" + o.ItemId, Tokens.BgRaised, Tokens.RadiusM);
                        Ui.Size(row, null, 56);
                        UxId.Tag(row.gameObject, "skills.learn.option");
                        var rt = row.rectTransform;
                        var layout = Ui.Column(rt, Tokens.Space1);
                        layout.padding = new RectOffset(10, 10, 8, 8);
                        Ui.Text(rt, "Name", o.NameText + "  " + o.QtyText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                        Ui.Text(rt, "Desc", o.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                        var b = Ui.Button(rt, ButtonKind.Secondary, o.Learn.LabelText, o.Learn.UxId);
                        Ui.Size(b, null, Tokens.TouchMin);
                        ActionBinder.Apply(b, o.Learn);
                        b.Clicked += () =>
                        {
                            if (b != null && b.gameObject.activeInHierarchy && c.Root.CloseDialog(dialog))
                                ReviewScroll(shown, epoch, o);
                        };
                    }
                },
            };
            Ctx.Root.ShowDialog(dialog);
        }
    }
}
