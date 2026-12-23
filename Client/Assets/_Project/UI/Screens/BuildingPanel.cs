using System.Text;
using System.Collections.Generic;
using Dravio.Core.Navigation;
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
    /// Panel công trình, mẫu K2 (H01 §2, H03 §5, UX08 B4): thẻ đáy màn <see cref="BottomCard"/>, thanh đầu (tên + cấp, tab
    /// Thông tin · Nâng cấp, ×), cả hai tab cùng khuôn hình · thông tin · cột nút bên phải. Tab Chuyên môn chưa dựng
    /// (cần nghiên cứu mở theo kỷ nguyên). Kho cơ bản thay dòng hiệu ứng bằng bảng ngưỡng bảo vệ (W65). Deeplink: <c>building?id=&lt;building_id&gt;&amp;tab=info|up</c>.
    /// </summary>
    public sealed class BuildingPanel : ViewBase
    {
        BottomCard _card;
        RectTransform _body;
        Text _title;
        UiButton _tabInfo, _tabUp;
        string _id;
        string _tab = "info";
        string _structure;

        public override DeepLink RebuildLink => new DeepLink(Link.ScreenId,
            new Dictionary<string, string> { { "id", _id }, { "tab", _tab } });

        // Phần tử đổi mỗi giây, gắn lại mà không dựng lại cây node.
        Text _bufferText, _jobText;
        ProgressBar _bufferBar, _jobBar;

        protected override void Build()
        {
            _id = Link.Arg("id");
            if (Link.Arg("tab") == "up") _tab = "up";

            _card = BottomCard.Create((RectTransform)transform, "building");
            _body = _card.Body;
            _title = _card.Title("", "bld.title");
            _tabInfo = Tab("ui.bld.tab.info", "bld.tabs.info", "info");
            _tabUp = Tab("ui.bld.tab.upgrade", "bld.tabs.up", "up");
            _card.Close("bld.close").Clicked += Ctx.Root.ClosePanel;
        }

        UiButton Tab(string key, string uxId, string tab)
        {
            var b = Ui.Button(_card.Head, ButtonKind.Flat, Loc.Get(key), uxId);
            Ui.FitWidth(b, 96);
            BottomCard.Slim(b, 4);
            b.Clicked += () => SetTab(tab);
            return b;
        }

        void SetTab(string tab)
        {
            if (_tab == tab) return;
            _tab = tab;
            _structure = null;
            Refresh();
        }

        public override void Refresh()
        {
            var vm = BuildingPresenter.Panel(Ctx.State, _id, Ctx.Now, Loc.Current, Ctx.Rules.Buildings);
            if (vm == null)
            {
                // H01 §6 luật 1: đối tượng không còn → đóng, không để panel trống.
                Ctx.Root.ClosePanel();
                return;
            }
            _title.text = vm.TitleText;
            _tabInfo.SetSelected(_tab == "info");
            _tabUp.SetSelected(_tab == "up");

            string structure = Structure(vm);
            if (structure != _structure)
            {
                _structure = structure;
                Clear();
                if (_tab == "info") BuildInfo(vm);
                else BuildUpgrade(vm);
            }
            BindDynamic(vm);
        }

        /// <summary>Chữ ký mọi thứ trừ số đếm/đệm: đổi thì dựng lại thân, không đổi thì chỉ gắn lại số.</summary>
        string Structure(BuildingPanelVM vm)
        {
            var sb = new StringBuilder(_tab).Append('|').Append(vm.TitleText).Append('|').Append(vm.EffectText);
            sb.Append('|').Append(vm.Job != null).Append(vm.Job?.State).Append('|').Append(vm.HasBuffer);
            void A(ActionVM a)
            {
                if (a == null) { sb.Append("|-"); return; }
                sb.Append('|').Append(a.LabelText).Append(a.Enabled).Append(a.DisabledReasonText).Append(a.Pending);
            }
            A(vm.Collect);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Ctx.Campaign && vm.Collect != null) sb.Append('|').Append(Ctx.State.Revision);
#endif
            A(vm.Primary);
            A(vm.Upgrade);
            foreach (var c in vm.Cost) sb.Append('|').Append(c.ResourceId).Append(c.NeedText).Append(c.HaveText).Append(c.IsShort);
            sb.Append('|').Append(vm.ReqText).Append(vm.StepsText).Append(vm.TimeText);
            foreach (var r in vm.Storage) sb.Append('|').Append(r.BalanceText).Append(r.ProtectedText);
            foreach (var l in vm.InfoLines) sb.Append('|').Append(l);
            return sb.ToString();
        }

        void Clear()
        {
            _bufferText = _jobText = null;
            _bufferBar = _jobBar = null;
            for (int i = _body.childCount - 1; i >= 0; i--)
            {
                var child = _body.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void BindDynamic(BuildingPanelVM vm)
        {
            if (_bufferText != null) _bufferText.text = vm.BufferText;
            if (_bufferBar != null) _bufferBar.Set(vm.Buffer01);
            if (vm.Job != null)
            {
                if (_jobText != null) _jobText.text = vm.Job.DetailText;
                if (_jobBar != null) _jobBar.Set(vm.Job.Progress01, vm.Job.State == SlotState.Done ? Tokens.SuccessText : Tokens.BrandPrimary);
            }
        }

        // ── Tab Thông tin ────────────────────────────────────────────────────────

        RectTransform Columns(BuildingPanelVM vm, out RectTransform actions) => _card.Columns(row =>
        {
            var img = BuildingArt.Create(row, vm.TypeId, vm.Initial, false);
            UxId.Tag(img.gameObject, "bld.info.image");
            return img;
        }, out actions);

        void BuildInfo(BuildingPanelVM vm)
        {
            var stack = Columns(vm, out var right);
            if (!string.IsNullOrEmpty(vm.EffectText))
            {
                var effect = Ui.Text(stack, "Effect", vm.EffectText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                UxId.Tag(effect.gameObject, "bld.info.effect");
                Ui.Size(effect, null, 22);
            }
            if (vm.HasBuffer)
            {
                _bufferText = Ui.Text(stack, "BufferText", vm.BufferText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(_bufferText, null, 18);
                _bufferBar = Ui.Bar(stack, "Buffer", Tokens.Info, 12);
                UxId.Tag(_bufferBar.gameObject, "bld.info.buffer");
                Ui.Size(_bufferBar, null, 12);
            }
            if (vm.Storage.Count > 0) AddStorage(stack, vm, compact: vm.Job != null);
            foreach (var line in vm.InfoLines)
            {
                var t = Ui.Text(stack, "Info", line, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                UxId.Tag(t.gameObject, "bld.info.line");
                Ui.Size(t, null, 22);
            }
            if (vm.Job != null) AddJob(stack, vm.Job, vm.Cancel);

            AddSecondary(right, vm.Hatch);
            AddSecondary(right, vm.Collect);
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Ctx.Campaign && vm.Collect?.Enabled == true && !vm.Collect.Pending)
            {
                var trip = IslandDelivery.Plan(Ctx.State, _id, Ctx.Now, Ctx.Rules,
                    DragonPresenter.Scene(Ctx.State, Ctx.Now, Loc.Current, Ctx.Rules));
                if (trip != null)
                {
                    string name = DragonPresenter.DisplayName(Ctx.State.Dragon(trip.Dragon), Loc.Current);
                    var send = Ui.Button(right, ButtonKind.Secondary,
                        Loc.Format("ui.courier.by_dragon", ("name", name)), "bld.info.courier");
                    Ui.Size(send, null, Tokens.TouchMin);
                    BottomCard.Slim(send, 3);
                    send.Clicked += () =>
                    {
                        if (this == null || !isActiveAndEnabled || send == null || !send.isActiveAndEnabled ||
                            !send.Interactable || _tab != "info" || Ctx.Root.OpenPanelLink?.Arg("id") != _id) return;
                        var hud = Ctx.Root.GetComponentInChildren<IslandHud>();
                        if (hud != null && hud.BeginDelivery(trip)) return;
                        Ctx.Root.Toast(Loc.Get("ui.work.no_path"), ToastKind.Info);
                    };
                }
            }
#endif
            AddSecondary(right, vm.Craft);
            AddPrimary(right, vm.Primary);
            right.gameObject.SetActive(right.childCount > 0);
        }

        void AddSecondary(RectTransform parent, ActionVM a)
        {
            if (a == null) return;
            var b = Ui.Button(parent, ButtonKind.Secondary, a.LabelText, a.UxId);
            ActionBinder.Apply(b, a);
            Ui.FitWidth(b, 160);
            Ui.Size(b, null, Tokens.TouchMin);
            BottomCard.Slim(b, 3);
            b.Clicked += () => ActionBinder.Run(Ctx, a);
        }

        /// <summary>Bảng ngưỡng bảo vệ của Kho (UX09 §1.2, W65). P1 không có cột "Phần vượt ngưỡng" (chỉ hiện khi PvP mở).</summary>
        void AddStorage(RectTransform stack, BuildingPanelVM vm, bool compact)
        {
            const float rowH = 16, nameW = 104, numW = 88;
            var table = Ui.Node("Storage", stack);
            UxId.Tag(table.gameObject, "bld.info.storage");
            Ui.Column(table, 2);
            Ui.Size(table, null, rowH * (vm.Storage.Count + 1) + 2 * vm.Storage.Count);

            RectTransform Row(string name)
            {
                var r = Ui.Node(name, table);
                Ui.Size(r, null, rowH);
                Ui.Row(r, Tokens.Space2);
                return r;
            }
            void Cell(RectTransform r, string text, float w, Color color, TextAnchor align, FontStyle style = FontStyle.Normal)
            {
                var t = Ui.Text(r, "Cell", text, Tokens.TypeCaption, color, align, true, style);
                Ui.Size(t, w, rowH);
            }

            var head = Row("Head");
            Cell(head, Loc.Get("ui.bld.storage_res"), nameW, Tokens.TextSecondary, TextAnchor.MiddleLeft);
            Cell(head, Loc.Get("ui.bld.storage_balance"), numW, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Cell(head, Loc.Get("ui.bld.storage_protected"), numW, Tokens.TextSecondary, TextAnchor.MiddleRight);
            foreach (var r in vm.Storage)
            {
                var row = Row("Row_" + r.ResourceId);
                var nameCell = Ui.Node("Name", row);
                Ui.Size(nameCell, nameW, rowH);
                Ui.Row(nameCell, Tokens.Space1);
                var icon = ResourceIcon.Create(nameCell, r.ResourceId, 14);
                Ui.Size(icon, 14, 14);
                var n = Ui.Text(nameCell, "Label", r.NameText, Tokens.TypeCaption, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                Ui.Size(n, nameW - 18, rowH);
                Cell(row, r.BalanceText, numW, Tokens.TextPrimary, TextAnchor.MiddleRight, FontStyle.Bold);
                // Trong ngưỡng thì thêm √, không chỉ dựa vào màu.
                Cell(row, (r.Safe ? "√ " : "") + r.ProtectedText, numW, r.Safe ? Tokens.SuccessText : Tokens.TextSecondary, TextAnchor.MiddleRight);
            }
            if (compact) return;
            var br = Ui.Text(stack, "Breakdown", vm.StorageBreakdownText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Size(br, null, 14);
            var note = Ui.Text(stack, "Note", vm.StorageNoteText, Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleLeft, true);
            UxId.Tag(note.gameObject, "bld.info.storage_note");
            Ui.Size(note, null, 14);
        }

        void AddJob(RectTransform stack, JobSlotVM job, ActionVM cancel)
        {
            var row = Ui.Node("JobRow", stack);
            if (BottomCard.Beside) Ui.Row(row, Tokens.Space2);
            else Ui.Column(row, Tokens.Space1);
            Ui.Size(row, null, cancel != null ? Tokens.TouchMin : 22);
            _jobText = Ui.Text(row, "Job", job.DetailText, Tokens.TypeBody,
                job.State == SlotState.Done ? Tokens.SuccessText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_jobText.gameObject, job.UxId);
            Ui.Size(_jobText, null, 22, 1);
            if (cancel != null)
            {
                // Menu ⋯ (S23 §3): hiện "Hủy" ngay cạnh; chạm Hủy mở confirm_irreversible.
                var cancelBtn = Ui.Button(row, ButtonKind.Secondary, cancel.LabelText, cancel.UxId);
                Ui.FitWidth(cancelBtn, 72);
                cancelBtn.Label.color = Tokens.DangerText;
                cancelBtn.gameObject.SetActive(false);
                string jobId = cancel.TargetId;
                cancelBtn.Clicked += () => ConfirmCancel(jobId);
                var more = Ui.Button(row, ButtonKind.Icon, Loc.Get("ui.bld.more"), "bld.info.more", new Vector2(48, 48));
                Ui.Size(more, 48, 48);
                BottomCard.Slim(more, 8);
                more.Clicked += () => cancelBtn.gameObject.SetActive(!cancelBtn.gameObject.activeSelf);
            }
            _jobBar = Ui.Bar(stack, "JobBar", Tokens.BrandPrimary, 6);
            Ui.Size(_jobBar, null, 6);
        }

        /// <summary>S61 confirm_irreversible: số hoàn từng tài nguyên, "Không thể hoàn tác", nút nguy hiểm; một chạm.</summary>
        void ConfirmCancel(string jobId)
        {
            var ctx = Ctx;
            ctx.Root.ShowDialog(new DialogSpec
            {
                Id = "confirm_irreversible",
                Title = BuildingPresenter.CancelConfirm(ctx.State, jobId, Loc.Current, ctx.Rules.Buildings)?.TitleText ?? "",
                Width = 400,
                PrimaryDanger = true,
                PrimaryLabel = BuildingPresenter.CancelConfirm(ctx.State, jobId, Loc.Current, ctx.Rules.Buildings)?.Confirm.LabelText,
                SecondaryLabel = Loc.Get("ui.btn.keep"),
                OnPrimary = () =>
                {
                    var vm = BuildingPresenter.CancelConfirm(ctx.State, jobId, Loc.Current, ctx.Rules.Buildings);
                    if (vm == null) return;
                    var a = vm.Confirm;
                    ctx.Bus.Send(a.Endpoint, null, a.PendingKey, r =>
                    {
                        if (!r.Accepted) return;
                        var parts = new System.Collections.Generic.List<string>();
                        foreach (var l in vm.Refund) parts.Add(l.NeedText + " " + l.NameText);
                        ctx.Root.Toast(Loc.Format("ui.bld.cancel.done", ("rewards", string.Join(" · ", parts))), ToastKind.Success);
                    }, a.Payload);
                },
                BuildBody = (body, c) =>
                {
                    var vm = BuildingPresenter.CancelConfirm(c.State, jobId, Loc.Current, c.Rules.Buildings);
                    if (vm == null) return;
                    var warn = Ui.Text(body, "Warning", "⚠ " + vm.WarningText, Tokens.TypeBody, Tokens.DangerText, TextAnchor.MiddleLeft, true, FontStyle.Bold);
                    UxId.Tag(warn.gameObject, "dlg.warning");
                    Ui.Text(body, "Body", vm.BodyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                    foreach (var l in vm.Refund)
                    {
                        var line = Ui.Node("Refund_" + l.ResourceId, body);
                        Ui.Row(line, Tokens.Space2, TextAnchor.MiddleLeft);
                        Ui.Size(line, null, 28);
                        UxId.Tag(line.gameObject, "dlg.cost");
                        var icon = ResourceIcon.Create(line, l.ResourceId, 22);
                        Ui.Size(icon, 22, 22);
                        var n = Ui.Text(line, "Name", l.NameText, Tokens.TypeBody, Tokens.TextSecondary);
                        Ui.Size(n, null, 28, 1);
                        var amt = Ui.Text(line, "Amount", l.NeedText, Tokens.TypeNumber, Tokens.SuccessText, TextAnchor.MiddleRight, false, FontStyle.Bold);
                        Ui.Size(amt, 96, 28);
                        var after = Ui.Text(line, "After", l.HaveText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleRight);
                        Ui.Size(after, 96, 28);
                    }
                },
            });
        }

        void AddPrimary(RectTransform parent, ActionVM a)
        {
            var b = Ui.Button(parent, ButtonKind.Primary, a.LabelText, a.UxId);
            ActionBinder.Apply(b, a);
            Ui.FitWidth(b, 176);
            Ui.Size(b, null, Tokens.TouchPrimary);
            BottomCard.Slim(b, 5);
            b.Clicked += () =>
            {
                // "Xem tiến độ" mở tab Nâng cấp của chính công trình này: đổi tab tại chỗ, không mở lại panel.
                if (a.Target != null && a.Target.StartsWith("building?id=" + _id)) SetTab("up");
                else ActionBinder.Run(Ctx, a);
            };
        }

        // ── Tab Nâng cấp ─────────────────────────────────────────────────────────

        void BuildUpgrade(BuildingPanelVM vm)
        {
            var stack = Columns(vm, out var right);
            var compare = Ui.Node("Compare", stack);
            Ui.Column(compare, 2);
            UxId.Tag(compare.gameObject, "bld.up.compare");
            foreach (var r in vm.Compare)
                AddPair(compare, r.LabelText,
                    r.NextText == null ? r.CurrentText + "  (" + Loc.Get("ui.bld.max") + ")" : r.CurrentText + " → " + r.NextText + (r.Up ? " ▲" : ""),
                    r.Up ? Tokens.SuccessText : Tokens.TextPrimary);
            if (vm.Compare.Count == 0 && !vm.MaxLevel)
            {
                var hq = Ui.Text(compare, "Note", Loc.Get("ui.bld.hq_unlocks"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Size(hq, null, 22);
            }
            if (vm.StepsText != null)
            {
                var steps = Ui.Text(compare, "Steps", vm.StepsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(steps.gameObject, "bld.up.steps");
                Ui.Size(steps, null, 18);
            }

            var line = Ui.Image(stack, "Divider", Tokens.BgRaised);
            Ui.Size(line, null, 2);

            var cost = Ui.Node("Cost", stack);
            Ui.Column(cost, 2);
            UxId.Tag(cost.gameObject, "bld.up.cost");
            if (vm.MaxLevel)
            {
                var max = Ui.Text(cost, "Max", Loc.Get("ui.reason.max_level"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(max, null, 22);
            }
            else if (vm.Job != null) AddJob(cost, vm.Job, vm.Cancel);
            else
            {
                foreach (var c in vm.Cost) AddCostLine(cost, c);
                var time = Ui.Text(cost, "Time", vm.TimeText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(time, null, 18);
            }
            if (vm.ReqText != null)
            {
                var req = Ui.Text(cost, "Req", vm.ReqText, Tokens.TypeBody, vm.ReqMet ? Tokens.SuccessText : Tokens.DangerText, TextAnchor.MiddleLeft, true);
                UxId.Tag(req.gameObject, "bld.up.req");
                Ui.Size(req, null, 22);
            }
            AddPrimary(right, vm.Upgrade);
            right.gameObject.SetActive(right.childCount > 0);
        }

        /// <summary>Nhãn bên trái, giá trị bên phải trên cùng một dòng; chữ phóng to thì xuống dòng.</summary>
        static void AddPair(RectTransform parent, string label, string value, Color color)
        {
            var row = Ui.Node("Pair", parent);
            if (BottomCard.Beside) Ui.Row(row, Tokens.Space2);
            else Ui.Column(row, 0);
            var l = Ui.Text(row, "Label", label, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            Ui.Size(l, null, 22, 1);
            var v = Ui.Text(row, "Value", value, Tokens.TypeBody, color, BottomCard.Beside ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true, FontStyle.Bold);
            Ui.Size(v, null, 22);
        }

        void AddCostLine(RectTransform parent, CostLineVM c)
        {
            var line = Ui.Node("Cost_" + c.ResourceId, parent);
            Ui.Size(line, null, 22);
            Ui.Row(line, Tokens.Space2);
            var icon = ResourceIcon.Create(line, c.ResourceId, 18);
            Ui.Size(icon, 18, 18);
            // Cần / có; thiếu thì đỏ + ×, không chỉ dựa vào màu (C-16).
            string text = c.NeedText + " / " + c.HaveText + (c.IsShort ? "  ×" : "");
            var t = Ui.Text(line, "Amount", text, Tokens.TypeBody, c.IsShort ? Tokens.DangerText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(t, null, 22, 1);
        }

    }
}
