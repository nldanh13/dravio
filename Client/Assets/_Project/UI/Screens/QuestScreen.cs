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
        const float RowH = 72, RewardColW = 132;
        /// <summary>Ô thưởng trong dòng nhiệm vụ hẹp hơn ô chung (56) để ba ô vừa một cột; số dài thì ô tự nới.</summary>
        const float RewardCellW = 44, ActionW = 104;

        ScreenChrome _chrome;
        UiButton _claimAll;
        RectTransform _tabs, _points, _list;
        Text _reset;
        QuestTab _tab;
        // Tab "Việc cần làm" (gộp từ nút riêng trên đảo, Duy Anh chốt 22/12): chỉ ở lớp giao diện, không phải QuestTab.
        bool _todo;
        TodoVM _todoVm;
        string _signature;
        QuestScreenVM _vm;
        readonly List<RectTransform> _rewardCols = new List<RectTransform>();

        static readonly Dictionary<string, string> KindColors = new Dictionary<string, string>
        {
            { "collect", "#9CBF4E" }, { "build", "#C0563B" }, { "dragon", "#7E5BB5" }, { "pve", "#D9573B" }, { "other", "#4F7C93" },
        };

        protected override void Build()
        {
            _todo = Link.Arg("tab") == "todo";
            _tab = QuestPresenter.ParseTab(_todo ? null : Link.Arg("tab"));
            _chrome = ScreenChrome.Build((RectTransform)transform, "quest", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.quest.title");
            // Nhận tất cả là nút chính duy nhất của màn: vàng mật ong, thanh mảnh trên thanh đầu.
            _claimAll = Ui.Button(_chrome.TopRight, ButtonKind.Primary, "", "quest.claim_all");
            BottomCard.Slim(_claimAll, 6);
            _claimAll.Clicked += ClaimAll;
            // S54 Tiến trình Nhà chính (mở từ Nhiệm vụ và Hồ sơ thủ lĩnh, UX02).
            var progress = Ui.Button(_chrome.TopRight, ButtonKind.Secondary, Loc.Get("ui.progress.open"), "quest.progress");
            Ui.FitWidth(progress, 96);
            progress.Clicked += () => Ctx.Root.Open("progress");

            var content = Ui.ScrollV(_chrome.Body, Tokens.Space2, out _);
            // Đệm đáy 16 dp: thẻ cuối không sát mép khi cuộn hết.
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 16);
            _tabs = Ui.Node("Tabs", content);
            Ui.WrapRow(_tabs, Tokens.Space2);
            UxId.Tag(_tabs.gameObject, "quest.tabs");
            _reset = Ui.Text(content, "Reset", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_reset.gameObject, "quest.reset");
            Ui.Size(_reset, null, 24);
            _points = Ui.Node("Points", content);
            UxId.Tag(_points.gameObject, "quest.points");
            Ui.Column(_points, Tokens.Space2);
            _list = Ui.Node("List", content);
            Ui.Column(_list, Tokens.Space2);
        }

        public override void Tick()
        {
            // Đếm ngược làm mới đổi mỗi giây; danh sách chỉ dựng lại khi chữ ký đổi.
            Refresh();
        }

        public override void Refresh()
        {
            _vm = QuestPresenter.Screen(Ctx.State, _tab, Ctx.Now, Loc.Current, Ctx.Rules);
            _todoVm = IslandPresenter.Todo(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules);
            _reset.text = _todo ? "" : _vm.ResetText ?? "";
            _reset.gameObject.SetActive(!_todo && !string.IsNullOrEmpty(_vm.ResetText)); // không chừa dòng trống dưới tab

            _claimAll.gameObject.SetActive(!_todo && _vm.ClaimAll != null);
            if (!_todo && _vm.ClaimAll != null)
            {
                ActionBinder.Apply(_claimAll, _vm.ClaimAll);
                Ui.FitWidth(_claimAll, 160);
            }

            string sig = (_todo ? "todo|" : "") + Signature(_vm) + TodoSignature(_todoVm);
            if (sig == _signature) return;
            _signature = sig;

            Clear(_tabs);
            // Tab đầu: Việc cần làm (thu hoạch, cho ăn…); chấm khi còn việc.
            var todoTab = Ui.Button(_tabs, ButtonKind.Flat, Loc.Get("ui.todo.title"), "quest.tab.todo");
            Ui.FitWidth(todoTab, 96);
            BottomCard.Slim(todoTab, 5); // tab nhìn cao 38, vùng chạm 48
            todoTab.SetSelected(_todo);
            if (_todoVm.Rows.Count > 0)
            {
                var dot = Ui.Image(todoTab.transform, "Dot", Tokens.DangerBg, 5);
                Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
            }
            todoTab.Clicked += () =>
            {
                if (_todo) return;
                _todo = true;
                _signature = null;
                Refresh();
            };
            foreach (var t in _vm.Tabs)
            {
                var b = Ui.Button(_tabs, ButtonKind.Flat, t.LabelText, "quest.tab." + t.Id);
                Ui.FitWidth(b, 96);
                BottomCard.Slim(b, 5);
                b.SetSelected(!_todo && t.Selected);
                if (t.Dot)
                {
                    var dot = Ui.Image(b.transform, "Dot", Tokens.DangerBg, 5);
                    Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
                }
                var tab = QuestPresenter.ParseTab(t.Id);
                b.Clicked += () =>
                {
                    if (!_todo && _tab == tab) return;
                    _todo = false;
                    _tab = tab;
                    _signature = null;
                    Refresh();
                };
            }
            // Tab thứ tư "Hành trình" mở màn story (S27 §1); chấm khi có nhiệm vụ hành trình nhận được.
            var story = Ui.Button(_tabs, ButtonKind.Flat, Loc.Get("ui.quest.tab.story"), "quest.tab.story");
            story.SetSelected(false);
            Ui.FitWidth(story, 96);
            BottomCard.Slim(story, 5);
            if (StoryPresenter.ClaimableCount(Ctx.State, Ctx.Rules.Story) > 0)
            {
                var dot = Ui.Image(story.transform, "Dot", Tokens.DangerBg, 5);
                Ui.Place(dot.rectTransform, Ui.TopRight, new Vector2(-8, -8), new Vector2(10, 10));
            }
            story.Clicked += () => Ctx.Root.Open("story");

            Clear(_list);
            if (_todo)
            {
                BuildPoints(null);
                if (_todoVm.Rows.Count == 0)
                {
                    var none = Ui.Text(_list, "Empty", _todoVm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                    UxId.Tag(none.gameObject, "todo.empty");
                    Ui.Size(none, null, RowH);
                }
                foreach (var r in _todoVm.Rows) TodoPanel.AddRow(_list, r, Ctx);
                return;
            }

            BuildPoints(_vm.Points);
            if (_vm.EmptyText != null)
            {
                var empty = Ui.Text(_list, "Empty", _vm.EmptyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
                Ui.Size(empty, null, RowH);
            }
            _rewardCols.Clear();
            float rewardWidth = RewardColW;
            foreach (var r in _vm.Rows) rewardWidth = Mathf.Max(rewardWidth, AddRow(r));
            // Cột thưởng rộng theo dòng dài nhất: mọi dòng vẫn thẳng hàng và icon cuối không chui xuống dưới nút Nhận.
            foreach (var column in _rewardCols) Ui.Size(column, rewardWidth, null);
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

        static string TodoSignature(TodoVM vm)
        {
            var sb = new StringBuilder("|todo");
            foreach (var r in vm.Rows) sb.Append('|').Append(r.UxId).Append(r.Text).Append(r.Action.Enabled).Append(r.Action.Pending);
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
            var text = Ui.Text(_points, "Text", p.Text, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(text, null, 24);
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
                chest.Clicked += () => ActionBinder.Run(Ctx, a, source: chest);
            }
        }

        /// <summary>Dựng một dòng; trả về bề rộng thật mà các ô thưởng của dòng cần.</summary>
        float AddRow(QuestRowVM r)
        {
            bool dim = r.State == QuestRowState.Claimed || r.State == QuestRowState.Locked;
            var row = Ui.Image(_list, "Row_" + r.QuestId, Tokens.BgRaised, Tokens.RadiusM);
            Ui.Size(row, null, RowH);
            UxId.Tag(row.gameObject, "quest.row");
            var rt = row.rectTransform;
            // Một hàng: loại · nội dung + thanh · thưởng · nút (S50 §3); chữ phóng to thì xếp dọc.
            bool beside = DisplaySettings.TextScale <= 1.3f;
            if (beside) Ui.Row(rt, Tokens.Space3).padding = new RectOffset(12, 12, 6, 6);
            else Ui.Column(rt, Tokens.Space1).padding = new RectOffset(12, 12, 8, 8);

            // Xếp dọc thì hình và nội dung vẫn chung một hàng, hình không bị kéo rộng.
            var main = rt;
            if (!beside)
            {
                main = Ui.Node("Main", rt);
                Ui.Row(main, Tokens.Space3);
            }
            var icon = KindIcon(main, r.Kind ?? "other", dim);
            Ui.Size(icon, 44, 44);
            var middle = Ui.Node("Content", main);
            Ui.Column(middle, 2);
            Ui.Le(middle).flexibleWidth = 1;
            var name = Ui.Text(middle, "Name", r.NameText, Tokens.TypeBody, dim ? Tokens.TextSecondary : Tokens.TextPrimary,
                TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(name, null, 22);
            if (r.DescText != null)
            {
                var desc = Ui.Text(middle, "Desc", r.DescText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(desc, null, 16);
            }
            var progress = Ui.Node("Progress", middle);
            Ui.Row(progress, Tokens.Space2);
            Ui.Size(progress, null, 16);
            var bar = Ui.Bar(progress, "Bar", r.State == QuestRowState.Claimable ? Tokens.SuccessText : Tokens.BrandPrimary, 10);
            Ui.Size(bar, null, 10, 1);
            bar.Set(r.Progress01);
            var pt = Ui.Text(progress, "Value", r.ProgressText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Size(pt, Mathf.Max(48, pt.preferredWidth), 16);

            var foot = rt;
            var rewards = Ui.Node("Rewards", foot);
            // Cột thưởng rộng bằng nhau ở mọi thẻ (đặc tả 22/12: tên+thanh · thưởng · nút); Refresh chốt bề rộng.
            if (beside) { Ui.Row(rewards, 0, TextAnchor.MiddleCenter); _rewardCols.Add(rewards); }
            else Ui.WrapRow(rewards, Tokens.Space2);
            float rewardWidth = 0;
            foreach (var w in r.Rewards) rewardWidth += AddReward(rewards, w, dim, beside ? RewardCellW : 56);
            if (r.MoreRewardsText != null)
            {
                var more = Ui.Text(rewards, "More", r.MoreRewardsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleCenter);
                float moreWidth = Mathf.Max(24, more.preferredWidth);
                Ui.Size(more, moreWidth, 24);
                rewardWidth += moreWidth;
            }
            if (r.Claim != null)
            {
                // Một nút vàng mỗi màn: khi đã có "Nhận tất cả" thì nút Nhận từng dòng là viên kem.
                bool primary = _vm.ClaimAll == null;
                var claim = Ui.Button(foot, primary ? ButtonKind.Primary : ButtonKind.Secondary, r.Claim.LabelText, "quest.row.claim");
                ActionBinder.Apply(claim, r.Claim);
                Ui.FitWidth(claim, ActionW);
                Ui.Size(claim, beside ? ActionW : (float?)null, primary ? Tokens.TouchPrimary : Tokens.TouchMin);
                BottomCard.Slim(claim, primary ? 6 : 3);
                var action = r.Claim;
                claim.Clicked += () => ActionBinder.Run(Ctx, action, source: claim);
            }
            else if (r.Go != null)
            {
                var go = Ui.Button(foot, ButtonKind.Secondary, r.Go.LabelText, "quest.row.go");
                Ui.Size(go, beside ? ActionW : (float?)null, Tokens.TouchMin);
                BottomCard.Slim(go, 3);
                string target = r.Go.Target;
                go.Clicked += () => GoTo(target);
            }
            else
            {
                string label = r.State == QuestRowState.Claimed ? Loc.Get("ui.quest.claimed") : r.LockText ?? "";
                var state = Ui.Text(rt, "State", label, Tokens.TypeCaption, Tokens.TextSecondary,
                    beside ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
                if (beside) Ui.Size(state, ActionW, Tokens.TouchMin);
            }
            return rewardWidth;
        }

        /// <summary>Biểu tượng loại nhiệm vụ: dùng lại icon HUD trên ô màu nhạt của loại đó.</summary>
        static Image KindIcon(RectTransform parent, string kind, bool dim)
        {
            var color = KindColors.TryGetValue(kind, out var hex) ? Tokens.Pal("quest." + kind, hex) : Tokens.BgPanelOpaque;
            var box = Ui.Image(parent, "Kind", Color.Lerp(color, Tokens.BgPanelOpaque, dim ? 0.8f : 0.55f), 12);
            string hud = kind == "collect" ? "bag" : kind == "build" ? "build" : kind == "dragon" ? "dragons" : kind == "pve" ? "pve" : "quest";
            var sprite = Skin.Sprite("icon.hud." + hud) ?? SpriteFactory.HudIcon(hud);
            if (sprite != null)
            {
                var art = Ui.Image(box.rectTransform, "Art", dim ? new Color(1, 1, 1, 0.5f) : Color.white);
                art.sprite = sprite;
                art.preserveAspect = true;
                Ui.Stretch(art.rectTransform, 6, 6, 6, 6);
            }
            return box;
        }

        /// <summary>Thêm một ô thưởng; trả về bề rộng ô.</summary>
        internal static float AddReward(RectTransform parent, RewardVM w, bool dim, float minWidth = 56)
        {
            var cell = Ui.Node("Reward_" + w.Id, parent);
            var column = Ui.Column(cell, 2, TextAnchor.UpperCenter);
            column.childForceExpandWidth = false;
            if (w.IsResource)
            {
                var icon = ResourceIcon.Create(cell, w.Id, 24);
                Ui.Size(icon, 24, 24);
            }
            else
            {
                Ui.Size(RewardBadge.Create(cell, w.Category, 24, dim), 24, 24);
            }
            var amount = Ui.Text(cell, "Amount", w.AmountText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleCenter, true);
            Ui.Size(amount, null, 16);
            float width = Mathf.Max(minWidth, amount.preferredWidth + 8);
            Ui.Size(cell, width, 40);
            return width;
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
            var gained = new List<QuestReward>();
            var from = RewardPopup.CenterOf(_claimAll);
            // Mỗi lúc chỉ một thao tác chưa có kết quả: gửi nối tiếp, dòng sau đi khi dòng trước có biên nhận.
            void Next(int i)
            {
                if (i >= rows.Count)
                {
                    if (ok + failed == 0) return;
                    RewardPopup.Show(Ctx, gained, from);
                    if (failed == 0) Ctx.Root.Toast(Loc.Format("ui.toast.quest_claimed_n", ("n", ok.ToString())), ToastKind.Success);
                    else Ctx.Root.Toast(Loc.Format("ui.toast.quest_claimed_some", ("n", ok.ToString()), ("m", failed.ToString())), ToastKind.Info);
                    return;
                }
                var a = rows[i];
                bool sent = Ctx.Bus.Send(a.Endpoint, a.TargetId, a.PendingKey, r =>
                {
                    if (r.Accepted)
                    {
                        ok++;
                        if (r.QuestRewards != null) gained.AddRange(r.QuestRewards);
                    }
                    else failed++;
                    Next(i + 1);
                }, a.Payload);
                if (!sent) Next(rows.Count);
            }
            Next(0);
        }
    }
}
