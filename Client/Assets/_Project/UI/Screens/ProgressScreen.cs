using System.Text;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Tiến trình Nhà chính, mẫu K3 (S54, H01 §4 hàng <c>progress</c>, H05 §6, D20.41). Trái: thẻ Nhà chính kế
    /// (giá cần/có, thời gian, điều kiện √/✕, việc đang chạy). Phải: Mở khóa ở cấp kế. Nút chính Tới Nhà chính.
    /// Ảnh Nhà chính đứng đầu thẻ. Chỉ đọc, không dự báo kinh tế.
    /// </summary>
    public sealed class ProgressScreen : ViewBase
    {
        const float SideW = 288, ArtSize = 112;

        ScreenChrome _chrome;
        RectTransform _card, _unlocks;
        UiButton _go;
        string _signature;
        ProgressVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "progress", Ctx.Root);

            var left = Ui.Panel(_chrome.Body, "NextHq", Tokens.RadiusL);
            Ui.Stretch(left.rectTransform, 0, SideW + Tokens.Space3, 0, 0);
            UxId.Tag(left.gameObject, "progress.next_hq");
            var area = Ui.Node("Body", left.rectTransform);
            Ui.Stretch(area, 12, 12, 12, 12);
            _card = Ui.ScrollV(area, Tokens.Space2, out _);

            var side = Ui.Panel(_chrome.Body, "Unlocks", Tokens.RadiusL);
            var srt = side.rectTransform;
            srt.anchorMin = new Vector2(1, 0);
            srt.anchorMax = new Vector2(1, 1);
            srt.pivot = new Vector2(1, 0.5f);
            srt.offsetMin = new Vector2(-SideW, 0);
            srt.offsetMax = Vector2.zero;
            UxId.Tag(side.gameObject, "progress.unlocks");
            var sideArea = Ui.Node("Body", srt);
            Ui.Stretch(sideArea, 12, 12, 12, 12);
            _unlocks = Ui.ScrollV(sideArea, Tokens.Space1, out _);

            _go = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "progress.go_hq");
            _go.Clicked += () =>
            {
                var a = _vm?.GoHq;
                if (a == null) return;
                // Đích là panel trên đảo: đóng các màn để về đảo trước (H01 §6).
                Ctx.Root.CloseAllScreens();
                Ctx.Root.Open(a.Target);
            };
        }

        public override void Tick() => Refresh();

        public override void Refresh()
        {
            _vm = ProgressPresenter.Screen(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _chrome.Title.text = _vm.TitleText;
            _go.gameObject.SetActive(_vm.GoHq != null);
            if (_vm.GoHq != null)
            {
                ActionBinder.Apply(_go, _vm.GoHq);
                Ui.FitWidth(_go, 176);
            }

            var sb = new StringBuilder(_vm.CurrentText).Append(_vm.NextText).Append(_vm.JobText).Append(_vm.MaxText);
            foreach (var c in _vm.Cost) sb.Append('|').Append(c.HaveText).Append(c.IsShort);
            foreach (var c in _vm.Conditions) sb.Append('|').Append(c.Text).Append(c.Met);
            foreach (var u in _vm.Unlocks) sb.Append('|').Append(u.Text);
            string sig = sb.ToString();
            if (sig == _signature) return;
            _signature = sig;
            BuildCard();
            BuildUnlocks();
        }

        void BuildCard()
        {
            Pve.Clear(_card);
            // Ảnh Nhà chính cạnh mốc: nhìn là biết đang nói về công trình nào.
            var head = Ui.Node("Head", _card);
            Ui.Row(head, Tokens.Space3);
            var art = BuildingArt.Create(head, BuildingCatalog.Hq, "", false);
            Ui.Size(art, ArtSize, ArtSize);
            UxId.Tag(art.gameObject, "progress.art");
            var titles = Ui.Node("Titles", head);
            Ui.Column(titles, Tokens.Space1);
            Ui.Size(titles, 0, null, 1);
            Ui.Text(titles, "Current", _vm.CurrentText, Tokens.TypeBody, Tokens.TextSecondary, wrap: true);
            if (_vm.MaxText != null)
            {
                var max = Ui.Text(titles, "Max", _vm.MaxText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UxId.Tag(max.gameObject, "progress.max");
                return;
            }
            var next = Ui.Text(titles, "Next", _vm.NextText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
            UxId.Tag(next.gameObject, "progress.next");

            if (_vm.JobText != null)
            {
                var job = Ui.Text(titles, "Job", _vm.JobText, Tokens.TypeBody, Tokens.Info, TextAnchor.UpperLeft, true, FontStyle.Bold);
                UxId.Tag(job.gameObject, "progress.job");
            }
            foreach (var c in _vm.Cost)
            {
                var line = Ui.Node("Cost_" + c.ResourceId, _card);
                Ui.Size(line, null, 24);
                Ui.Row(line, Tokens.Space2);
                var icon = ResourceIcon.Create(line, c.ResourceId, 20);
                Ui.Size(icon, 20, 20);
                // Cần / có; thiếu thì đỏ + ✕, không chỉ dựa vào màu (C-16).
                var t = Ui.Text(line, "Amount", c.NameText + "  " + c.NeedText + " / " + c.HaveText + (c.IsShort ? "  ✕" : "  √"),
                    Tokens.TypeBody, c.IsShort ? Tokens.DangerText : Tokens.TextPrimary, wrap: true);
                Ui.Size(t, null, 24, 1);
                UxId.Tag(line.gameObject, c.IsShort ? "progress.cost.short" : "progress.cost");
            }
            Ui.Text(_card, "Time", _vm.TimeText, Tokens.TypeBody, Tokens.TextSecondary, wrap: true);
            foreach (var (met, text) in _vm.Conditions)
            {
                var t = Ui.Text(_card, "Condition", (met ? "√ " : "✕ ") + text, Tokens.TypeBody, met ? Tokens.SuccessText : Tokens.DangerText, TextAnchor.UpperLeft, true);
                UxId.Tag(t.gameObject, "progress.condition");
            }
        }

        void BuildUnlocks()
        {
            Pve.Clear(_unlocks);
            if (_vm.UnlocksHeadText == null) return;
            Pve.Header(_unlocks, _vm.UnlocksHeadText, null);
            foreach (var (kind, text) in _vm.Unlocks)
            {
                var row = Ui.Image(_unlocks, "Unlock_" + kind, Tokens.BgRaised, Tokens.RadiusM);
                Ui.Size(row, null, 44);
                UxId.Tag(row.gameObject, "progress.unlock");
                Ui.Row(row.rectTransform, Tokens.Space2).padding = new RectOffset(10, 8, 4, 4);
                var icon = Ui.Image(row.rectTransform, "Kind", Color.white);
                string hud = kind == "dragon" ? "dragons" : kind == "pve" ? "pve" : kind == "island" ? "world" : "build";
                icon.sprite = Skin.Sprite("icon.hud." + hud) ?? SpriteFactory.HudIcon(hud);
                icon.preserveAspect = true;
                if (icon.sprite == null) icon.color = Color.clear;
                Ui.Size(icon, 24, 24);
                var t = Ui.Text(row.rectTransform, "Text", text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                Ui.Size(t, null, 36, 1);
            }
        }
    }
}
