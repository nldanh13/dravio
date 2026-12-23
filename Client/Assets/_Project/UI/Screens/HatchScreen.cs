using System;
using System.Text;
using System.Collections.Generic;
using Dravio.Core.Navigation;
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
    /// Trái: ô ấp (P1 có 1 ô), kho trứng và nút sắp xếp. Phải: thẻ trứng đang chọn và nút chính Ấp.
    /// Hai vùng cuộn độc lập, thẻ tăng chiều cao theo chữ. Nhận rồng mở hộp rồng nở (S39, L4). Deeplink: <c>hatch</c>.
    /// </summary>
    public sealed class HatchScreen : ViewBase
    {
        const float SlotH = 72, EggH = 80;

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

        public override DeepLink RebuildLink => new DeepLink("hatch",
            _selected == null ? null : new Dictionary<string, string> { { "egg", _selected } });

        protected override void Build()
        {
            _selected = Link.Arg("egg");
            _chrome = ScreenChrome.Build((RectTransform)transform, "hatch", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.hatch.title");
            _caps = Ui.Text(_chrome.TopRight, "Caps", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            UxId.Tag(_caps.gameObject, "hatch.caps");
            Ui.Size(_caps, 360, 48);

            var left = Ui.Node("Left", _chrome.Body);
            left.anchorMin = Vector2.zero;
            left.anchorMax = new Vector2(0.58f, 1);
            left.offsetMin = Vector2.zero;
            left.offsetMax = new Vector2(-Tokens.Space2, 0);
            var leftContent = Ui.ScrollV(left, Tokens.Space2, out _);
            Ui.Text(leftContent, "SlotsLabel", Loc.Get("ui.hatch.slots"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            _slots = Ui.Node("Slots", leftContent);
            Ui.Column(_slots, Tokens.Space2);
            // Tên kho và nút sắp xếp chung một hàng.
            var storageRow = leftContent;
            if (BottomCard.Beside)
            {
                storageRow = Ui.Node("StorageRow", leftContent);
                Ui.Row(storageRow, Tokens.Space2);
            }
            _storage = Ui.Text(storageRow, "Storage", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(_storage.gameObject, "hatch.storage");
            if (BottomCard.Beside) Ui.Size(_storage, 0, Tokens.TouchMin, 1);
            _sort = Ui.Button(storageRow, ButtonKind.Secondary, "", "hatch.sort");
            Ui.Size(_sort, null, Tokens.TouchMin);
            _sort.Clicked += () =>
            {
                int i = Array.IndexOf(HatchPresenter.Sorts, _sortId);
                _sortId = HatchPresenter.Sorts[(i + 1) % HatchPresenter.Sorts.Length];
                Refresh();
            };
            _eggs = Ui.Node("Eggs", leftContent);
            Ui.Column(_eggs, Tokens.Space2);
            UxId.Tag(_eggs.gameObject, "hatch.eggs");

            var card = Ui.Panel(_chrome.Body, "Card", Tokens.RadiusL);
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(0.58f, 0);
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(Tokens.Space2, 0);
            crt.offsetMax = Vector2.zero;
            UxId.Tag(card.gameObject, "hatch.preview");
            // Nút đứng yên dưới khung, chỉ phần thông tin cuộn khi quá dài.
            var column = Ui.Stretch(Ui.Node("Body", crt), 12, 12, 12, 12);
            Ui.Column(column, Tokens.Space2);
            var cardArea = Ui.Node("List", column);
            Ui.Le(cardArea).flexibleHeight = 1;
            var cardContent = Ui.ScrollV(cardArea, Tokens.Space2, out _);
            _card = Ui.Node("Values", cardContent);
            Ui.Column(_card, Tokens.Space2);
            var actions = Ui.Node("Actions", column);
            if (BottomCard.Beside) Ui.Row(actions, Tokens.Space2);
            else Ui.Column(actions, Tokens.Space2);
            _start = Ui.Button(actions, ButtonKind.Primary, "", "hatch.start");
            Ui.Size(_start, BottomCard.Beside ? 96 : (float?)null, Tokens.TouchPrimary, 1);
            _start.Clicked += () => ActionBinder.Run(Ctx, _vm?.Start);
            var breed = Ui.Button(actions, ButtonKind.Secondary, Loc.Get("ui.dprof.breed"), "hatch.breed");
            if (BottomCard.Beside) Ui.FitWidth(breed, 88);
            else Ui.Size(breed, null, Tokens.TouchMin);
            breed.Clicked += () => Ctx.Root.Open("breed");
        }

        public override void Refresh()
        {
            _vm = HatchPresenter.Screen(Ctx.State, _selected, _sortId, Ctx.Now, Loc.Current, Ctx.Rules);
            _caps.text = _vm.CapsText;
            _storage.text = _vm.StorageText;
            _sort.SetLabel(_vm.SortText);
            if (BottomCard.Beside) Ui.FitWidth(_sort, 128);
            ActionBinder.Apply(_start, _vm.Start);
            // Một nút vàng mỗi lúc: có rồng chờ nhận mà hết ô ấp thì chỉ còn "Nhận rồng".
            _start.gameObject.SetActive(_vm.Start.Enabled || !_vm.Slots.Exists(s => s.Claim != null));
            _selected = _vm.Detail?.EggId;

            // Countdown, pending state and selection are bindings, not reasons to destroy the whole screen.
            var slots = new StringBuilder();
            foreach (var s in _vm.Slots)
            {
                slots.Append(s.JobId).Append('|').Append(s.State).Append('|').Append(s.EggText).Append('|').Append(s.ElementId).Append(';');
                if (s.JobId == null) continue;
                slots.Append(BreedingDetails.Pair(Ctx, Ctx.State.Jobs.Find(j => j.Id == s.JobId)?.ParentIds));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                slots.Append(Ctx.CanSkipDemoJob(s.JobId));
#endif
            }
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
                    .Append('|').Append(e.RarityId).Append('|').Append(e.TimeText).Append('|')
                    .Append(BreedingDetails.Pair(Ctx, Ctx.State.Egg(e.EggId)?.ParentIds)).Append(';');
            sig = eggs.ToString();
            if (_eggsSignature != sig) { _eggsSignature = sig; BuildEggs(); }
            foreach (var e in _vm.Eggs)
                if (_eggBindings.TryGetValue(e.EggId, out var b))
                {
                    b.cell.color = EggFill(e.Selected);
                    b.ring.enabled = e.Selected || DisplaySettings.HighContrast;
                    b.ring.color = e.Selected ? Tokens.BrandPrimary : Tokens.TextSecondary;
                }

            var d = _vm.Detail;
            sig = string.Join("|", d?.EggId, d?.TitleText, d?.RarityId, d?.RarityText, d?.ElementId, d?.ElementText,
                d?.SizeText, d?.FamilyText, d?.TimeText, d?.SourceText, _vm.CapFullText, _vm.ActiveFullText,
                BreedingDetails.Pair(Ctx, Ctx.State.Egg(d?.EggId)?.ParentIds));
            if (_detailSignature != sig) { _detailSignature = sig; BuildCard(); }
        }

        void BuildSlots()
        {
            Pve.Clear(_slots);
            _slotBindings.Clear();
            for (int i = 0; i < _vm.Slots.Count; i++)
            {
                var vm = _vm.Slots[i];
                var box = Ui.Image(_slots, "Slot" + i, Ui.CellFill(vm.State == HatchSlotState.Empty), Tokens.RadiusM);
                Ui.Size(box, null, SlotH);
                UxId.Tag(box.gameObject, "hatch.slot." + (i + 1));
                var rt = box.rectTransform;
                var layout = Ui.Column(rt, Tokens.Space1);
                layout.padding = new RectOffset(10, 10, 8, 8);
                if (vm.State == HatchSlotState.Empty)
                {
                    Ui.Text(rt, "Empty", vm.EggText, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                    _slotBindings.Add((null, null, null));
                    continue;
                }
                var header = Ui.Node("Header", rt);
                Ui.Row(header, Tokens.Space2);
                var egg = EggArt(header, "Egg", vm.ElementId);
                EggSize(egg);
                var name = Ui.Text(header, "Name", vm.EggText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Size(name, 0, null, 1);
                BreedingDetails.ParentLine(rt, Ctx, Ctx.State.Jobs.Find(j => j.Id == vm.JobId)?.ParentIds, "hatch.slot.parents");
                if (vm.Claim != null)
                {
                    var claim = Ui.Button(BottomCard.Beside ? header : rt, ButtonKind.Primary, vm.Claim.LabelText, "hatch.claim");
                    ActionBinder.Apply(claim, vm.Claim);
                    if (BottomCard.Beside) Ui.FitWidth(claim, 128);
                    else Ui.Size(claim, null, Tokens.TouchMin);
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
                    var time = Ui.Text(rt, "Time", vm.TimeText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
                    var bar = Ui.Bar(rt, "Progress", Tokens.BrandPrimary, 8);
                    Ui.Size(bar, null, 8);
                    bar.Set(vm.Progress01);
                    _slotBindings.Add((time, bar, null));
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                    BreedingDetails.AddDemoSkip(rt, Ctx, vm.JobId, "hatch.skip");
#endif
                }
            }
        }

        static Color EggFill(bool selected) => selected ? Skin.Palette("color.selected", Tokens.BgRaised) : Ui.CellFill(false);

        /// <summary>Giữ đúng tỉ lệ 44 × 56: ảnh tròn gốc lớn hơn nên phải chốt cả chiều cao ưu tiên.</summary>
        static void EggSize(Image egg)
        {
            Ui.Size(egg, 44, 56);
            Ui.Le(egg).preferredHeight = 56;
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
            foreach (var egg in _vm.Eggs) AddEgg(_eggs, egg);
        }

        void AddEgg(RectTransform row, EggCardVM e)
        {
            var cell = Ui.Image(row, "Egg_" + e.EggId, EggFill(e.Selected), Tokens.RadiusM, raycast: true);
            Ui.Size(cell, null, EggH);
            UxId.Tag(cell.gameObject, "hatch.egg");
            var rt = cell.rectTransform;
            var ring = Ui.Ring(rt, "Selected", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            _eggBindings[e.EggId] = (cell, ring);
            var layout = Ui.Row(rt, Tokens.Space2, TextAnchor.UpperLeft);
            layout.padding = new RectOffset(8, 8, 8, 8);
            var egg = EggArt(rt, "Shape", e.ElementId);
            EggSize(egg);
            if (e.RarityId != null)
            {
                var rarity = Ui.Image(egg.rectTransform, "Rarity", Tokens.Rarity(e.RarityId), 3);
                Ui.Place(rarity.rectTransform, Ui.BottomCenter, new Vector2(0, -2), new Vector2(24, 6));
            }
            var info = Ui.Node("Info", rt);
            Ui.Size(info, 0, null, 1);
            Ui.Column(info, Tokens.Space1);
            Ui.Text(info, "Name", e.SpeciesText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            BreedingDetails.ParentLine(info, Ctx, Ctx.State.Egg(e.EggId)?.ParentIds, "hatch.egg.parents");
            Ui.Text(info, "Time", e.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);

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
                EggSize(art);
                var title = Ui.Text(header, "Title", d.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                Ui.Size(title, null, Mathf.Max(64, 48 * DisplaySettings.TextScale), 1);
                UxId.Tag(title.gameObject, "hatch.preview.title");
                var chips = Ui.Node("Chips", _card);
                Ui.WrapRow(chips, Tokens.Space2);
                Ui.Size(chips, null, 24);
                if (d.RarityId != null) RarityChip(chips, d.RarityId, d.RarityText);
                if (d.ElementId != null) Ui.ElementChip(chips, d.ElementId, d.ElementText);
                BreedingDetails.ParentLine(_card, Ctx, Ctx.State.Egg(d.EggId)?.ParentIds, "hatch.preview.parents");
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
            var layout = Ui.Column(bg.rectTransform, 0);
            layout.padding = new RectOffset(8, 8, 4, 4);
            var label = Ui.Text(bg.rectTransform, "Text", text, Tokens.TypeCaption, Tokens.Rarity(rarityId), TextAnchor.MiddleCenter, true, FontStyle.Bold);
            Ui.Le(bg).preferredWidth = label.preferredWidth + 16;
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
        /// Hộp rồng nở (S39). Chỉ hiện con và gen đã mở sau biên nhận thành công.
        /// </summary>
        public static void ShowReveal(GameContext ctx, FakeReceipt r)
        {
            if (r == null || !r.Accepted || r.NewDragon == null) return;
            var vm = HatchPresenter.Reveal(r.NewDragon, r.HatchPreserved, r.CodexFirst, Loc.Current, ctx.Rules);
            Dravio.Core.Haptics.Play(Dravio.Core.Haptics.ForHatch(vm.RarityId), Time.unscaledTimeAsDouble);
            float start = Time.unscaledTime;
            // Thông tin hiện từng nhịp sau khi vỏ vỡ; bấm Bỏ qua thì đồng hồ nhảy tới cuối nên hiện ngay.
            float Clock() => Time.unscaledTime - start;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            const float first = 1.6f;
            // Có hoạt cảnh thì HatchRevealPortrait phát đúng lúc vỏ vỡ.
            if (DisplaySettings.ReducedMotion) Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Hatch);
#else
            const float first = 0.25f;
            Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Hatch);
#endif
            ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "hatch_reveal",
                Title = vm.TitleText,
                Width = BottomCard.Beside ? 560 : 424,
                BuildBody = (body, c) =>
                {
                    // Chân dung bên trái, thông tin bên phải: cả hai cùng thấy khi hàng nút đã ghim dưới hộp.
                    var portraitHost = body;
                    if (BottomCard.Beside)
                    {
                        var columns = Ui.Node("Columns", body);
                        Ui.Row(columns, Tokens.Space4, TextAnchor.UpperLeft);
                        portraitHost = Ui.Node("Portrait", columns);
                        Ui.Column(portraitHost, 0);
                        Ui.Size(portraitHost, 220, null, 0);
                        body = Ui.Node("Info", columns);
                        Ui.Column(body, Tokens.Space1);
                        Ui.Size(body, 0, null, 1);
                    }
                    var frame = Ui.Image(portraitHost, "DragonFrame", Tokens.BgRaised, Tokens.RadiusM);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                    Ui.Size(frame, null, 164);
                    var art = Ui.Stretch(Ui.Node("Dragon", frame.rectTransform), 3, 3, 3, 3);
                    art.gameObject.AddComponent<HatchRevealPortrait>().Init(r.NewDragon, start,
                        () => start = Time.unscaledTime - HatchRevealPortrait.Settled);
#else
                    Ui.Size(frame, null, 120);
                    var art = Ui.Image(frame.rectTransform, "Dragon", Color.clear);
                    Ui.Place(art.rectTransform, Ui.Center, Vector2.zero, new Vector2(104, 104));
                    art.preserveAspect = true;
                    c.Portraits?.Request(new PortraitRecipe
                    {
                        SpeciesId = r.NewDragon.SpeciesId, Element = vm.ElementId, Rarity = vm.RarityId, SizePx = 160,
                    }, art, urgent: true);
                    WarmGlow.Behind(frame.rectTransform, 116);
                    RevealBeat.Attach(art, Clock, 0.05f);
#endif
                    // Khoảnh khắc "con này đặc biệt": viền độ hiếm + ánh lướt cho Epic trở lên (EMOTIONAL_REWARD_V1 §5).
                    var ring = Ui.Ring(frame.rectTransform, "Rarity", Tokens.Rarity(vm.RarityId), Tokens.RadiusM, 2);
                    ring.raycastTarget = false;
                    RarityFlairView.Attach(frame.rectTransform, vm.RarityId, ring, r.NewDragon.Id, Tokens.RadiusM);
                    UxId.Tag(art.gameObject, "reveal.portrait");
                    var name = Ui.Text(body, "Name", vm.NameText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(name.gameObject, "reveal.card");
                    RevealBeat.Attach(name, Clock, first);
                    var chips = Ui.Node("Chips", body);
                    Ui.WrapRow(chips, Tokens.Space2);
                    Ui.Size(chips, null, 24);
                    RevealBeat.Attach(chips, Clock, first + 0.18f);
                    RarityChip(chips, vm.RarityId, vm.RarityText);
                    Ui.ElementChip(chips, vm.ElementId, vm.ElementText);
                    foreach (string element in r.NewDragon.ElementSecondary)
                        if (element != vm.ElementId)
                            Ui.ElementChip(chips, element, Loc.Get("element." + element));
                    if (vm.NewCodex)
                    {
                        var chip = Ui.Image(chips, "NewCodex", Tokens.SuccessBg, 12);
                        var layout = Ui.Column(chip.rectTransform, 0);
                        layout.padding = new RectOffset(8, 8, 4, 4);
                        var text = Ui.Text(chip.rectTransform, "Text", vm.NewCodexText, Tokens.TypeCaption, Tokens.On(Tokens.SuccessBg, Tokens.TextPrimary), TextAnchor.MiddleCenter, true, FontStyle.Bold);
                        Ui.Le(chip).preferredWidth = text.preferredWidth + 16;
                        UxId.Tag(chip.gameObject, "reveal.new_codex");
                    }
                    if (vm.FamilyText != null) Ui.Text(body, "Family", vm.FamilyText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    BreedingDetails.Offspring(body, c, r.NewDragon);
                    if (vm.PreservedText != null)
                    {
                        var p = Ui.Text(body, "Preserved", vm.PreservedText, Tokens.TypeCaption, Tokens.Info, TextAnchor.UpperLeft, true);
                        UxId.Tag(p.gameObject, "reveal.preserved");
                    }
                },
                BuildFooter = (actions, c) =>
                {
                    bool growth = false;
                    if (vm.Profile != null) AddAction(actions, c, vm.Profile, ButtonKind.Secondary);
                    if (vm.Profile != null && r.NewDragon.ParentIds?.Length == 2)
                        AddAction(actions, c, new ActionVM
                        {
                            UxId = "reveal.genes", LabelText = Loc.Get("ui.dprof.tab.genes"),
                            Target = DeepLink.Destination("dragon_profile", r.NewDragon.Id) + "&tab=genes",
                        }, ButtonKind.Secondary);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
                    growth = vm.Profile != null && !r.HatchPreserved && DemoGrowth.IsTracked(r.NewDragon);
                    if (growth)
                        AddAction(actions, c, new ActionVM
                        {
                            UxId = "reveal.growth", LabelText = Loc.Get("ui.growth.title"),
                            Target = DeepLink.Destination("dragon_growth", r.NewDragon.Id),
                        }, ButtonKind.Primary);
                    if (c.BreedingDemo && r.NewDragon.ParentIds?.Length == 2)
                        AddAction(actions, c, new ActionVM
                        {
                            UxId = "reveal.again", LabelText = Loc.Get("ui.breed.again"), Target = "breed",
                        }, ButtonKind.Secondary);
#endif
                    // Đã có "Nuôi lớn" màu vàng thì Về đảo là nút phụ.
                    AddAction(actions, c, vm.Primary, growth ? ButtonKind.Secondary : ButtonKind.Primary);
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
