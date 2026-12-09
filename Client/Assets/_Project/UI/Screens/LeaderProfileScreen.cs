using System.Collections.Generic;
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
    /// Hồ sơ thủ lĩnh, mẫu K4 (S26, H03 §8, UX08 B8, wireframe W23). Thanh trên: ‹ · "Thủ lĩnh" · ×. Trái ảnh thủ lĩnh
    /// 248 × 312 (giữ chỗ); giữa cột tab dọc 132 × 56 Hồ sơ · Danh hiệu · Lịch sử; phải nội dung cuộn. Hồ sơ: tên, danh
    /// hiệu đang đeo, cấp + thanh EXP, lưới 2 × 2, mã người chơi rút gọn + sao chép, chip "Xem như người khác thấy".
    /// Đổi tên, đeo/nhận danh hiệu và nút Tiến trình (S54) chưa hiện vì chưa có thao tác/màn.
    /// </summary>
    public sealed class LeaderProfileScreen : ViewBase
    {
        const float PortraitW = 248, PortraitH = 312, TabW = 132, TabH = 56, TitleW = 160, TitleH = 88;

        ScreenChrome _chrome;
        RectTransform _content;
        readonly List<UiButton> _tabs = new List<UiButton>();
        string _tab = "profile";
        bool _public;
        string _signature;
        LeaderScreenVM _vm;

        protected override void Build()
        {
            _tab = Link.Arg("tab") ?? "profile";
            _chrome = ScreenChrome.Build((RectTransform)transform, "leader", Ctx.Root);
            // S54 Tiến trình Nhà chính (mở từ Nhiệm vụ và Hồ sơ thủ lĩnh, UX02).
            var progress = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.progress.open"), "leader.progress");
            Ui.FitWidth(progress, 96);
            progress.Clicked += () => Ctx.Root.Open("progress");

            var portrait = Ui.Skinned(_chrome.Body, "Portrait", "portrait.leader." + (Ctx.State.Account.LeaderModel ?? "m"),
                Tokens.Hex("#4F7C93"), Tokens.RadiusL);
            Ui.Place(portrait.rectTransform, Ui.TopLeft, Vector2.zero, new Vector2(PortraitW, PortraitH));
            UxId.Tag(portrait.gameObject, "leader.portrait");

            var tabs = Ui.Node("Tabs", _chrome.Body);
            Ui.Place(tabs, Ui.TopLeft, new Vector2(PortraitW + Tokens.Space2, 0), new Vector2(TabW, LeaderPresenter.Tabs.Length * (TabH + Tokens.Space1)));
            Ui.Column(tabs, Tokens.Space1);
            foreach (var t in LeaderPresenter.Tabs)
            {
                var b = Ui.Button(tabs, ButtonKind.Flat, Loc.Get("ui.leader.tab." + t), "leader.tab." + t, new Vector2(TabW, TabH));
                Ui.Size(b, TabW, TabH);
                string id = t;
                b.Clicked += () =>
                {
                    if (id == _tab) return;
                    _tab = id;
                    _signature = null;
                    Refresh();
                };
                _tabs.Add(b);
            }

            var area = Ui.Node("Content", _chrome.Body);
            Ui.Stretch(area, PortraitW + TabW + 2 * Tokens.Space2 + Tokens.Space2, 0, 0, 0);
            _content = Ui.ScrollV(area, Tokens.Space2, out _);
        }

        public override void Refresh()
        {
            _vm = LeaderPresenter.Screen(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.TitleText;
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].SetSelected(LeaderPresenter.Tabs[i] == _tab);
            string sig = _tab + _public + _vm.NameText + _vm.LevelText + _vm.XpText + _vm.EquippedTitleText + _vm.TitlesHeadText + _vm.Stats[0].ValueText + _vm.Stats[3].ValueText;
            if (sig == _signature) return;
            _signature = sig;
            Pve.Clear(_content);
            if (_tab == "titles") BuildTitles();
            else if (_tab == "history") BuildHistory();
            else BuildProfile();
        }

        void BuildProfile()
        {
            var name = Ui.Text(_content, "Name", _vm.NameText, Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(name.gameObject, "leader.name");
            var title = Ui.Text(_content, "Title", _vm.EquippedTitleText, Tokens.TypeBody, Tokens.BrandPrimary);
            UxId.Tag(title.gameObject, "leader.equipped_title");

            var lvRow = Ui.Node("Level", _content);
            Ui.Row(lvRow, Tokens.Space3);
            Ui.Size(lvRow, null, 24);
            UxId.Tag(lvRow.gameObject, "leader.xp");
            var lv = Ui.Text(lvRow, "Level", _vm.LevelText, Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(lv, 72, 24);
            var bar = Ui.Bar(lvRow, "Xp", Tokens.BrandPrimary);
            Ui.Size(bar, null, 12, 1);
            bar.Set(_vm.Xp01);
            var xp = Ui.Text(lvRow, "XpText", _vm.XpText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(xp, 104, 24);

            if (!_public)
            {
                // Lưới 2 × 2: số rồng · Nhà chính · Codex · Ngày chơi.
                for (int r = 0; r < 2; r++)
                {
                    var row = Ui.Node("Stats" + r, _content);
                    Ui.Row(row, Tokens.Space2);
                    Ui.Size(row, null, 56);
                    for (int c = 0; c < 2; c++)
                    {
                        var st = _vm.Stats[r * 2 + c];
                        var cell = Ui.Image(row, "Stat", Tokens.BgPanel, Tokens.RadiusM);
                        Ui.Size(cell, null, 56, 1);
                        UxId.Tag(cell.gameObject, "leader.stat");
                        var v = Ui.Text(cell.rectTransform, "Value", st.ValueText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                        Ui.Place(v.rectTransform, Ui.TopLeft, new Vector2(10, -4), new Vector2(150, 28));
                        var l = Ui.Text(cell.rectTransform, "Label", st.LabelText, Tokens.TypeCaption, Tokens.TextSecondary);
                        Ui.Place(l.rectTransform, Ui.BottomLeft, new Vector2(10, 4), new Vector2(150, 18));
                    }
                }

                var idRow = Ui.Node("Uid", _content);
                Ui.Row(idRow, Tokens.Space2);
                Ui.Size(idRow, null, Tokens.TouchMin);
                var id = Ui.Text(idRow, "Id", _vm.UidShortText, Tokens.TypeCaption, Tokens.TextSecondary);
                UxId.Tag(id.gameObject, "leader.uid");
                Ui.Size(id, null, Tokens.TouchMin, 1);
                var copy = Ui.Button(idRow, ButtonKind.Secondary, Loc.Get("ui.leader.copy"), "leader.uid.copy", new Vector2(96, Tokens.TouchMin));
                Ui.Size(copy, 96, Tokens.TouchMin);
                string uid = _vm.Uid;
                copy.Clicked += () =>
                {
                    GUIUtility.systemCopyBuffer = uid;
                    Ctx.Root.Toast(Loc.Get("ui.leader.copied"), ToastKind.Success);
                };
            }

            var toggle = Ui.Button(_content, ButtonKind.Flat, Loc.Get(_public ? "ui.leader.view_self" : "ui.leader.view_public"), "leader.view_public", new Vector2(220, Tokens.TouchMin));
            Ui.Size(toggle, 220, Tokens.TouchMin);
            toggle.SetSelected(_public);
            toggle.Clicked += () =>
            {
                _public = !_public;
                Refresh();
            };
            Ui.Text(_content, "Note", _vm.NoteText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.UpperLeft, true);
        }

        void BuildTitles()
        {
            var head = Ui.Text(_content, "Head", _vm.TitlesHeadText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
            UxId.Tag(head.gameObject, "leader.titles.head");
            RectTransform row = null;
            int n = 0;
            foreach (var t in _vm.Titles)
            {
                if (n++ % 2 == 0)
                {
                    row = Ui.Node("Row", _content);
                    Ui.Row(row, Tokens.Space2);
                    Ui.Size(row, null, TitleH);
                }
                bool locked = t.State == TitleState.Locked;
                var cell = Ui.Image(row, "Title_" + t.AchievementId, locked ? Tokens.BgPanelOpaque : Tokens.BgRaised, Tokens.RadiusM);
                Ui.Size(cell, TitleW, TitleH);
                UxId.Tag(cell.gameObject, t.State == TitleState.Owned ? "leader.title.owned" : t.State == TitleState.Ready ? "leader.title.ready" : "leader.title.locked");
                var rt = cell.rectTransform;
                if (t.Equipped) Ui.Ring(rt, "Equipped", Tokens.BrandPrimary, Tokens.RadiusM, 2);
                var name = Ui.Text(rt, "Name", t.TitleText, Tokens.TypeCaption, locked ? Tokens.TextTertiary : Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                name.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(name.rectTransform, Ui.TopLeft, new Vector2(8, -6), new Vector2(TitleW - 16, 18));
                var cond = Ui.Text(rt, "Condition", t.ConditionText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
                cond.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Place(cond.rectTransform, Ui.TopLeft, new Vector2(8, -26), new Vector2(TitleW - 16, 36));
                var prog = Ui.Text(rt, "Progress", (t.Equipped ? Loc.Get("ui.leader.equipped") + " · " : "") + t.ProgressText, Tokens.TypeCaption,
                    t.State == TitleState.Ready ? Tokens.SuccessText : t.Equipped ? Tokens.BrandPrimary : Tokens.TextSecondary, TextAnchor.MiddleLeft, false, FontStyle.Bold);
                Ui.Place(prog.rectTransform, Ui.BottomLeft, new Vector2(8, 4), new Vector2(TitleW - 16, 18));
                if (t.State == TitleState.Ready)
                {
                    var dot = Ui.Image(rt, "Dot", Tokens.BrandPrimary, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
                }
            }
        }

        void BuildHistory()
        {
            var t = Ui.Text(_content, "Empty", _vm.HistoryEmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(t.gameObject, "leader.history.empty");
        }
    }
}
