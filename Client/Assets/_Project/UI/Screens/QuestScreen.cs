using System.Collections.Generic;
using System.Text;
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
    /// Nhiệm vụ, mẫu K3 (S50, H05 §5, UX08 E1). Thanh trên: ‹ · "Nhiệm vụ" · Nhận tất cả ({n}) (48, ẩn khi &lt; 2) · ×.
    /// Tab Chính · Ngày · Tuần (chấm khi có cái nhận), "Làm mới sau {t}" cạnh tab; tab Ngày/Tuần có thanh mốc C-10.
    /// Danh sách dòng 72: biểu tượng loại · mô tả + thanh "a/b" · tối đa 3 thưởng · Nhận (64) / Đi tới (48) / Đã nhận.
    /// Deeplink: <c>quest?tab=main|daily|weekly</c>.
    /// </summary>
    public sealed class QuestScreen : ViewBase
    {
        const float RowH = 72;

        ScreenChrome _chrome;
        UiButton _claimAll;
        RectTransform _tabs, _points, _list;
        Text _reset;
        QuestTab _tab;
        string _signature;
        QuestScreenVM _vm;

        static readonly Dictionary<string, string> KindColors = new Dictionary<string, string>
        {
            { "collect", "#9CBF4E" }, { "build", "#C0563B" }, { "dragon", "#7E5BB5" }, { "pve", "#D9573B" }, { "other", "#4F7C93" },
        };

        protected override void Build()
        {
            _tab = QuestPresenter.ParseTab(Link.Arg("tab"));
            _chrome = ScreenChrome.Build((RectTransform)transform, "quest", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.quest.title");
            _claimAll = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, "", "quest.claim_all");
            _claimAll.Clicked += ClaimAll;
            // S54 Tiến trình Nhà chính (mở từ Nhiệm vụ và Hồ sơ thủ lĩnh, UX02).
            var progress = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.progress.open"), "quest.progress");
            Ui.FitWidth(progress, 96);
            progress.Clicked += () => Ctx.Root.Open("progress");

            var tabsRow = Ui.Node("TabsRow", _chrome.Body);
            tabsRow.anchorMin = new Vector2(0, 1);
            tabsRow.anchorMax = new Vector2(1, 1);
            tabsRow.pivot = new Vector2(0.5f, 1);
            tabsRow.sizeDelta = new Vector2(0, Tokens.TabHeight);
            Ui.Row(tabsRow, Tokens.Space2);
            _tabs = Ui.Node("Tabs", tabsRow);
            Ui.Row(_tabs, Tokens.Space2);
            Ui.Size(_tabs, null, Tokens.TabHeight, 0);
            UxId.Tag(_tabs.gameObject, "quest.tabs");
            _reset = Ui.Text(tabsRow, "Reset", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            UxId.Tag(_reset.gameObject, "quest.reset");
            Ui.Size(_reset, null, 24, 1);

            _points = Ui.Node("Points", _chrome.Body);
            _points.anchorMin = new Vector2(0, 1);
            _points.anchorMax = new Vector2(1, 1);
            _points.pivot = new Vector2(0.5f, 1);
            _points.sizeDelta = new Vector2(0, 48);
            _points.anchoredPosition = new Vector2(0, -(Tokens.TabHeight + Tokens.Space2));
            UxId.Tag(_points.gameObject, "quest.points");
            Ui.Row(_points, Tokens.Space3).padding = new RectOffset(4, 0, 0, 0);

            var area = Ui.Node("List", _chrome.Body);
            Ui.Stretch(area, 0, 0, Tokens.TabHeight + Tokens.Space2, 0);
            _list = Ui.ScrollV(area, Tokens.Space2, out _);
        }

        public override void Tick()
        {
            // Đếm ngược làm mới đổi mỗi giây; danh sách chỉ dựng lại khi chữ ký đổi.
            Refresh();
        }

        public override void Refresh()
        {
            _vm = QuestPresenter.Screen(Ctx.State, _tab, Ctx.Now, Loc.Current, Ctx.Rules);
            _reset.text = _vm.ResetText ?? "";

            _claimAll.gameObject.SetActive(_vm.ClaimAll != null);
            if (_vm.ClaimAll != null)
            {
                ActionBinder.Apply(_claimAll, _vm.ClaimAll);
                Ui.FitWidth(_claimAll, 160);
            }

            string sig = Signature(_vm);
            if (sig == _signature) return;
            _signature = sig;

            Clear(_tabs);
            float tabsW = 0;
            foreach (var t in _vm.Tabs)
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "quest.tab." + t.Id);
                Ui.FitWidth(b, 96);
                tabsW += ((RectTransform)b.transform).sizeDelta.x + Tokens.Space2;
                b.SetSelected(t.Selected);
                if (t.Dot)
                {
                    var dot = Ui.Image(b.transform, "Dot", Tokens.BrandPrimary, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
                }
                var tab = QuestPresenter.ParseTab(t.Id);
                b.Clicked += () =>
                {
                    if (_tab == tab) return;
                    _tab = tab;
                    _signature = null;
                    Refresh();
                };
            }
            // Tab thứ tư "Hành trình" mở màn story (S27 §1); chấm khi có nhiệm vụ hành trình nhận được.
            var story = Ui.Button(_tabs, ButtonKind.Flat, Loc.Get("ui.quest.tab.story"), "quest.tab.story");
            Ui.FitWidth(story, 96);
            tabsW += ((RectTransform)story.transform).sizeDelta.x + Tokens.Space2;
            if (StoryPresenter.ClaimableCount(Ctx.State, Ctx.Rules.Story) > 0)
            {
                var dot = Ui.Image(story.transform, "Dot", Tokens.BrandPrimary, 5);
                Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
            }
            story.Clicked += () => Ctx.Root.Open("story");
            Ui.Size(_tabs, tabsW, Tokens.TabHeight, 0);

            BuildPoints(_vm.Points);
            var listRt = (RectTransform)_list.parent.parent; // List area
            float top = Tokens.TabHeight + Tokens.Space2 + (_vm.Points != null ? 48 + Tokens.Space2 : 0);
            listRt.offsetMax = new Vector2(listRt.offsetMax.x, -top);

            Clear(_list);
            if (_vm.EmptyText != null)
            {
                var empty = Ui.Text(_list, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Size(empty, null, RowH);
            }
            foreach (var r in _vm.Rows) AddRow(r);
        }

        static string Signature(QuestScreenVM vm)
        {
            var sb = new StringBuilder(vm.Tab.ToString());
            foreach (var t in vm.Tabs) sb.Append('|').Append(t.LabelText).Append(t.Dot);
            if (vm.Points != null)
                sb.Append('|').Append(vm.Points.Text).Append(vm.Points.ChestState).Append(vm.Points.Chest?.Pending).Append(vm.Points.Chest?.Enabled);
            foreach (var r in vm.Rows)
                sb.Append('|').Append(r.QuestId).Append(r.State).Append(r.ProgressText).Append(r.Claim?.Pending).Append(r.Claim?.Enabled)
                    .Append(r.NameText);
            return sb.ToString();
        }

        static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var child = rt.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void BuildPoints(QuestPointsVM p)
        {
            Clear(_points);
            _points.gameObject.SetActive(p != null);
            if (p == null) return;
            var text = Ui.Text(_points, "Text", p.Text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Size(text, 220, 24);
            var barHost = Ui.Node("BarHost", _points);
            Ui.Size(barHost, null, 12, 1);
            var bar = Ui.Bar(barHost, "Bar", Tokens.BrandPrimary, 12);
            Ui.Stretch((RectTransform)bar.transform);
            bar.Set(p.Value01);
            foreach (var m in p.Marks)
            {
                // Vạch mốc trên thanh (C-10).
                var mark = Ui.Image(barHost, "Mark", Tokens.TextPrimary, 0);
                var rt = mark.rectTransform;
                rt.anchorMin = new Vector2(m, 0);
                rt.anchorMax = new Vector2(m, 1);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(2, 8);
                rt.anchoredPosition = Vector2.zero;
            }
            if (p.Chest != null)
            {
                var chest = Ui.Button(_points, ButtonKind.Secondary, p.Chest.LabelText, "quest.points.chest");
                ActionBinder.Apply(chest, p.Chest);
                UxId.Tag(chest.gameObject, "quest.points.chest");
                if (p.ChestState == QuestRowState.Claimed) chest.SetLabel(Loc.Get("ui.quest.claimed"));
                Ui.FitWidth(chest, 128);
                var a = p.Chest;
                chest.Clicked += () => ActionBinder.Run(Ctx, a);
            }
        }

        void AddRow(QuestRowVM r)
        {
            bool dim = r.State == QuestRowState.Claimed || r.State == QuestRowState.Locked;
            var row = Ui.Image(_list, "Row_" + r.QuestId, Tokens.BgRaised, Tokens.RadiusM);
            Ui.Size(row, null, RowH);
            UxId.Tag(row.gameObject, "quest.row");
            var rt = row.rectTransform;

            // Trái: biểu tượng loại (khối màu giữ chỗ).
            var kind = KindColors.TryGetValue(r.Kind ?? "other", out var hex) ? Tokens.Pal("quest." + (r.Kind ?? "other"), hex) : Tokens.BgPanelOpaque;
            var icon = Ui.Image(rt, "Kind", dim ? Color.Lerp(kind, Tokens.BgPanelOpaque, 0.6f) : kind, 12);
            Ui.Place(icon.rectTransform, Ui.MiddleLeft, new Vector2(12, 0), new Vector2(48, 48));

            // Phải: nút theo trạng thái.
            float rightW = 0;
            if (r.Claim != null)
            {
                var claim = Ui.Button(rt, ButtonKind.Primary, r.Claim.LabelText, "quest.row.claim");
                ActionBinder.Apply(claim, r.Claim);
                Ui.FitWidth(claim, 112);
                var size = ((RectTransform)claim.transform).sizeDelta;
                Ui.Place((RectTransform)claim.transform, Ui.MiddleRight, new Vector2(-4, 0), size);
                rightW = size.x + 8;
                var a = r.Claim;
                claim.Clicked += () => ActionBinder.Run(Ctx, a);
            }
            else if (r.Go != null)
            {
                var go = Ui.Button(rt, ButtonKind.Secondary, r.Go.LabelText, "quest.row.go");
                Ui.FitWidth(go, 112);
                var size = ((RectTransform)go.transform).sizeDelta;
                Ui.Place((RectTransform)go.transform, Ui.MiddleRight, new Vector2(-12, 0), size);
                rightW = size.x + 16;
                string target = r.Go.Target;
                go.Clicked += () => GoTo(target);
            }
            else
            {
                string label = r.State == QuestRowState.Claimed ? Loc.Get("ui.quest.claimed") : r.LockText ?? "";
                var t = Ui.Text(rt, "State", label, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight, true);
                Ui.Place(t.rectTransform, Ui.MiddleRight, new Vector2(-12, 0), new Vector2(120, 40));
                rightW = 136;
            }

            // Phải-giữa: tối đa 3 thưởng + "+n".
            var rewards = Ui.Node("Rewards", rt);
            Ui.Row(rewards, Tokens.Space2, TextAnchor.MiddleRight);
            float rw = r.Rewards.Count * 64 + (r.MoreRewardsText != null ? 28 : 0);
            Ui.Place(rewards, Ui.MiddleRight, new Vector2(-rightW, 0), new Vector2(rw, 40));
            foreach (var w in r.Rewards) AddReward(rewards, w, dim);
            if (r.MoreRewardsText != null)
            {
                var more = Ui.Text(rewards, "More", r.MoreRewardsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                Ui.Size(more, 24, 24);
            }

            // Giữa: tên, mô tả (một dòng), thanh "a/b".
            var mid = Ui.Node("Text", rt);
            mid.anchorMin = new Vector2(0, 0);
            mid.anchorMax = new Vector2(1, 1);
            mid.offsetMin = new Vector2(72, 6);
            mid.offsetMax = new Vector2(-(rightW + rw + 8), -6);
            Ui.Column(mid, 2);
            var name = Ui.Text(mid, "Name", r.NameText, Tokens.TypeBody, dim ? Tokens.TextSecondary : Tokens.TextPrimary,
                TextAnchor.MiddleLeft, false, FontStyle.Bold);
            Ui.Size(name, null, 22);
            if (r.DescText != null)
            {
                var desc = Ui.Text(mid, "Desc", r.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft);
                desc.horizontalOverflow = HorizontalWrapMode.Wrap;
                desc.verticalOverflow = VerticalWrapMode.Truncate;
                Ui.Size(desc, null, 16);
            }
            var progress = Ui.Node("Progress", mid);
            Ui.Row(progress, Tokens.Space2);
            Ui.Size(progress, null, 16);
            var bar = Ui.Bar(progress, "Bar", r.State == QuestRowState.Claimable ? Tokens.SuccessText : Tokens.BrandPrimary, 8);
            Ui.Size(bar, null, 8, 1);
            bar.Set(r.Progress01);
            var pt = Ui.Text(progress, "Value", r.ProgressText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(pt, 96, 16);
        }

        internal static void AddReward(RectTransform parent, RewardVM w, bool dim)
        {
            var cell = Ui.Node("Reward_" + w.Id, parent);
            Ui.Size(cell, 56, 40);
            if (w.IsResource)
            {
                var icon = ResourceIcon.Create(cell, w.Id, 22);
                Ui.Place(icon, Ui.TopCenter, Vector2.zero, new Vector2(22, 22));
            }
            else
            {
                var chip = Ui.Image(cell, "Chip", dim ? Tokens.BgPanelOpaque : Tokens.Placeholder, 6);
                Ui.Place(chip.rectTransform, Ui.TopCenter, Vector2.zero, new Vector2(28, 22));
                var t = Ui.Text(chip.rectTransform, "Initial", w.Initial ?? "", Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(t.rectTransform);
            }
            var amount = Ui.Text(cell, "Amount", w.AmountText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.LowerCenter);
            Ui.Place(amount.rectTransform, Ui.BottomCenter, Vector2.zero, new Vector2(56, 16));
        }

        /// <summary>UI_quest_track: chỉ điều hướng. Đích là panel đảo thì đóng các màn để về đảo trước (H01 §6).</summary>
        void GoTo(string target)
        {
            Ctx.Root.CloseAllScreens();
            Ctx.Root.Open(target);
        }

        /// <summary>
        /// Nhận tất cả: gửi lần lượt từng nhiệm vụ nhận được trong tab (S50 §4), gộp một thông báo; một dòng lỗi
        /// không chặn các dòng khác.
        /// </summary>
        void ClaimAll()
        {
            if (_vm == null || _vm.ClaimAll == null) return;
            var rows = new List<ActionVM>();
            foreach (var r in _vm.Rows) if (r.Claim != null && r.Claim.Enabled) rows.Add(r.Claim);
            if (_vm.Points?.Chest != null && _vm.Points.ChestState == QuestRowState.Claimable) rows.Add(_vm.Points.Chest);
            int ok = 0, failed = 0;
            // Mỗi lúc chỉ một thao tác chưa có kết quả: gửi nối tiếp, dòng sau đi khi dòng trước có biên nhận.
            void Next(int i)
            {
                if (i >= rows.Count)
                {
                    if (ok + failed == 0) return;
                    if (failed == 0) Ctx.Root.Toast(Loc.Format("ui.toast.quest_claimed_n", ("n", ok.ToString())), ToastKind.Success);
                    else Ctx.Root.Toast(Loc.Format("ui.toast.quest_claimed_some", ("n", ok.ToString()), ("m", failed.ToString())), ToastKind.Info);
                    return;
                }
                var a = rows[i];
                bool sent = Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
                {
                    if (r.Accepted) ok++;
                    else failed++;
                    Next(i + 1);
                }, a.Payload);
                if (!sent) Next(rows.Count);
            }
            Next(0);
        }
    }
}
