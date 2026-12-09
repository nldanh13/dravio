using System;
using System.Text;
using System.Collections.Generic;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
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
    /// Ấp trứng, mẫu K5 (S36, H04 §7, UX09 §2, wireframe W09). Thanh trên: ‹ · "Ấp trứng" · Sở hữu · Hoạt động · Kho trứng · ×.
    /// Trái trên: ô ấp 144 × 96 (P1 có 1 ô). Trái dưới: kho trứng (ô 64) + nút sắp xếp. Phải: thẻ trứng đang chọn 280 dp
    /// và nút chính Ấp (64). Nhận rồng mở hộp rồng nở (S39, L4). Deeplink: <c>hatch</c>.
    /// </summary>
    public sealed class HatchScreen : ViewBase
    {
        const float CardW = 280, SlotW = 144, SlotH = 96, EggW = 64, EggH = 80;
        const int EggsPerRow = 6;

        ScreenChrome _chrome;
        Text _caps, _storage;
        RectTransform _slots, _eggs, _card;
        UiButton _sort, _start;
        string _selected, _sortId = HatchPresenter.Sorts[0];
        string _slotsSignature, _eggsSignature, _detailSignature;
        readonly List<(Text time, ProgressBar bar, UiButton claim)> _slotBindings =
            new List<(Text, ProgressBar, UiButton)>();
        readonly Dictionary<string, (Image cell, Image ring)> _eggBindings =
            new Dictionary<string, (Image, Image)>();
        HatchScreenVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "hatch", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.hatch.title");
            _caps = Ui.Text(_chrome.TopRight, "Caps", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            UxId.Tag(_caps.gameObject, "hatch.caps");
            Ui.Size(_caps, 360, 48);

            var left = Ui.Node("Left", _chrome.Body);
            Ui.Stretch(left, 0, CardW + Tokens.Space3, 0, 0);

            var slotsLabel = Ui.Text(left, "SlotsLabel", Loc.Get("ui.hatch.slots"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Place(slotsLabel.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(200, 20));
            _slots = Ui.Node("Slots", left);
            Ui.Place(_slots, Ui.TopLeft, new Vector2(0, -24), new Vector2(3 * SlotW + 2 * Tokens.Space2, SlotH));
            Ui.Row(_slots, Tokens.Space2);

            float storageTop = 24 + SlotH + Tokens.Space3;
            _storage = Ui.Text(left, "Storage", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(_storage.gameObject, "hatch.storage");
            Ui.Place(_storage.rectTransform, Ui.TopLeft, new Vector2(0, -storageTop), new Vector2(200, Tokens.TouchMin));
            _sort = Ui.Button(left, ButtonKind.Secondary, "", "hatch.sort");
            Ui.Place((RectTransform)_sort.transform, Ui.TopRight, new Vector2(0, -storageTop), new Vector2(168, Tokens.TouchMin));
            _sort.Clicked += () =>
            {
                int i = Array.IndexOf(HatchPresenter.Sorts, _sortId);
                _sortId = HatchPresenter.Sorts[(i + 1) % HatchPresenter.Sorts.Length];
                Refresh();
            };

            var area = Ui.Node("Eggs", left);
            Ui.Stretch(area, 0, 0, storageTop + Tokens.TouchMin + Tokens.Space2, 0);
            _eggs = Ui.ScrollV(area, Tokens.Space2, out _);
            UxId.Tag(area.gameObject, "hatch.eggs");

            var card = Ui.Panel(_chrome.Body, "Card", Tokens.RadiusL);
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(1, 0);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(1, 0.5f);
            crt.sizeDelta = new Vector2(CardW, 0);
            crt.anchoredPosition = Vector2.zero;
            UxId.Tag(card.gameObject, "hatch.preview");
            var cardArea = Ui.Node("List", crt);
            Ui.Stretch(cardArea, 12, 12, 12, 12 + Tokens.TouchPrimary + Tokens.Space2);
            _card = Ui.ScrollV(cardArea, Tokens.Space2, out _);

            _start = Ui.Button(crt, ButtonKind.Primary, "", "hatch.start");
            Ui.Place((RectTransform)_start.transform, Ui.BottomCenter, new Vector2(0, 12), new Vector2(CardW - 24, Tokens.TouchPrimary));
            _start.Clicked += () => ActionBinder.Run(Ctx, _vm?.Start);
        }

        public override void Refresh()
        {
            _vm = HatchPresenter.Screen(Ctx.State, _selected, _sortId, Ctx.Now, Loc.Current, Ctx.Rules);
            _caps.text = _vm.CapsText;
            _storage.text = _vm.StorageText;
            _sort.SetLabel(_vm.SortText);
            ActionBinder.Apply(_start, _vm.Start);
            _selected = _vm.Detail?.EggId;

            // Countdown, pending state and selection are bindings, not reasons to destroy the whole screen.
            var slots = new StringBuilder();
            foreach (var s in _vm.Slots)
                slots.Append(s.JobId).Append('|').Append(s.State).Append('|').Append(s.EggText).Append('|').Append(s.ElementId).Append(';');
            string sig = slots.ToString();
            if (_slotsSignature != sig) { _slotsSignature = sig; BuildSlots(); }
            for (int i = 0; i < _slotBindings.Count; i++)
            {
                var b = _slotBindings[i];
                var s = _vm.Slots[i];
                if (b.time != null) b.time.text = s.TimeText;
                if (b.bar != null) b.bar.Set(s.Progress01);
                if (b.claim != null) ActionBinder.Apply(b.claim, s.Claim);
            }

            var eggs = new StringBuilder(_vm.SortText).Append('|').Append(_vm.EmptyText);
            foreach (var e in _vm.Eggs)
                eggs.Append(e.EggId).Append('|').Append(e.SpeciesText).Append('|').Append(e.ElementId)
                    .Append('|').Append(e.RarityId).Append('|').Append(e.TimeText).Append(';');
            sig = eggs.ToString();
            if (_eggsSignature != sig) { _eggsSignature = sig; BuildEggs(); }
            foreach (var e in _vm.Eggs)
                if (_eggBindings.TryGetValue(e.EggId, out var b))
                {
                    b.cell.color = e.Selected ? Tokens.BgRaised : Tokens.BgPanel;
                    b.ring.enabled = e.Selected || DisplaySettings.HighContrast;
                    b.ring.color = e.Selected ? Tokens.BrandPrimary : Tokens.TextSecondary;
                }

            var d = _vm.Detail;
            sig = string.Join("|", d?.EggId, d?.TitleText, d?.RarityId, d?.RarityText, d?.ElementId, d?.ElementText,
                d?.SizeText, d?.FamilyText, d?.TimeText, d?.SourceText, _vm.CapFullText, _vm.ActiveFullText);
            if (_detailSignature != sig) { _detailSignature = sig; BuildCard(); }
        }

        void BuildSlots()
        {
            Pve.Clear(_slots);
            _slotBindings.Clear();
            for (int i = 0; i < _vm.Slots.Count; i++)
            {
                var vm = _vm.Slots[i];
                var box = Ui.Image(_slots, "Slot" + i, vm.State == HatchSlotState.Empty ? Tokens.BgPanel : Tokens.BgRaised, Tokens.RadiusM);
                Ui.Size(box, SlotW, SlotH);
                UxId.Tag(box.gameObject, "hatch.slot." + (i + 1));
                var rt = box.rectTransform;
                if (vm.State == HatchSlotState.Empty)
                {
                    Ui.Ring(rt, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 2);
                    var t = Ui.Text(rt, "Empty", vm.EggText, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter);
                    Ui.Stretch(t.rectTransform);
                    _slotBindings.Add((null, null, null));
                    continue;
                }
                var egg = EggArt(rt, "Egg", vm.ElementId);
                Ui.Place(egg.rectTransform, Ui.TopLeft, new Vector2(10, -10), new Vector2(28, 36));
                var name = Ui.Text(rt, "Name", vm.EggText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(44, -8), new Vector2(SlotW - 50, 34));
                if (vm.Claim != null)
                {
                    var claim = Ui.Button(rt, ButtonKind.Primary, vm.Claim.LabelText, "hatch.claim", new Vector2(SlotW - 16, Tokens.TouchMin));
                    ActionBinder.Apply(claim, vm.Claim);
                    Ui.Place((RectTransform)claim.transform, Ui.BottomCenter, new Vector2(0, 6), new Vector2(SlotW - 16, Tokens.TouchMin));
                    int slotIndex = i;
                    claim.Clicked += () =>
                    {
                        if (_vm != null && slotIndex < _vm.Slots.Count)
                            Claim(_vm.Slots[slotIndex].Claim);
                    };
                    _slotBindings.Add((null, null, claim));
                }
                else
                {
                    var time = Ui.Text(rt, "Time", vm.TimeText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                    Ui.Place(time.rectTransform, Ui.BottomCenter, new Vector2(0, 22), new Vector2(SlotW - 16, 20));
                    var bar = Ui.Bar(rt, "Progress", Tokens.BrandPrimary, 8);
                    Ui.Place((RectTransform)bar.transform, Ui.BottomCenter, new Vector2(0, 10), new Vector2(SlotW - 20, 8));
                    bar.Set(vm.Progress01);
                    _slotBindings.Add((time, bar, null));
                }
            }
        }

        // Procedural placeholder only; unknown crossbreed eggs stay neutral.
        static Image EggArt(Transform parent, string name, string element)
        {
            var image = Ui.Image(parent, name, element != null ? Tokens.Element(element) : Tokens.TextTertiary);
            image.sprite = SpriteFactory.Circle();
            image.type = Image.Type.Simple;
            var gleam = Ui.Image(image.rectTransform, "Gleam", new Color(1, 1, 1, 0.22f));
            gleam.sprite = SpriteFactory.Circle();
            gleam.type = Image.Type.Simple;
            gleam.rectTransform.anchorMin = new Vector2(0.19f, 0.53f);
            gleam.rectTransform.anchorMax = new Vector2(0.42f, 0.83f);
            gleam.rectTransform.offsetMin = gleam.rectTransform.offsetMax = Vector2.zero;
            if (element == null)
            {
                var q = Ui.Text(image.rectTransform, "Unknown", "?", Tokens.TypeHeading, Tokens.TextOnBrand, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(q.rectTransform);
            }
            return image;
        }

        void BuildEggs()
        {
            Pve.Clear(_eggs);
            _eggBindings.Clear();
            if (_vm.EmptyText != null)
            {
                var t = Ui.Text(_eggs, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(t.gameObject, "hatch.empty");
                var go = Ui.Button(_eggs, ButtonKind.Secondary, _vm.EmptyGo.LabelText, _vm.EmptyGo.UxId);
                Ui.Size(go, 160, Tokens.TouchMin);
                var a = _vm.EmptyGo;
                go.Clicked += () => ActionBinder.Run(Ctx, a);
                return;
            }
            RectTransform row = null;
            for (int i = 0; i < _vm.Eggs.Count; i++)
            {
                if (i % EggsPerRow == 0)
                {
                    row = Ui.Node("Row", _eggs);
                    Ui.Row(row, Tokens.Space2);
                    Ui.Size(row, null, EggH);
                }
                AddEgg(row, _vm.Eggs[i]);
            }
        }

        void AddEgg(RectTransform row, EggCardVM e)
        {
            var cell = Ui.Image(row, "Egg_" + e.EggId, e.Selected ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM, raycast: true);
            Ui.Size(cell, EggW, EggH);
            UxId.Tag(cell.gameObject, "hatch.egg");
            var rt = cell.rectTransform;
            var ring = Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            _eggBindings[e.EggId] = (cell, ring);
            var egg = EggArt(rt, "Shape", e.ElementId);
            Ui.Place(egg.rectTransform, Ui.TopCenter, new Vector2(0, -6), new Vector2(32, 40));
            var rarity = Ui.Image(egg.rectTransform, "Rarity", Tokens.Rarity(e.RarityId), 3);
            Ui.Place(rarity.rectTransform, Ui.BottomCenter, new Vector2(0, -2), new Vector2(24, 6));
            var name = Ui.Text(rt, "Name", e.SpeciesText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            Ui.Place(name.rectTransform, Ui.BottomCenter, new Vector2(0, 16), new Vector2(EggW - 4, 16));
            var time = Ui.Text(rt, "Time", e.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Ui.Place(time.rectTransform, Ui.BottomCenter, new Vector2(0, 2), new Vector2(EggW - 4, 14));

            string id = e.EggId;
            var btn = cell.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (_selected == id) return;
                _selected = id;
                Refresh();
            });
        }

        void BuildCard()
        {
            Pve.Clear(_card);
            var d = _vm.Detail;
            if (d != null)
            {
                var header = Ui.Node("EggHeader", _card);
                Ui.Row(header, Tokens.Space3);
                Ui.Size(header, null, Mathf.Max(64, 48 * DisplaySettings.TextScale));
                var art = EggArt(header, "EggArt", d.ElementId);
                Ui.Size(art, 44, 56);
                var title = Ui.Text(header, "Title", d.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Size(title, null, Mathf.Max(64, 48 * DisplaySettings.TextScale), 1);
                UxId.Tag(title.gameObject, "hatch.preview.title");
                var chips = Ui.Node("Chips", _card);
                Ui.Row(chips, Tokens.Space2);
                Ui.Size(chips, null, 24);
                RarityChip(chips, d.RarityId, d.RarityText);
                if (d.ElementId != null) Ui.ElementChip(chips, d.ElementId, d.ElementText);
                foreach (var line in new[] { d.SizeText, d.FamilyText, d.TimeText, d.SourceText })
                    if (line != null) Ui.Text(_card, "Line", line, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            }
            if (_vm.CapFullText != null)
            {
                var t = Ui.Text(_card, "CapFull", _vm.CapFullText, Tokens.TypeCaption, Tokens.Warning, TextAnchor.UpperLeft, true);
                UxId.Tag(t.gameObject, "hatch.cap_full");
            }
            if (_vm.ActiveFullText != null)
                Ui.Text(_card, "ActiveFull", _vm.ActiveFullText, Tokens.TypeCaption, Tokens.Info, TextAnchor.UpperLeft, true);
        }

        internal static void RarityChip(RectTransform parent, string rarityId, string text)
        {
            // Độ hiếm bằng chữ, viền màu (không chỉ dựa vào màu).
            var bg = Ui.Image(parent, "Rarity", Tokens.BgPanelOpaque, 12);
            Ui.Ring(bg.rectTransform, "Outline", Tokens.Rarity(rarityId), 12, 2);
            var t = Ui.Text(bg.rectTransform, "Text", text, Tokens.TypeCaption, Tokens.Rarity(rarityId), TextAnchor.MiddleCenter, false, FontStyle.Bold);
            Ui.Stretch(t.rectTransform, 8, 8, 0, 0);
            var le = Ui.Le(bg);
            le.preferredWidth = t.preferredWidth + 16;
            le.preferredHeight = 24;
            bg.rectTransform.sizeDelta = new Vector2(le.preferredWidth, 24);
        }

        void Claim(ActionVM a)
        {
            if (a == null || !a.Enabled || a.Pending) return;
            Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
            {
                if (!r.Accepted || r.NewDragon == null) return;
                ShowReveal(Ctx, r);
            }, a.Payload);
        }

        /// <summary>
        /// Hộp rồng nở (S39). Chưa có art/hoạt cảnh nứt vỏ: hiện thẳng thẻ kết quả như khi bỏ qua hoạt cảnh.
        /// Nút Đặt tên chưa có vì thiếu thao tác <c>UI_dragon_rename</c>.
        /// </summary>
        public static void ShowReveal(GameContext ctx, FakeReceipt r)
        {
            var vm = HatchPresenter.Reveal(r.NewDragon, r.HatchPreserved, r.CodexFirst, Loc.Current, ctx.Rules);
            ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "hatch_reveal",
                Title = vm.TitleText,
                Width = 360,
                BuildBody = (body, c) =>
                {
                    var frame = Ui.Image(body, "DragonFrame", Tokens.BgRaised, Tokens.RadiusM);
                    Ui.Size(frame, 88, 88);
                    var art = Ui.Image(frame.rectTransform, "Dragon", Color.clear);
                    Ui.Place(art.rectTransform, Ui.Center, Vector2.zero, new Vector2(80, 80));
                    art.preserveAspect = true;
                    // Khoảnh khắc "con này đặc biệt": viền độ hiếm + ánh lướt cho Epic trở lên (EMOTIONAL_REWARD_V1 §5).
                    var ring = Ui.Ring(frame.rectTransform, "Rarity", Tokens.Rarity(vm.RarityId), Tokens.RadiusM, 2);
                    ring.raycastTarget = false;
                    RarityFlairView.Attach(frame.rectTransform, vm.RarityId, ring, r.NewDragon.Id, Tokens.RadiusM);
                    UxId.Tag(art.gameObject, "reveal.portrait");
                    // Only the committed receipt identifies the newly hatched dragon.
                    c.Portraits?.Request(new PortraitRecipe
                    {
                        SpeciesId = r.NewDragon.SpeciesId, Element = vm.ElementId, Rarity = vm.RarityId, SizePx = 160,
                    }, art, urgent: true);
                    var name = Ui.Text(body, "Name", vm.NameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(name.gameObject, "reveal.card");
                    var chips = Ui.Node("Chips", body);
                    Ui.Row(chips, Tokens.Space2);
                    Ui.Size(chips, null, 24);
                    RarityChip(chips, vm.RarityId, vm.RarityText);
                    Ui.ElementChip(chips, vm.ElementId, vm.ElementText);
                    if (vm.NewCodex)
                    {
                        var chip = Ui.Image(chips, "NewCodex", Tokens.SuccessBg, 12);
                        var t = Ui.Text(chip.rectTransform, "Text", vm.NewCodexText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                        Ui.Stretch(t.rectTransform, 8, 8, 0, 0);
                        var le = Ui.Le(chip);
                        le.preferredWidth = t.preferredWidth + 16;
                        le.preferredHeight = 24;
                        UxId.Tag(chip.gameObject, "reveal.new_codex");
                    }
                    if (vm.FamilyText != null) Ui.Text(body, "Family", vm.FamilyText, Tokens.TypeCaption, Tokens.TextSecondary);
                    if (vm.PreservedText != null)
                    {
                        var p = Ui.Text(body, "Preserved", vm.PreservedText, Tokens.TypeCaption, Tokens.Info, TextAnchor.UpperLeft, true);
                        UxId.Tag(p.gameObject, "reveal.preserved");
                    }
                    var actions = Ui.Node("Actions", body);
                    Ui.Row(actions, Tokens.TouchGap, TextAnchor.MiddleRight);
                    Ui.Size(actions, null, Tokens.TouchPrimary);
                    if (vm.Profile != null) AddAction(actions, c, vm.Profile, ButtonKind.Secondary);
                    AddAction(actions, c, vm.Primary, ButtonKind.Primary);
                },
            });
        }

        static void AddAction(RectTransform row, GameContext ctx, ActionVM a, ButtonKind kind)
        {
            var b = Ui.Button(row, kind, a.LabelText, a.UxId);
            Ui.FitWidth(b, kind == ButtonKind.Primary ? 120 : 96);
            b.Clicked += () =>
            {
                ctx.Root.CloseDialog();
                if (a.Target == "island") ctx.Root.CloseAllScreens();
                else ctx.Root.Open(a.Target);
            };
        }
    }
}
