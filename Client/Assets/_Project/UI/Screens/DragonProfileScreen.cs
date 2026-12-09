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
        Text _foodBalance;
        UiButton _modeToggle;
        UiButton _feed;
        RectTransform _tabColumn;
        RectTransform _content;
        readonly List<UiButton> _tabButtons = new List<UiButton>();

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
            if (Ctx.State.Dragon(_dragonId) == null && Ctx.State.Dragons.Count > 0) _dragonId = Ctx.State.Dragons[0].Id;
            _advanced = Ctx.State.Account.TutorialDone && PlayerPrefs.GetString(PrefKey, "simple") == "advanced";
            string tab = Link.Arg("tab");
            if (tab != null && System.Array.IndexOf(Tabs, tab) >= 0)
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
            Ui.Place(_tabColumn, Ui.TopLeft, new Vector2(248 + Tokens.Space4, 0), new Vector2(132, Tabs.Length * Tokens.TabHeight));
            Ui.Column(_tabColumn, 0);
            UxId.Tag(_tabColumn.gameObject, "dprof.tabs");
            foreach (var t in Tabs)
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

            _feed = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "dprof.ov.feed");
            _feed.Clicked += () => ActionBinder.Run(Ctx, _vm?.Feed);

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
            var frame = Ui.Image(col, "Frame", Tokens.BgRaised, Tokens.RadiusL);
            Ui.Stretch(frame.rectTransform);
            _portrait = Ui.Image(col, "Portrait", Tokens.BgPanel, 0);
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
            var order = DragonListScreen.SessionOrder.Count > 0
                ? DragonListScreen.SessionOrder
                : Ctx.State.Dragons.ConvertAll(d => d.Id);
            if (order.Count == 0) return;
            int i = Mathf.Max(0, order.IndexOf(_dragonId));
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
            var d = Ctx.State.Dragon(_dragonId);
            if (d == null)
            {
                // H01 §6 luật 1: đối tượng không còn → về màn cha, không mở màn trống.
                Ctx.Root.Back();
                return;
            }
            var lang = Loc.Current;
            _vm = DragonPresenter.Profile(Ctx.State, d, Ctx.Now, lang, Ctx.Rules);
            _chrome.Title.text = _vm.Card.NameText;
            _foodBalance.text = Fmt.Number(Ctx.State.Balance("food"), NumberStyle.Hud, lang);
            if (_modeToggle != null)
            {
                _modeToggle.SetLabel(Loc.Get(_advanced ? "ui.dprof.mode.simple" : "ui.dprof.mode.advanced", lang));
                Ui.FitWidth(_modeToggle, 120);
            }

            _tabColumn.gameObject.SetActive(_advanced);
            for (int i = 0; i < Tabs.Length; i++) _tabButtons[i].SetSelected(Tabs[i] == _tab);
            float left = 248 + Tokens.Space4 + (_advanced ? 132 + Tokens.Space4 : 0);
            Ui.Stretch(_content, left, 0, 0, Tokens.TouchPrimary + Tokens.Space2);

            string key = _dragonId + "|" + _advanced + "|" + _tab + "|" + lang;
            if (key != _builtFor)
            {
                _builtFor = key;
                BuildContent();
                Ctx.Portraits.Request(new PortraitRecipe
                {
                    SpeciesId = d.SpeciesId, Element = d.ElementPrimary, Rarity = d.Rarity, SizePx = 256,
                }, _portrait, urgent: true);
            }

            _feed.gameObject.SetActive(_tab == "overview");
            ActionBinder.Apply(_feed, _vm.Feed);
            Ui.FitWidth(_feed, 176);
            BindOverview();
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

            if (_tab != "overview")
            {
                var note = Ui.Text(list, "Skeleton", Loc.Get("ui.dprof.tab_skeleton"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                UxId.Tag(note.gameObject, "dprof." + _tab);
                // Lối vào các màn đã dựng: Kỹ năng (S34) từ tab Kỹ năng, Lai tạo (S37) từ tab Gen (dprof.gen.breed).
                if (_tab == "skills" || _tab == "genes" || _tab == "gear")
                {
                    var d = Ctx.State.Dragon(_dragonId);
                    bool skills = _tab == "skills", gear = _tab == "gear";
                    var go = Ui.Button(list, ButtonKind.Secondary, Loc.Get(gear ? "ui.gear.open" : skills ? "ui.skills.open" : "ui.dprof.breed"),
                        gear ? "dprof.gear.open" : skills ? "dprof.sk.open" : "dprof.gen.breed");
                    Ui.Size(go, 200, Tokens.TouchMin);
                    string reason = skills || gear || d == null ? null : BreedPresenter.Reason(d, Ctx.Now, Loc.Current);
                    go.SetEnabled(reason == null, reason);
                    string target = gear ? "gear?id=" + _dragonId : skills ? "skills?id=" + _dragonId : "breed?a=" + _dragonId;
                    go.Clicked += () => Ctx.Root.Open(target);
                }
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
                var sk = Ui.Image(_statsSkeleton, "Block", Tokens.Hex("#3A4A57"), Tokens.RadiusS);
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
            _task.text = _vm.TaskText;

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
