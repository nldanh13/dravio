using System.Collections;
using System.Collections.Generic;
using Dravio.Core.Text;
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
    /// Hồ sơ rồng, mẫu K4 (H01 §4, H04 §3, S32, UX08 C3) theo DRAGON_DISCLOSURE_V1:
    /// mặc định Đơn giản (danh tính/cấp · chăm sóc/việc · một hành động chính); sau tutorial_done có lối
    /// "Chi tiết rồng" với 5 tab dọc 132 × 56. Lựa chọn nhớ cục bộ theo UID, không gọi máy chủ.
    /// </summary>
    public sealed class DragonProfileScreen : ViewBase
    {
        static readonly string[] Tabs = { "overview", "genes", "skills", "gear", "evo" };

        ScreenChrome _chrome;
        Image _portrait;
        Image _portraitRing;
        RarityFlairView _flair;
        string _portraitKey;
        Text _foodBalance;
        UiButton _modeToggle;
        UiButton _feed;
        RectTransform _tabColumn;
        RectTransform _content;
        readonly List<UiButton> _tabButtons = new List<UiButton>();
        /// <summary>Tab đang hiện: Tiến hóa ẩn khi hồ sơ phát hành tắt tiến hóa.</summary>
        readonly List<string> _tabIds = new List<string>();
        UiButton _tabPrimary;
        UiButton _roster;
        ActionVM _tabAction;

        string _dragonId;
        string _tab = "overview";
        bool _advanced;
        bool _statsLoaded;
        string _builtFor;

        // Phần tử của nội dung Tổng quan, gắn lại mỗi lần Refresh.
        Text _identity, _level, _xp, _bioStatus, _task;
        ProgressBar _xpBar;
        readonly List<(Text label, ProgressBar bar, Text value)> _bio = new List<(Text, ProgressBar, Text)>();
        readonly List<(Text label, Text value)> _stats = new List<(Text, Text)>();
        RectTransform _statsSkeleton;
        DragonProfileVM _vm;

        string PrefKey => "dprof.mode." + Ctx.Uid;

        protected override void Build()
        {
            _dragonId = Link.Arg("id");
            if (Ctx.State.AnyDragon(_dragonId) == null && Ctx.State.Dragons.Count > 0) _dragonId = Ctx.State.Dragons[0].Id;
            _advanced = Ctx.State.Account.TutorialDone && PlayerPrefs.GetString(PrefKey, "simple") == "advanced";
            string tab = Link.Arg("tab");
            foreach (var t in Tabs) if (t != "evo" || Ctx.Rules.EvolutionEnabled) _tabIds.Add(t);
            if (tab != null && _tabIds.Contains(tab))
            {
                _tab = tab;
                // Mở đúng tab từ deep link mà không buộc bật chế độ chi tiết vĩnh viễn.
                if (tab != "overview") _advanced = true;
            }

            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_profile", Ctx.Root);

            // TopRight: số dư thức ăn (chỉ tài nguyên màn này dùng) + nút đổi chế độ.
            var food = Ui.Image(_chrome.TopRight, "FoodBalance", Tokens.BgRaised, 20);
            Ui.Size(food, 120, 40);
            var icon = ResourceIcon.Create(food.rectTransform, "food", 24);
            Ui.Place(icon, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(24, 24));
            _foodBalance = Ui.Text(food.rectTransform, "Amount", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
            Ui.Stretch(_foodBalance.rectTransform, 36, 12, 0, 0);
            UxId.Tag(food.gameObject, "dragon_profile.top.balance");

            if (Ctx.State.Account.TutorialDone)
            {
                _modeToggle = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "dprof.mode");
                _modeToggle.Clicked += ToggleMode;
            }

            BuildModelColumn();

            _tabColumn = Ui.Node("Tabs", _chrome.Body);
            Ui.Place(_tabColumn, Ui.TopLeft, new Vector2(248 + Tokens.Space4, 0), new Vector2(132, _tabIds.Count * Tokens.TabHeight));
            Ui.Column(_tabColumn, 0);
            UxId.Tag(_tabColumn.gameObject, "dprof.tabs");
            foreach (var t in _tabIds)
            {
                var b = Ui.Button(_tabColumn, ButtonKind.Flat, Loc.Get("ui.dprof.tab." + t), "dprof.tab." + t, new Vector2(132, Tokens.TabHeight));
                b.Label.alignment = TextAnchor.MiddleLeft;
                b.Label.horizontalOverflow = HorizontalWrapMode.Wrap;
                Ui.Size(b, 132, Tokens.TabHeight);
                string id = t;
                b.Clicked += () => SelectTab(id);
                _tabButtons.Add(b);
            }

            _content = Ui.Node("Content", _chrome.Body);

            // dragon.roster_move (S30 §9): nút phụ bên trái nút chính; đàn đầy thì mở bảng chọn rồng đổi chỗ.
            _roster = Ui.Button(_chrome.PrimaryHost, ButtonKind.Secondary, "", "dprof.roster");
            _roster.Clicked += RosterMove;
            _feed = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "dprof.ov.feed");
            _feed.Clicked += () => ActionBinder.Run(Ctx, _vm?.Feed);
            // Nút chính của tab Gen/Kỹ năng/Trang bị: Lai tạo · Quản lý kỹ năng · Quản lý trang bị.
            _tabPrimary = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "dprof.tab.primary");
            _tabPrimary.Clicked += () => ActionBinder.Run(Ctx, _tabAction);

            StartCoroutine(LoadStats());
        }

        IEnumerator LoadStats()
        {
            // Giả lập truy vấn dragon.get (chỉ số do máy chủ tính): khung xương C-26 khi chưa về sau 300 ms.
            _statsLoaded = false;
            yield return new WaitForSecondsRealtime(0.6f);
            _statsLoaded = true;
            Refresh();
        }

        void BuildModelColumn()
        {
            var col = Ui.Node("Model", _chrome.Body);
            Ui.Place(col, Ui.TopLeft, Vector2.zero, new Vector2(248, 312));
            var frame = Ui.Skinned(col, "Frame", "frame.raised", Tokens.BgRaised, Tokens.RadiusL);
            Ui.Stretch(frame.rectTransform);
            _portraitRing = Ui.Ring(frame.rectTransform, "Rarity", Tokens.TextSecondary, Tokens.RadiusL, 2);
            var backdrop = Ui.Image(col, "PortraitBackdrop", Tokens.BgPanelOpaque, Tokens.RadiusM);
            Ui.Place(backdrop.rectTransform, Ui.TopCenter, new Vector2(0, -12), new Vector2(224, 224));
            _portrait = Ui.Image(col, "Portrait", Color.white, 0);
            Ui.Place(_portrait.rectTransform, Ui.TopCenter, new Vector2(0, -12), new Vector2(224, 224));
            _portrait.preserveAspect = true;
            UxId.Tag(_portrait.gameObject, "dprof.model");

            var prev = Ui.Button(col, ButtonKind.Icon, "‹", "dprof.prev");
            Ui.Place((RectTransform)prev.transform, Ui.BottomLeft, new Vector2(12, 12), new Vector2(48, 48));
            prev.Clicked += () => Step(-1);
            var next = Ui.Button(col, ButtonKind.Icon, "›", "dprof.next");
            Ui.Place((RectTransform)next.transform, Ui.BottomRight, new Vector2(-12, 12), new Vector2(48, 48));
            next.Clicked += () => Step(1);
        }

        void Step(int dir)
        {
            var order = DragonListScreen.SessionOrder.FindAll(id => Ctx.State.AnyDragon(id) != null);
            if (!order.Contains(_dragonId))
            {
                order = Ctx.State.Dragons.ConvertAll(d => d.Id);
                order.AddRange(Ctx.State.Preserved.ConvertAll(d => d.Id));
            }
            int i = order.IndexOf(_dragonId);
            if (i < 0 || order.Count == 0) return;
            _dragonId = order[(i + dir + order.Count) % order.Count];
            _builtFor = null;
            StopAllCoroutines();
            StartCoroutine(LoadStats());
            Refresh();
        }

        void ToggleMode()
        {
            _advanced = !_advanced;
            PlayerPrefs.SetString(PrefKey, _advanced ? "advanced" : "simple");
            if (!_advanced) _tab = "overview";
            _builtFor = null;
            Refresh();
        }

        void SelectTab(string tab)
        {
            _tab = tab;
            _builtFor = null;
            Refresh();
        }

        public override void Refresh()
        {
            var d = Ctx.State.AnyDragon(_dragonId);
            if (d == null)
            {
                // H01 §6 luật 1: đối tượng không còn → về màn cha, không mở màn trống.
                Ctx.Root.Back();
                return;
            }
            var lang = Loc.Current;
            _vm = DragonPresenter.Profile(Ctx.State, d, Ctx.Now, lang, Ctx.Rules);
            // Rồng bảo tồn: hồ sơ chỉ đọc, chỉ tab Tổng quan (ROSTER_V1 §2).
            bool preserved = _vm.Preserved;
            if (preserved) _tab = "overview";
            bool advanced = _advanced && !preserved;
            _chrome.Title.text = _vm.Card.NameText;
            _foodBalance.text = Fmt.Number(Ctx.State.Balance("food"), NumberStyle.Hud, lang);
            if (_modeToggle != null)
            {
                _modeToggle.gameObject.SetActive(!preserved);
                _modeToggle.SetLabel(Loc.Get(_advanced ? "ui.dprof.mode.simple" : "ui.dprof.mode.advanced", lang));
                Ui.FitWidth(_modeToggle, 120);
            }

            _tabColumn.gameObject.SetActive(advanced);
            for (int i = 0; i < _tabIds.Count; i++) _tabButtons[i].SetSelected(_tabIds[i] == _tab);
            float left = 248 + Tokens.Space4 + (advanced ? 132 + Tokens.Space4 : 0);
            Ui.Stretch(_content, left, 0, 0, Tokens.TouchPrimary + Tokens.Space2);

            string key = _dragonId + "|" + advanced + "|" + preserved + "|" + _tab + "|" + lang + "|" + TabSignature(d);
            if (key != _builtFor)
            {
                _builtFor = key;
                BuildContent();
            }
            var recipe = new PortraitRecipe
            {
                SpeciesId = d.SpeciesId, Element = d.ElementPrimary, Rarity = d.Rarity, SizePx = 256,
            };
            if (_portraitKey != recipe.Key || _portrait.sprite == null)
            {
                _portraitKey = recipe.Key;
                _portrait.sprite = null;
                _portrait.color = Color.clear;
                Ctx.Portraits.Request(recipe, _portrait, urgent: true);
                _portraitRing.color = Tokens.Rarity(d.Rarity);
                if (_flair != null) _flair.Remove();
                _flair = RarityFlairView.Attach((RectTransform)_portraitRing.transform.parent.parent, d.Rarity, _portraitRing, d.Id, Tokens.RadiusL);
            }

            _feed.gameObject.SetActive(_tab == "overview" && _vm.Feed != null);
            _roster.gameObject.SetActive(_tab == "overview" && _vm.RosterMove != null);
            if (_vm.RosterMove != null)
            {
                ActionBinder.Apply(_roster, _vm.RosterMove);
                Ui.FitWidth(_roster, 160);
            }
            _tabPrimary.gameObject.SetActive(_tab != "overview" && _tabAction != null);
            if (_tabAction != null)
            {
                ActionBinder.Apply(_tabPrimary, _tabAction);
                _tabPrimary.SetEnabled(_tabAction.Enabled, _tabAction.DisabledReasonText);
                Ui.FitWidth(_tabPrimary, 176);
            }
            if (_vm.Feed != null)
            {
                ActionBinder.Apply(_feed, _vm.Feed);
                Ui.FitWidth(_feed, 176);
            }
            BindOverview();
        }

        /// <summary>Chữ ký nội dung tab chi tiết để dựng lại khi kho đổi (gen, kỹ năng, trang bị).</summary>
        string TabSignature(DragonState d)
        {
            if (_tab == "skills")
            {
                var sb = new System.Text.StringBuilder();
                foreach (var k in d.Skills) sb.Append(k.Id).Append(k.Level).Append(k.Slot);
                return sb.ToString();
            }
            if (_tab == "gear")
            {
                var sb = new System.Text.StringBuilder().Append(d.ActivePreset);
                foreach (var g in Ctx.State.Gear) if (g.DragonId == d.Id) sb.Append(g.Id).Append(g.Enhance);
                return sb.ToString();
            }
            if (_tab == "genes") return d.KnownGenes.Count + "|" + d.Task?.Kind + d.BreedReadyAt + d.Satiety / 10 + d.Energy / 10;
            return "";
        }

        static RectTransform Heading2(RectTransform list, string text)
        {
            var t = Ui.Text(list, "Heading", text, Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(t, null, 22);
            return t.rectTransform;
        }

        static RectTransform Flow(RectTransform list, string name, float h)
        {
            var row = Ui.Node(name, list);
            Ui.Row(row, Tokens.Space2);
            Ui.Size(row, null, h);
            return row;
        }

        /// <summary>Tab Gen · Nguyên tố (S32 §2.3, W26).</summary>
        void BuildGenes(RectTransform list, DragonState d)
        {
            var lang = Loc.Current;
            var vm = DragonTabsPresenter.Genes(Ctx.State, d, Ctx.Now, lang, Ctx.Rules);
            _tabAction = vm.Breed;
            var head = Heading2(list, vm.KnownHeadText);
            UxId.Tag(head.gameObject, "dprof.gen.known");

            // Chip gen 3 mỗi hàng; gen chưa biết là "?" (gộp một chip đếm để không lộ gen nào).
            RectTransform row = null;
            int n = 0;
            foreach (var g in vm.Genes)
            {
                if (n++ % 3 == 0) row = Flow(list, "Genes", 44);
                var chip = Ui.Image(row, "Gene_" + g.GeneId, Tokens.BgRaised, 10, raycast: true);
                Ui.Size(chip, 104, 44);
                UxId.Tag(chip.gameObject, "dprof.gen.chip");
                var name = Ui.Text(chip.rectTransform, "Name", g.NameText, Tokens.TypeCaption, Tokens.TextSecondary);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(8, -2), new Vector2(92, 18));
                var val = Ui.Text(chip.rectTransform, "Value", g.ValueText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(val.rectTransform, Ui.BottomLeft, new Vector2(8, 4), new Vector2(92, 18));
                string desc = g.NameText + ": " + g.DescText;
                var btn = chip.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Ctx.Root.Toast(desc, ToastKind.Info));
            }
            if (vm.UnknownCount > 0)
            {
                if (n % 3 == 0) row = Flow(list, "Genes", 44);
                var unk = Ui.Image(row, "Unknown", Tokens.BgPanelOpaque, 10);
                Ui.Size(unk, 104, 44);
                UxId.Tag(unk.gameObject, "dprof.gen.unknown");
                var t = Ui.Text(unk.rectTransform, "Text", "? ×" + vm.UnknownCount, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform);
            }

            Heading2(list, Loc.Get("ui.gene.parents"));
            var parents = Flow(list, "Parents", 64);
            UxId.Tag(parents.gameObject, "dprof.gen.parents");
            foreach (var p in vm.Parents)
            {
                var card = Ui.Image(parents, "Parent", p.Target != null ? Tokens.BgRaised : Tokens.BgPanelOpaque, Tokens.RadiusM, raycast: true);
                Ui.Size(card, 156, 64);
                if (p.ElementId != null)
                {
                    var dot = Ui.Image(card.rectTransform, "Element", Tokens.Element(p.ElementId), 6);
                    Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(12, 12));
                }
                var name = Ui.Text(card.rectTransform, "Name", p.NameText, Tokens.TypeCaption, p.Target != null ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(26, -6), new Vector2(124, 18));
                var sub = Ui.Text(card.rectTransform, "Sub", p.TagText != null && p.SpeciesText != null ? p.SpeciesText + " · " + p.TagText : p.SpeciesText ?? p.TagText ?? "",
                    Tokens.TypeCaption, Tokens.TextTertiary);
                Ui.Place(sub.rectTransform, Ui.BottomLeft, new Vector2(26, 6), new Vector2(124, 18));
                if (p.Target != null)
                {
                    string target = p.Target;
                    var btn = card.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.onClick.AddListener(() => Ctx.Root.Open(target));
                }
            }
            var tree = Ui.Button(list, ButtonKind.Secondary, vm.Tree.LabelText, vm.Tree.UxId);
            Ui.Size(tree, 200, Tokens.TouchMin);
            var treeAction = vm.Tree;
            tree.Clicked += () => ActionBinder.Run(Ctx, treeAction);

            Heading2(list, Loc.Get("ui.gene.elements"));
            var chips = Flow(list, "ElementChips", 28);
            UxId.Tag(chips.gameObject, "dprof.el.main");
            foreach (var e in vm.Elements) Ui.ElementChip(chips, e.ElementId, e.NameText + (e.Primary ? " · " + Loc.Get("ui.gene.primary") : ""));
            var table = Ui.Node("ElementStats", list);
            Ui.Column(table, 2);
            UxId.Tag(table.gameObject, "dprof.el.stats");
            Ui.Size(table, null, 20 * (vm.Elements.Count + 1));
            ElementRow(table, Loc.Get("ui.gene.col.element"), Loc.Get("ui.gene.col.affinity"), Loc.Get("ui.gene.col.mastery"), Loc.Get("ui.gene.col.resist"), true);
            foreach (var e in vm.Elements) ElementRow(table, e.NameText, e.AffinityText, e.MasteryText, e.ResistText, false);
        }

        static void ElementRow(RectTransform table, string a, string b, string c, string d, bool head)
        {
            var row = Ui.Node("Row", table);
            Ui.Row(row, Tokens.Space2);
            Ui.Size(row, null, 18);
            var color = head ? Tokens.TextSecondary : Tokens.TextPrimary;
            foreach (var (text, w) in new[] { (a, 88f), (b, 72f), (c, 72f), (d, 60f) })
            {
                var t = Ui.Text(row, "Cell", text, Tokens.TypeCaption, color, TextAnchor.MiddleLeft, false, head ? FontStyle.Bold : FontStyle.Normal);
                Ui.Size(t, w, 18);
            }
        }

        /// <summary>Tab Kỹ năng (S32 §2.4, W27): 5 ô với cấp, "Đã học n/8", Quản lý kỹ năng.</summary>
        void BuildSkillsTab(RectTransform list, DragonState d)
        {
            var vm = DragonTabsPresenter.Skills(Ctx.State, d, Loc.Current, Ctx.Rules);
            _tabAction = vm.Manage;
            var slots = Flow(list, "Slots", 96);
            UxId.Tag(slots.gameObject, "dprof.sk.slots");
            foreach (var x in vm.Slots)
            {
                var box = Ui.Image(slots, "Slot" + x.Index, x.Locked ? Tokens.BgPanelOpaque : x.SkillId != null ? Tokens.BgRaised : Tokens.BgPanel, Tokens.RadiusM);
                Ui.Size(box, 60, 96);
                if (x.SkillId == null && !x.Locked) Ui.Ring(box.rectTransform, "Dashed", Tokens.TextTertiary, Tokens.RadiusM, 1);
                string text = x.Locked ? x.LockText : x.SkillId != null ? x.NameText + "\n" + x.LevelText : x.NameText;
                var t = Ui.Text(box.rectTransform, "Text", text, Tokens.TypeCaption, x.SkillId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                t.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Stretch(t.rectTransform, 4, 4, 4, 4);
            }
            var known = Ui.Text(list, "Known", vm.KnownText, Tokens.TypeBody, Tokens.TextSecondary);
            UxId.Tag(known.gameObject, "dprof.sk.known");
        }

        /// <summary>Tab Trang bị (S32 §2.5, W28): bộ đang dùng, 3 ô (khóa theo cấp), tổng chỉ số, Quản lý trang bị.</summary>
        void BuildGearTab(RectTransform list, DragonState d)
        {
            var vm = DragonTabsPresenter.Gear(Ctx.State, d, Loc.Current, Ctx.Rules);
            _tabAction = vm.Manage;
            var presets = Flow(list, "Presets", 32);
            UxId.Tag(presets.gameObject, "dprof.gear.preset");
            foreach (var p in vm.Presets)
            {
                var chip = Ui.Image(presets, "Preset", p.Selected ? Tokens.BrandPrimary : Tokens.BgRaised, 14);
                Ui.Size(chip, 72, 28);
                var t = Ui.Text(chip.rectTransform, "Text", p.LabelText, Tokens.TypeCaption, p.Selected ? Tokens.TextOnBrand : Tokens.TextSecondary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform);
            }
            foreach (var x in vm.Slots)
            {
                var row = Ui.Image(list, "Slot_" + x.Slot, x.Locked ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM);
                Ui.Size(row, null, 48);
                UxId.Tag(row.gameObject, "dprof.gear.slot");
                var label = Ui.Text(row.rectTransform, "Label", x.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(label.rectTransform, Ui.MiddleLeft, new Vector2(10, 0), new Vector2(84, 20));
                string text = x.Locked ? x.LockText : x.GearId != null ? x.NameText + " " + x.LevelText + " · " + x.StatText : x.NameText;
                var t = Ui.Text(row.rectTransform, "Text", text, Tokens.TypeCaption, x.GearId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Stretch(t.rectTransform, 100, 8, 4, 4);
            }
            var total = Ui.Text(list, "Total", vm.TotalText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
            UxId.Tag(total.gameObject, "dprof.gear.total");
        }

        void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var child = rt.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void BuildContent()
        {
            Clear(_content);
            _bio.Clear();
            _stats.Clear();
            _identity = _level = _xp = _bioStatus = _task = null;
            _xpBar = null;
            _statsSkeleton = null;

            var area = Ui.Node("Scroll", _content);
            Ui.Stretch(area);
            // Chữ lớn thì cuộn/xuống dòng, không giấu nút xác nhận hay thu chữ dưới chuẩn (DRAGON_DISCLOSURE §4).
            var list = Ui.ScrollV(area, Tokens.Space3, out _);

            _tabAction = null;
            if (_tab != "overview")
            {
                var d = Ctx.State.AnyDragon(_dragonId);
                if (d == null) return;
                if (_tab == "genes") BuildGenes(list, d);
                else if (_tab == "skills") BuildSkillsTab(list, d);
                else if (_tab == "gear") BuildGearTab(list, d);
                return;
            }

            // Nhóm 1: danh tính và cấp.
            _identity = Line(list, "dprof.ov.identity", Tokens.TypeBody, Tokens.TextPrimary);
            var levelRow = Ui.Node("Level", list);
            Ui.Row(levelRow, Tokens.Space3);
            UxId.Tag(levelRow.gameObject, "dprof.ov.level");
            _level = Ui.Text(levelRow, "Level", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(_level, 80, 24);
            _xpBar = Ui.Bar(levelRow, "Xp", Tokens.BrandPrimary);
            Ui.Size(_xpBar, null, 12, 1);
            _xp = Ui.Text(levelRow, "XpText", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(_xp, 96, 24);

            // Nhóm 2: chăm sóc (ba chỉ số luôn hiện đủ, kèm chữ trạng thái và lý do) + việc hiện tại.
            Heading(list, Loc.Get("ui.dprof.group.care"));
            var bioCol = Ui.Node("Bio", list);
            Ui.Column(bioCol, Tokens.Space1);
            UxId.Tag(bioCol.gameObject, "dprof.ov.bio");
            for (int i = 0; i < 3; i++)
            {
                var row = Ui.Node("BioRow" + i, bioCol);
                Ui.Row(row, Tokens.Space3);
                Ui.Size(row, null, 40);
                var label = Ui.Text(row, "Label", "", Tokens.TypeBody, Tokens.TextSecondary);
                Ui.Size(label, 120, 24);
                var bar = Ui.Bar(row, "Bar", Tokens.SuccessText);
                Ui.Size(bar, null, 12, 1);
                var value = Ui.Text(row, "Value", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
                Ui.Size(value, 88, 24);
                _bio.Add((label, bar, value));
            }
            _bioStatus = Line(list, "dprof.ov.bio.status", Tokens.TypeBody, Tokens.TextPrimary);
            _task = Line(list, "dprof.ov.task", Tokens.TypeBody, Tokens.TextSecondary);

            // Chi tiết: thêm chỉ số chiến đấu. Chế độ Đơn giản không nhồi bảng chỉ số vào Tổng quan.
            if (_advanced)
            {
                Heading(list, Loc.Get("ui.dprof.group.combat"));
                var grid = Ui.Node("Combat", list);
                UxId.Tag(grid.gameObject, "dprof.ov.combat");
                var g = grid.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = new Vector2(150, 40);
                g.spacing = new Vector2(Tokens.Space2, Tokens.Space2);
                g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                g.constraintCount = 2;
                Ui.Size(grid, null, 3 * 40 + 2 * Tokens.Space2);
                for (int i = 0; i < 6; i++)
                {
                    var cell = Ui.Image(grid, "Stat" + i, Tokens.BgRaised, Tokens.RadiusS);
                    var l = Ui.Text(cell.rectTransform, "Label", "", Tokens.TypeCaption, Tokens.TextSecondary);
                    Ui.Stretch(l.rectTransform, 8, 64, 0, 0);
                    var v = Ui.Text(cell.rectTransform, "Value", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight);
                    Ui.Stretch(v.rectTransform, 64, 8, 0, 0);
                    _stats.Add((l, v));
                }
                // Khung xương C-26 giữ đúng bố cục khi chỉ số chưa về.
                _statsSkeleton = Ui.Node("Skeleton", grid);
                _statsSkeleton.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Ui.Stretch(_statsSkeleton);
                var sk = Ui.Image(_statsSkeleton, "Block", Tokens.Pal("skeleton", "#3A4A57"), Tokens.RadiusS);
                Ui.Stretch(sk.rectTransform);
            }
        }

        static Text Line(RectTransform parent, string uxId, int sp, Color color)
        {
            var t = Ui.Text(parent, uxId, "", sp, color, TextAnchor.UpperLeft, true);
            UxId.Tag(t.gameObject, uxId);
            return t;
        }

        static void Heading(RectTransform parent, string text)
        {
            Ui.Text(parent, "Heading", text, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.LowerLeft, true, FontStyle.Bold);
        }

        void RosterMove()
        {
            var a = _vm?.RosterMove;
            if (a == null || !a.Enabled || a.Pending) return;
            string name = _vm.Card.NameText;
            if (_vm.NeedsSwap)
            {
                ShowSwapPicker(name);
                return;
            }
            SendRoster(a, name);
        }

        void SendRoster(ActionVM a, string name)
        {
            bool toPreserved = a.Payload.Contains("destination=preserved");
            Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
            {
                if (!r.Accepted) return;
                Ctx.Root.Toast(Loc.Format(toPreserved ? "ui.toast.roster_preserved" : "ui.toast.roster_active", ("name", name)), ToastKind.Success);
                _builtFor = null;
                Refresh();
            }, a.Payload);
        }

        /// <summary>Đàn hoạt động đầy: chọn một rồng rảnh để đổi chỗ (một lệnh nguyên tử, không tách hai bước).</summary>
        void ShowSwapPicker(string name)
        {
            var vm = DragonPresenter.SwapPicker(Ctx.State, _dragonId, Ctx.Now, Loc.Current, Ctx.Rules);
            if (vm == null) return;
            Ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "roster_swap",
                Title = vm.TitleText,
                Width = 480,
                SecondaryLabel = Loc.Get("ui.btn.cancel"),
                BuildBody = (body, c) =>
                {
                    Ui.Text(body, "Body", vm.BodyText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                    var area = Ui.Node("Options", body);
                    Ui.Size(area, null, Mathf.Min(vm.Options.Count, 4) * (56 + Tokens.Space2));
                    var list = Ui.ScrollV(area, Tokens.Space2, out _);
                    foreach (var (card, pick) in vm.Options)
                    {
                        var row = Ui.Image(list, "Option_" + card.DragonId, Tokens.BgRaised, Tokens.RadiusM);
                        Ui.Size(row, null, 56);
                        UxId.Tag(row.gameObject, "roster_swap.option");
                        var dot = Ui.Image(row.rectTransform, "Element", Tokens.Element(card.ElementIds[0]), 6);
                        Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(10, 0), new Vector2(12, 12));
                        var n = Ui.Text(row.rectTransform, "Name", card.NameText + " · " + card.LevelText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, false, FontStyle.Bold);
                        Ui.Place(n.rectTransform, Ui.TopLeft, new Vector2(30, -6), new Vector2(280, 22));
                        var sub = Ui.Text(row.rectTransform, "Reason", pick.Enabled ? card.TaskText ?? card.AgeText : pick.DisabledReasonText,
                            Tokens.TypeCaption, pick.Enabled ? Tokens.TextSecondary : Tokens.TextTertiary);
                        Ui.Place(sub.rectTransform, Ui.BottomLeft, new Vector2(30, 6), new Vector2(280, 18));
                        var b = Ui.Button(row.rectTransform, ButtonKind.Secondary, "", pick.UxId, new Vector2(112, 44));
                        ActionBinder.Apply(b, pick);
                        Ui.Place((RectTransform)b.transform, Ui.MiddleRight, new Vector2(-6, 0), new Vector2(112, 44));
                        var chosen = pick;
                        b.Clicked += () =>
                        {
                            if (!chosen.Enabled) return;
                            Ctx.Root.CloseDialog();
                            SendRoster(chosen, name);
                        };
                    }
                },
            });
        }

        void BindOverview()
        {
            if (_identity == null || _vm == null) return;
            _identity.text = _vm.IdentityText;
            _level.text = _vm.LevelText;
            _xp.text = _vm.XpText;
            _xpBar.Set(_vm.Xp01);
            for (int i = 0; i < _bio.Count && i < _vm.Bio.Count; i++)
            {
                var row = _vm.Bio[i];
                _bio[i].label.text = row.LabelText;
                _bio[i].value.text = row.ValueText;
                _bio[i].bar.Set(row.Value / 100f, row.Warning ? Tokens.DangerText : Tokens.SuccessText);
                _bio[i].bar.SetThresholds(row.Thresholds);
            }
            _bioStatus.text = _vm.BioStatusText;
            _task.text = _vm.Preserved ? _vm.PreservedNoteText : _vm.TaskText;
            _task.color = _vm.Preserved ? Tokens.Info : Tokens.TextSecondary;

            if (_stats.Count == 0) return;
            bool ready = _statsLoaded && _vm.Combat != null;
            _statsSkeleton.gameObject.SetActive(!ready);
            for (int i = 0; i < _stats.Count; i++)
            {
                _stats[i].label.text = ready ? _vm.Combat[i].LabelText : "";
                _stats[i].value.text = ready ? _vm.Combat[i].ValueText : "";
            }
        }
    }
}
