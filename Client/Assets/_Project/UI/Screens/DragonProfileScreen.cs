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
    /// mặc định Đơn giản (danh tính/cấp · chăm sóc/việc · một hành động chính). Sau tutorial_done cột tab luôn hiện
    /// ở cả hai chế độ; "Chi tiết rồng" thêm chỉ số chiến đấu. Lựa chọn nhớ cục bộ theo UID, không gọi máy chủ.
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
        RectTransform _left, _tabColumn, _right;
        ScrollRect _contentScroll;
        bool _focusTab;
        RectTransform _content;
        readonly List<UiButton> _tabButtons = new List<UiButton>();
        /// <summary>Tab đang hiện: Tiến hóa ẩn khi hồ sơ phát hành tắt tiến hóa.</summary>
        readonly List<string> _tabIds = new List<string>();
        UiButton _tabPrimary;
        UiButton _roster;
        ActionVM _tabAction;

        string _dragonId;
        string _tab = "overview";
        int _childrenPage;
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
            if (Ctx.State.Account.TutorialDone && Ctx.State.AnyDragon(_dragonId) != null &&
                !Ctx.State.Quests.Daily.ContainsKey(DragonPresenter.VisitEndpoint))
                Ctx.Bus.Send(DragonPresenter.VisitEndpoint, _dragonId, DragonPresenter.VisitEndpoint);
            _advanced = Ctx.State.Account.TutorialDone && PlayerPrefs.GetString(PrefKey, "simple") == "advanced";
            string tab = Link.Arg("tab");
            foreach (var t in Tabs) if (t != "evo" || Ctx.Rules.EvolutionEnabled) _tabIds.Add(t);
            if (Ctx.State.Account.TutorialDone && tab != null && _tabIds.Contains(tab))
            {
                _tab = tab;
                // Mở đúng tab từ deep link mà không buộc bật chế độ chi tiết vĩnh viễn.
                if (tab != "overview") _advanced = _focusTab = true;
            }

            _chrome = ScreenChrome.Build((RectTransform)transform, "dragon_profile", Ctx.Root);

            // TopRight: số dư thức ăn (chỉ tài nguyên màn này dùng) + nút đổi chế độ.
            var food = Ui.Image(_chrome.TopRight, "FoodBalance", Tokens.BgRaised, 20);
            Ui.Row(food.rectTransform, Tokens.Space2).padding = new RectOffset(8, 12, 6, 6);
            Ui.Size(food, 120, Tokens.TouchMin);
            var icon = ResourceIcon.Create(food.rectTransform, "food", 24);
            Ui.Size(icon, 24, 24);
            _foodBalance = Ui.Text(food.rectTransform, "Amount", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
            Ui.Size(_foodBalance, null, null, 1);
            UxId.Tag(food.gameObject, "dragon_profile.top.balance");

            if (Ctx.State.Account.TutorialDone)
            {
                _modeToggle = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "dprof.mode");
                _modeToggle.Clicked += ToggleMode;
            }

            // Mẫu K4 (H01 §2): trái thẻ rồng cố định · giữa cột tab dọc · phải nội dung cuộn.
            // Màn ngang không xếp chồng mọi thứ trong một cột cuộn: chân dung, tên và cấp luôn thấy,
            // chỉ phần nội dung tab cuộn.
            _left = Ui.Node("Left", _chrome.Body);
            var leftList = Ui.ScrollV(_left, Tokens.Space2, out _);
            BuildModelColumn(leftList);

            _tabColumn = Ui.Node("Tabs", _chrome.Body);
            var tabList = Ui.ScrollV(_tabColumn, Tokens.Space2, out _);
            UxId.Tag(_tabColumn.gameObject, "dprof.tabs");
            foreach (var t in _tabIds)
            {
                var b = Ui.Button(tabList, ButtonKind.Flat, Loc.Get("ui.dprof.tab." + t), "dprof.tab." + t, new Vector2(Tokens.TouchMin, Tokens.TabHeight));
                Ui.Stretch(b.Label.rectTransform, 10, 4, 0, 0);
                b.Label.alignment = TextAnchor.MiddleLeft;
                b.Label.horizontalOverflow = HorizontalWrapMode.Wrap;
                b.Label.fontSize = Tokens.TypeBody; // bốn tab đều vừa một dòng
                Ui.Size(b, null, Tokens.TabHeight);
                string id = t;
                b.Clicked += () => SelectTab(id);
                _tabButtons.Add(b);
            }

            _right = Ui.Node("Right", _chrome.Body);
            _content = Ui.ScrollV(_right, Tokens.Space3, out _contentScroll);
            _content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 8, 0, 8);

            // dragon.roster_move (S30 §9): nút phụ bên trái nút chính; đàn đầy thì mở bảng chọn rồng đổi chỗ.
            _roster = Ui.Button(_chrome.PrimaryHost, ButtonKind.Secondary, "", "dprof.roster");
            _roster.Clicked += RosterMove;
            _feed = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "dprof.ov.feed");
            _feed.Clicked += () =>
            {
                string fed = _dragonId;
                ActionBinder.Run(Ctx, _vm?.Feed, count =>
                {
                    // Chỉ vui khi biên nhận xác nhận đã cho đúng con đang xem ăn.
                    if (this != null && isActiveAndEnabled && count > 0 && fed == _dragonId) PlayJoy();
                });
            };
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

        // Ba cột 32% · 16% · 52% bề ngang; cột tab không hẹp hơn chữ dài nhất ("Tổng quan"), chữ phóng to thì rộng thêm.
        const float LeftShare = 0.32f, TabShare = 0.16f, MinTabWidth = 112, MaxTabMinimum = 148, MaxPortrait = 168;
        const float ColumnGap = Tokens.Space3;
        RectTransform _model, _portraitMask;
        float _columnsWidth = -1;
        bool _columnsTabbed;

        /// <summary>Chia cột theo bề ngang thật của thân màn; chân dung co giãn theo cột trái, chừa hai nút ‹ ›.</summary>
        void LayoutColumns(bool tabbed)
        {
            float width = _chrome.Body.rect.width > 0 ? _chrome.Body.rect.width : Tokens.CanvasDp.x - 2 * Tokens.HudMargin;
            if (Mathf.Approximately(width, _columnsWidth) && tabbed == _columnsTabbed) return;
            _columnsWidth = width;
            _columnsTabbed = tabbed;
            float left = Mathf.Floor(width * LeftShare);
            float tab = tabbed ? Mathf.Max(Mathf.Floor(width * TabShare), Mathf.Min(MaxTabMinimum, MinTabWidth * DisplaySettings.TextScale)) : 0;
            PlaceColumn(_left, 0, left - ColumnGap);
            PlaceColumn(_tabColumn, left, Mathf.Max(1, tab - ColumnGap));
            _right.anchorMin = Vector2.zero;
            _right.anchorMax = Vector2.one;
            _right.offsetMin = new Vector2(left + tab, 0);
            _right.offsetMax = Vector2.zero;
            float portrait = Mathf.Clamp(left - ColumnGap - 2 * Tokens.TouchMin, 96, MaxPortrait);
            Ui.Size(_model, null, portrait + 16);
            _portraitMask.sizeDelta = new Vector2(portrait, portrait);
        }

        static void PlaceColumn(RectTransform rt, float left, float width)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(left, 0);
            rt.sizeDelta = new Vector2(width, 0);
        }

        /// <summary>Thẻ rồng bên trái: chân dung có viền độ hiếm, ‹ › hai bên, danh tính và cấp ngay dưới.</summary>
        void BuildModelColumn(RectTransform list)
        {
            var col = Ui.Node("Model", list);
            _model = col;
            var frame = Ui.Card(col, "Frame", Tokens.RadiusL);
            Ui.Stretch(frame.rectTransform);
            _portraitRing = Ui.Ring(frame.rectTransform, "Rarity", Tokens.TextSecondary, Tokens.RadiusL, 2);
            // Chỉ một khung nhìn thấy: mặt nạ chân dung không vẽ nền riêng, nên không còn hai ô bo khác bán kính
            // chồng nhau ở bốn góc. Bán kính mặt nạ đồng tâm với khung (bớt đúng 8 dp lề).
            var backdrop = Ui.Image(col, "PortraitBackdrop", Tokens.BgPanelOpaque, Tokens.RadiusL - 8);
            _portraitMask = backdrop.rectTransform;
            Ui.Place(_portraitMask, Ui.Center, Vector2.zero, new Vector2(MaxPortrait, MaxPortrait));
            backdrop.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            _portrait = Ui.Image(backdrop.rectTransform, "Portrait", Color.white, 0);
            Ui.Stretch(_portrait.rectTransform);
            _portrait.preserveAspect = true;
            UxId.Tag(_portrait.gameObject, "dprof.model");

            var prev = Ui.Button(col, ButtonKind.Icon, "‹", "dprof.prev");
            Ui.Place((RectTransform)prev.transform, Ui.MiddleLeft, new Vector2(0, 0), new Vector2(48, 48));
            prev.Clicked += () => Step(-1);
            var next = Ui.Button(col, ButtonKind.Icon, "›", "dprof.next");
            Ui.Place((RectTransform)next.transform, Ui.MiddleRight, new Vector2(0, 0), new Vector2(48, 48));
            next.Clicked += () => Step(1);

            // Nhóm 1 của hồ sơ Đơn giản (danh tính/cấp) nằm cố định dưới chân dung, mọi tab đều thấy.
            _identity = Line(list, "dprof.ov.identity", Tokens.TypeCaption, Tokens.TextSecondary);
            _identity.alignment = TextAnchor.UpperCenter;
            var levelRow = Ui.Node("Level", list);
            Ui.Column(levelRow, Tokens.Space1);
            UxId.Tag(levelRow.gameObject, "dprof.ov.level");
            var levelHead = Ui.Node("Head", levelRow);
            Ui.Row(levelHead, Tokens.Space2);
            _level = Ui.Text(levelHead, "Level", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(_level, null, 24, 1);
            _xp = Ui.Text(levelHead, "XpText", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
            Ui.Size(_xp, null, 24, 1);
            _xpBar = Ui.Bar(levelRow, "Xp", Tokens.BrandPrimary);
            Ui.Size(_xpBar, null, 10, 1);
        }

        /// <summary>
        /// Ô nội dung cùng chất liệu thẻ (Ui.Card: nền lì + bóng ấm, không khung viền):
        /// một bộ giao diện cho cả cột trái lẫn tab Kỹ năng, Trang bị, Gen. Ô khóa mờ đi bằng tint.
        /// </summary>
        static Image Cell(RectTransform parent, string name, bool dim, bool raycast = false)
        {
            var cell = Ui.Card(parent, name, Tokens.RadiusM, raycast);
            if (dim) cell.color = new Color(cell.color.r, cell.color.g, cell.color.b, cell.color.a * 0.6f);
            return cell;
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
            _childrenPage = 0;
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
            // Như deep link: xem tab chi tiết không đổi lựa chọn Đơn giản đã nhớ.
            if (tab != "overview") _advanced = true;
            _focusTab = true;
            _builtFor = null;
            Refresh();
        }

        // Đổi tab hoặc mở từ deep link: nội dung tab bắt đầu từ đầu, không giữ vị trí cuộn của tab cũ.
        void LateUpdate()
        {
            if (_vm != null && _chrome.Body.rect.width > 0 && !Mathf.Approximately(_chrome.Body.rect.width, _columnsWidth))
            {
                // Xoay màn, gập máy hoặc khung đầu tiên: chia lại cột rồi dựng lại lưới ô theo bề ngang mới.
                LayoutColumns(_columnsTabbed);
                Canvas.ForceUpdateCanvases();
                _builtFor = null;
                Refresh();
            }
            if (!_focusTab) return;
            _focusTab = false;
            Canvas.ForceUpdateCanvases();
            _contentScroll.StopMovement();
            _contentScroll.verticalNormalizedPosition = 1f;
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
            bool tabbed = Ctx.State.Account.TutorialDone && !preserved;
            bool advanced = _advanced && tabbed;
            if (!advanced) _tab = "overview";
            _chrome.Title.text = _vm.TitleText;
            _foodBalance.text = Fmt.Number(Ctx.State.Balance("food"), NumberStyle.Hud, lang);
            if (_modeToggle != null)
            {
                _modeToggle.gameObject.SetActive(!preserved);
                _modeToggle.SetLabel(Loc.Get(_advanced ? "ui.dprof.mode.simple" : "ui.dprof.mode.advanced", lang));
                Ui.FitWidth(_modeToggle, 120);
            }

            _tabColumn.gameObject.SetActive(tabbed);
            LayoutColumns(tabbed);
            for (int i = 0; i < _tabIds.Count; i++) _tabButtons[i].SetSelected(_tabIds[i] == _tab);

            string key = _dragonId + "|" + advanced + "|" + preserved + "|" + _tab + "|" + lang + "|" + TabSignature(d);
            if (key != _builtFor)
            {
                _builtFor = key;
                BuildContent();
            }
            else if (_tab == "genes")
            {
                // Đếm ngược thời gian nghỉ kể cả khi chưa có thay đổi ở đàn.
                _tabAction = DragonTabsPresenter.BreedAction(d, Ctx.Now, lang);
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
            // Tên, trạng thái bảo tồn và gen của rồng họ hàng cũng có thể đổi.
            if (_tab == "genes") return Ctx.State.Revision.ToString();
            return "";
        }

        static RectTransform Heading2(RectTransform list, string text)
        {
            var t = Ui.Text(list, "Heading", text, Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(t, null, 22);
            return t.rectTransform;
        }

        static RectTransform Flow(RectTransform list, string name, float h)
        {
            var row = Ui.Node(name, list);
            Ui.WrapRow(row, Tokens.Space2);
            Ui.Size(row, null, h);
            return row;
        }

        /// <summary>Tab Gen · Nguyên tố (S32 §2.3, W26).</summary>
        void BuildGenes(RectTransform list, DragonState d)
        {
            var lang = Loc.Current;
            var vm = DragonTabsPresenter.Genes(Ctx.State, d, Ctx.Now, lang, Ctx.Rules, _childrenPage);
            _childrenPage = vm.ChildrenPage;
            _tabAction = vm.Breed;

            Heading2(list, Loc.Get("ui.gene.parents"));
            // Bố và Mẹ nằm song song hai cột (đặc tả 22/12), bớt ~1/3 chiều cao để mục gen hiện đủ.
            var parents = Ui.Node("Parents", list);
            var pr = Ui.Row(parents, Tokens.Space2, TextAnchor.UpperLeft);
            pr.childForceExpandWidth = true;
            pr.childControlWidth = true;
            UxId.Tag(parents.gameObject, "dprof.gen.parents");
            for (int i = 0; i < vm.Parents.Count; i++)
                FamilyCard(parents, vm.Parents[i], "dprof.gen.parent:" + i);
            var actions = Flow(list, "FamilyActions", Tokens.TouchMin);
            FamilyAction(actions, vm.Tree);
            if (vm.ParentsPair != null) FamilyAction(actions, vm.ParentsPair);
            if (vm.Children.Count > 0)
            {
                Heading2(list, Loc.Format("ui.gene.children", lang, ("n", vm.ChildCount.ToString())));
                if (vm.ChildCount > DragonTabsPresenter.ChildrenPerPage) ChildrenPager(list, vm.ChildCount);
                var children = Ui.Node("Children", list);
                Ui.Column(children, Tokens.Space2);
                UxId.Tag(children.gameObject, "dprof.gen.children");
                foreach (var child in vm.Children)
                    FamilyCard(children, child, "dprof.gen.child:" + child.DragonId);
            }

            var head = Heading2(list, vm.KnownHeadText);
            UxId.Tag(head.gameObject, "dprof.gen.known");

            // Chip tự xuống hàng; gen chưa biết vẫn gộp lại, không lộ gen nào.
            var row = Flow(list, "Genes", Tokens.TouchMin);
            foreach (var g in vm.Genes)
            {
                var chip = Ui.Image(row, "Gene_" + g.GeneId, Tokens.BgRaised, 10, raycast: true);
                Ui.Column(chip.rectTransform, 2).padding = new RectOffset(8, 8, 6, 6);
                Ui.Size(chip, 160, Tokens.TouchMin);
                UxId.Tag(chip.gameObject, "dprof.gen.chip");
                Ui.Text(chip.rectTransform, "Name", g.NameText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Text(chip.rectTransform, "Value", g.ValueText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                string desc = g.NameText + " · " + g.DescText;
                var btn = chip.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => Ctx.Root.Toast(desc, ToastKind.Info));
            }
            if (vm.UnknownCount > 0)
            {
                // Chữ căn giữa trong ô cố định (không qua layout cột): không bị đẩy xuống và cắt nửa dưới.
                var unk = Cell(row, "Unknown", true);
                Ui.Size(unk, 160, Tokens.TouchMin);
                UxId.Tag(unk.gameObject, "dprof.gen.unknown");
                var unkText = Ui.Text(unk.rectTransform, "Text", "? ×" + vm.UnknownCount, Tokens.TypeBody, Tokens.TextTertiary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(unkText.rectTransform, 8, 8, 2, 2);
            }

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

        void ChildrenPager(RectTransform list, int count)
        {
            int pages = 1 + (count - 1) / DragonTabsPresenter.ChildrenPerPage;
            var row = Ui.Node("ChildrenPager", list);
            Ui.Row(row, Tokens.Space2);
            var prev = Ui.Button(row, ButtonKind.Icon, "‹", "dprof.gen.children.prev");
            prev.SetEnabled(_childrenPage > 0, Loc.Get("ui.gene.first_page"));
            prev.Clicked += () => ChangePage(-1);
            var label = Ui.Text(row, "Page", (_childrenPage + 1) + " / " + pages, Tokens.TypeBody,
                Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            Ui.Size(label, null, Tokens.TouchMin, 1);
            var next = Ui.Button(row, ButtonKind.Icon, "›", "dprof.gen.children.next");
            next.SetEnabled(_childrenPage + 1 < pages, Loc.Get("ui.gene.last_page"));
            next.Clicked += () => ChangePage(1);

            void ChangePage(int step)
            {
                _childrenPage = Mathf.Clamp(_childrenPage + step, 0, pages - 1);
                _builtFor = null;
                Refresh();
            }
        }

        void FamilyAction(RectTransform list, ActionVM action)
        {
            var button = Ui.Button(list, ButtonKind.Secondary, action.LabelText, action.UxId);
            Ui.FitWidth(button, 112); // nút phụ nhỏ (Xem phả hệ…), không khối 176
            button.Clicked += () => ActionBinder.Run(Ctx, action);
        }

        void FamilyCard(RectTransform list, ParentCardVM relative, string uxId)
        {
            bool active = relative.Target != null;
            var card = Cell(list, "Relative", !active, raycast: active);
            UxId.Tag(card.gameObject, uxId);
            var rt = card.rectTransform;
            Ui.Column(rt, Tokens.Space1).padding = new RectOffset(relative.ElementId != null ? 30 : 12, active ? 32 : 12, 8, 8);
            Ui.Size(card, null, Tokens.TouchMin);
            Ui.Le(card).flexibleWidth = 1; // hai thẻ Bố/Mẹ chia đều một hàng
            var details = new List<string>();
            if (relative.SpeciesText != null && relative.SpeciesText != relative.NameText) details.Add(relative.SpeciesText);
            if (relative.ElementId != null)
            {
                var dot = Ui.Image(rt, "Element", Tokens.Element(relative.ElementId), 8);
                Ui.Le(dot).ignoreLayout = true;
                Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(16, 16));
                Ui.ElementGlyph(dot.rectTransform, relative.ElementId, 12);
                details.Add(Loc.Get("element." + relative.ElementId));
            }
            if (relative.TagText != null && relative.TagText != relative.NameText) details.Add(relative.TagText);
            Ui.Text(rt, "Name", relative.NameText, Tokens.TypeBody, active ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            if (details.Count > 0)
                Ui.Text(rt, "Details", string.Join(" · ", details), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            if (relative.SharedText != null)
                Ui.Text(rt, "Shared", relative.SharedText, Tokens.TypeCaption, Tokens.SuccessText, TextAnchor.MiddleLeft, true);
            if (!active) return;
            var arrow = Ui.Text(rt, "Open", "›", Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            Ui.Le(arrow).ignoreLayout = true;
            Ui.Place(arrow.rectTransform, Ui.MiddleRight, new Vector2(-8, 0), new Vector2(20, Tokens.TouchMin));
            var button = card.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                if (Ctx.State.AnyDragon(relative.DragonId) != null) Ctx.Root.Open(relative.Target);
                else Refresh();
            });
        }

        static void ElementRow(RectTransform table, string a, string b, string c, string d, bool head)
        {
            var row = Ui.Node("Row", table);
            Ui.Row(row, Tokens.Space2);
            Ui.Size(row, null, 18);
            var color = head ? Tokens.TextSecondary : Tokens.TextPrimary;
            foreach (var text in new[] { a, b, c, d })
            {
                var t = Ui.Text(row, "Cell", text, Tokens.TypeCaption, color, TextAnchor.MiddleLeft, true, head ? FontStyle.Bold : FontStyle.Normal);
                Ui.Size(t, 48, 18, 1);
            }
        }

        /// <summary>Tab Kỹ năng (S32 §2.4, W27): 5 ô với cấp, "Đã học n/8", Quản lý kỹ năng.</summary>
        void BuildSkillsTab(RectTransform list, DragonState d)
        {
            var vm = DragonTabsPresenter.Skills(Ctx.State, d, Loc.Current, Ctx.Rules);
            _tabAction = vm.Manage;
            // Năm ô xếp 3 trên – 2 dưới, rộng chia đều cột nội dung (S32 §2.4, đặc tả 22/12). Ô khóa mờ đi kèm
            // ổ khóa, ô trống có dấu +, ô có kỹ năng ghi tên + cấp; nội dung căn giữa dọc, không viền.
            float width = _content.rect.width > 0 ? _content.rect.width - 8 : 3 * 96 + 2 * Tokens.Space2;
            float size = Mathf.Clamp(Mathf.Floor((width - 2 * Tokens.Space2) / 3), 80, 132);
            var slots = Ui.Node("Slots", list);
            var grid = slots.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(size, Mathf.Min(size, 104));
            grid.spacing = new Vector2(Tokens.Space2, Tokens.Space2);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            UxId.Tag(slots.gameObject, "dprof.sk.slots");
            float cellHeight = grid.cellSize.y;
            foreach (var x in vm.Slots)
            {
                var box = Cell(slots, "Slot" + x.Index, x.Locked);
                var col = Ui.Column(box.rectTransform, 2, TextAnchor.MiddleCenter);
                col.padding = new RectOffset(6, 6, 6, 6);
                col.childForceExpandHeight = false;
                // Mọi ô đều có hình: khóa · dấu + · kiếm (chiến đấu) hoặc búa (công việc).
                var glyph = Ui.Image(box.rectTransform, "Glyph", x.SkillId != null ? Tokens.BrandPrimary : Tokens.TextTertiary);
                glyph.sprite = SpriteFactory.HudIcon(x.Locked ? "lock" : x.SkillId == null ? "plus" : x.Work ? "build" : "pve");
                glyph.type = Image.Type.Simple;
                glyph.preserveAspect = true;
                Ui.Size(glyph, 24, 24);
                string text = x.Locked ? x.LockText : x.SkillId != null ? x.NameText + "\n" + x.LevelText : x.NameText;
                var label = Ui.Text(box.rectTransform, "Text", text, Tokens.TypeCaption, x.SkillId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleCenter, true);
                cellHeight = Mathf.Max(cellHeight, 24 + 2 + 12 + Ui.TextHeight(label, size - 12));
            }
            // Tên dài hoặc chữ phóng to: cả lưới cao thêm như nhau, chữ không tràn khỏi ô.
            grid.cellSize = new Vector2(size, cellHeight);
            var known = Ui.Text(list, "Known", vm.KnownText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            UxId.Tag(known.gameObject, "dprof.sk.known");
        }

        /// <summary>Tab Trang bị (S32 §2.5, W28): bộ đang dùng, 3 ô (khóa theo cấp), tổng chỉ số, Quản lý trang bị.</summary>
        void BuildGearTab(RectTransform list, DragonState d)
        {
            var vm = DragonTabsPresenter.Gear(Ctx.State, d, Loc.Current, Ctx.Rules);
            _tabAction = vm.Manage;
            // Các bộ chia đều một hàng (không chip 120 cố định làm "Bộ 3" rớt dòng một mình).
            var presets = Ui.Node("Presets", list);
            Ui.Row(presets, Tokens.Space2).childForceExpandWidth = true;
            Ui.Size(presets, null, 32);
            UxId.Tag(presets.gameObject, "dprof.gear.preset");
            foreach (var p in vm.Presets)
            {
                var chip = Ui.Image(presets, "Preset", p.Selected ? Skin.Palette("color.selected", Tokens.BgRaised) : Ui.CellFill(true), 14);
                Ui.Column(chip.rectTransform, 0).padding = new RectOffset(8, 8, 6, 6);
                Ui.Size(chip, 64, 28, 1);
                Ui.Text(chip.rectTransform, "Text", p.LabelText, Tokens.TypeCaption, p.Selected ? Tokens.TextPrimary : Tokens.TextSecondary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            }
            foreach (var x in vm.Slots)
            {
                var row = Cell(list, "Slot_" + x.Slot, x.Locked);
                Ui.Column(row.rectTransform, Tokens.Space1).padding = new RectOffset(x.Locked ? 36 : 10, 10, 8, 8);
                if (x.Locked)
                {
                    // Ổ khóa mờ bên trái ô chưa mở.
                    var lockIcon = Ui.Image(row.rectTransform, "Lock", new Color(Tokens.TextTertiary.r, Tokens.TextTertiary.g, Tokens.TextTertiary.b, 0.7f));
                    lockIcon.sprite = SpriteFactory.HudIcon("lock");
                    lockIcon.type = Image.Type.Simple;
                    lockIcon.preserveAspect = true;
                    Ui.Le(lockIcon).ignoreLayout = true;
                    Ui.Place(lockIcon.rectTransform, Ui.MiddleLeft, new Vector2(10, 0), new Vector2(18, 18));
                }
                Ui.Size(row, null, 48);
                UxId.Tag(row.gameObject, "dprof.gear.slot");
                Ui.Text(row.rectTransform, "Label", x.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                string text = x.Locked ? x.LockText : x.GearId != null ? x.NameText + " " + x.LevelText + " · " + x.StatText : x.NameText;
                var t = Ui.Text(row.rectTransform, "Text", text, Tokens.TypeCaption, x.GearId != null ? Tokens.TextPrimary : Tokens.TextTertiary, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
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
            _bioStatus = _task = null;
            _statsSkeleton = null;

            // Chữ lớn thì cuộn/xuống dòng, không giấu nút xác nhận hay thu chữ dưới chuẩn (DRAGON_DISCLOSURE §4).
            var list = _content;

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

            // Nhóm 1 (danh tính, cấp) đã ở thẻ rồng bên trái.
            // Nhóm 2: chăm sóc (ba chỉ số luôn hiện đủ, kèm chữ trạng thái và lý do) + việc hiện tại.
            // Tiêu đề "Chăm sóc" và (bản dev) chip "Nuôi rồng" chung một hàng, không còn nút phụ trải hết bề ngang.
            var careHead = Ui.Node("CareHead", list);
            Ui.Row(careHead, Tokens.Space2);
            Heading(careHead, Loc.Get("ui.dprof.group.care"));
            Ui.Le(careHead.GetChild(careHead.childCount - 1)).flexibleWidth = 1;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (!_vm.Preserved && Ctx.State.Account.TutorialDone)
            {
                var growth = Ui.Button(careHead, ButtonKind.Secondary, Loc.Get("ui.growth.title"), "dprof.growth");
                Ui.FitWidth(growth, 96);
                growth.Clicked += () => Ctx.Root.Open(Dravio.Core.Navigation.DeepLink.Destination("dragon_growth", _dragonId));
            }
#endif
            var bioCol = Ui.Node("Bio", list);
            Ui.Column(bioCol, Tokens.Space1);
            UxId.Tag(bioCol.gameObject, "dprof.ov.bio");
            for (int i = 0; i < 3; i++)
            {
                var row = Ui.Node("BioRow" + i, bioCol);
                Ui.Column(row, Tokens.Space2);
                Ui.Size(row, null, 40);
                var values = Ui.Node("Values", row);
                Ui.Row(values, Tokens.Space2);
                var label = Ui.Text(values, "Label", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(label, 120, 24, 1);
                var value = Ui.Text(values, "Value", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
                Ui.Size(value, 112, 24);
                var bar = Ui.Bar(row, "Bar", Tokens.SuccessText);
                Ui.Size(bar, null, 12);
                _bio.Add((label, bar, value));
            }
            _bioStatus = Line(list, "dprof.ov.bio.status", Tokens.TypeBody, Tokens.TextPrimary);
            _task = Line(list, "dprof.ov.task", Tokens.TypeBody, Tokens.TextSecondary);

            // Chi tiết: thêm chỉ số chiến đấu. Chế độ Đơn giản không nhồi bảng chỉ số vào Tổng quan.
            if (_advanced && !_vm.Preserved && Ctx.State.Account.TutorialDone)
            {
                Heading(list, Loc.Get("ui.dprof.group.combat"));
                // Lưới hai cột: sáu chỉ số đọc được trong một khung nhìn, không thành cột dài.
                var grid = Ui.Node("Combat", list);
                UxId.Tag(grid.gameObject, "dprof.ov.combat");
                Ui.WrapRow(grid, Tokens.Space2);
                for (int i = 0; i < 6; i++)
                {
                    var cell = Cell(grid, "Stat" + i, false);
                    Ui.Row(cell.rectTransform, Tokens.Space2).padding = new RectOffset(10, 10, 6, 6);
                    // Chữ phóng to thì ô rộng theo, lưới tự còn một cột thay vì tràn chữ.
                    Ui.Size(cell, 152 * Mathf.Max(1f, DisplaySettings.TextScale), 40);
                    var l = Ui.Text(cell.rectTransform, "Label", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    Ui.Size(l, 64, 24, 1);
                    var v = Ui.Text(cell.rectTransform, "Value", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
                    Ui.Size(v, 56, 24, 1);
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
                        Ui.Column(row.rectTransform, Tokens.Space1).padding = new RectOffset(30, 8, 8, 8);
                        Ui.Size(row, null, 56);
                        UxId.Tag(row.gameObject, "roster_swap.option");
                        var dot = Ui.Image(row.rectTransform, "Element", Tokens.Element(card.ElementIds[0]), 8);
                        Ui.Le(dot).ignoreLayout = true;
                        Ui.Place(dot.rectTransform, Ui.MiddleLeft, new Vector2(8, 0), new Vector2(16, 16));
                        Ui.ElementGlyph(dot.rectTransform, card.ElementIds[0], 12);
                        Ui.Text(row.rectTransform, "Name", card.NameText + " · " + card.LevelText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                        var sub = Ui.Text(row.rectTransform, "Reason", pick.Enabled ? card.TaskText ?? card.AgeText : pick.DisabledReasonText,
                            Tokens.TypeCaption, pick.Enabled ? Tokens.TextSecondary : Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
                        var b = Ui.Button(row.rectTransform, ButtonKind.Secondary, "", pick.UxId);
                        ActionBinder.Apply(b, pick);
                        Ui.Size(b, null, Tokens.TouchMin);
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

        string _shownDragon, _bioDragon;
        Text _bioText;
        int _shownLevel;

        /// <summary>Chân dung nhún và tim bay: cho ăn hoặc lên cấp đã xác nhận.</summary>
        void PlayJoy() => PortraitJoy.Play(_model, _portrait.rectTransform);

        void BindOverview()
        {
            if (_identity == null || _vm == null) return;
            _identity.text = _vm.IdentityText;
            _level.text = _vm.LevelText;
            _xp.text = _vm.XpText;
            // Cùng một con: thanh chạy mượt tới số đã xác nhận, lên cấp thì đầy rồi chạy tiếp. Đổi rồng thì đặt ngay.
            int level = Ctx.State.AnyDragon(_dragonId)?.Level ?? 0;
            bool same = _shownDragon == _dragonId;
            int levels = same ? level - _shownLevel : 0;
            if (same && levels >= 0) _xpBar.SetSmooth(_vm.Xp01, null, levels);
            else _xpBar.Set(_vm.Xp01);
            _shownDragon = _dragonId;
            _shownLevel = level;
            if (levels > 0)
            {
                PunchScale.Play(_level, 1.2f, 0.3f);
                Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.LevelUp);
                PlayJoy();
            }
            if (_bioStatus == null) { _bioDragon = null; return; }
            bool sameBio = _bioDragon == _dragonId && _bioText == _bioStatus;
            _bioDragon = _dragonId;
            _bioText = _bioStatus;
            for (int i = 0; i < _bio.Count && i < _vm.Bio.Count; i++)
            {
                var row = _vm.Bio[i];
                _bio[i].label.text = row.LabelText;
                _bio[i].value.text = row.ValueText;
                var tint = row.Warning ? Tokens.DangerText : Tokens.SuccessText;
                if (sameBio) _bio[i].bar.SetSmooth(row.Value / 100f, tint);
                else _bio[i].bar.Set(row.Value / 100f, tint);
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
