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
    /// Panel công trình, mẫu K2 (H01 §2, H03 §5, UX08 B4): đáy màn, cao 45%, thanh đầu 56 (tên + cấp, tab
    /// Thông tin · Nâng cấp, ×), thân 2 cột 60/40, nút chính 64 ở góc dưới phải. Tab Chuyên môn chưa dựng
    /// (cần nghiên cứu mở theo kỷ nguyên). Kho cơ bản thay dòng hiệu ứng bằng bảng ngưỡng bảo vệ (W65). Deeplink: <c>building?id=&lt;building_id&gt;&amp;tab=info|up</c>.
    /// </summary>
    public sealed class BuildingPanel : ViewBase
    {
        RectTransform _sheet;
        RectTransform _body, _head, _bodyArea;
        Text _title;
        UiButton _tabInfo, _tabUp;
        float _slide;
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

            var root = (RectTransform)transform;
            var bg = Ui.Panel(root, "Sheet", Tokens.RadiusL);
            _sheet = bg.rectTransform;
            _sheet.anchorMin = new Vector2(0, 0);
            _sheet.anchorMax = new Vector2(1, Mathf.Min(0.8f, 0.45f * DisplaySettings.TextScale));
            _sheet.pivot = new Vector2(0.5f, 0);
            _sheet.offsetMin = new Vector2(Tokens.HudMargin, 0);
            _sheet.offsetMax = new Vector2(-Tokens.HudMargin, 0);
            UxId.Tag(bg.gameObject, "building");

            var head = _head = Ui.Node("Head", _sheet);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.sizeDelta = new Vector2(0, Tokens.TopBarHeight);
            var row = Ui.Row(head, Tokens.Space2);
            row.padding = new RectOffset(20, 12, 10, 0);
            _title = Ui.Text(head, "Title", "", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(_title.gameObject, "bld.title");
            Ui.Size(_title, null, 48, 1);
            _tabInfo = Ui.Button(head, ButtonKind.Flat, Loc.Get("ui.bld.tab.info"), "bld.tabs.info");
            Ui.FitWidth(_tabInfo, 112);
            _tabInfo.Clicked += () => SetTab("info");
            _tabUp = Ui.Button(head, ButtonKind.Flat, Loc.Get("ui.bld.tab.upgrade"), "bld.tabs.up");
            Ui.FitWidth(_tabUp, 112);
            _tabUp.Clicked += () => SetTab("up");
            var close = Ui.Button(head, ButtonKind.Icon, "×", "bld.close");
            Ui.Size(close, 48, 48);
            close.Clicked += Ctx.Root.ClosePanel;

            _bodyArea = Ui.Node("Body", _sheet);
            Ui.Stretch(_bodyArea, 20, 20, Tokens.TopBarHeight, 14);
            _body = Ui.ScrollV(_bodyArea, Tokens.Space3, out _);
        }

        void LateUpdate()
        {
            if (_head == null || _bodyArea == null) return;
            float height = Mathf.Max(Tokens.TopBarHeight, LayoutUtility.GetPreferredHeight(_head));
            _head.sizeDelta = new Vector2(0, height);
            _bodyArea.offsetMax = new Vector2(-20, -(height + Tokens.Space2));
        }

        void SetTab(string tab)
        {
            if (_tab == tab) return;
            _tab = tab;
            _structure = null;
            Refresh();
        }

        void Update()
        {
            // motion.panel: trượt lên 200 ms ease-out-cubic; giảm chuyển động thì hiện ngay.
            if (_slide >= 1f) return;
            _slide = DisplaySettings.ReducedMotion ? 1f : Mathf.Min(1f, _slide + Time.unscaledDeltaTime / Tokens.MotionPanel);
            float k = 1f - Mathf.Pow(1f - _slide, 3f);
            _sheet.anchoredPosition = new Vector2(0, -(1f - k) * _sheet.rect.height);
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

        RectTransform Column(string name, float from, float to)
        {
            var col = Ui.Node(name, _body);
            Ui.Column(col, Tokens.Space2);
            return col;
        }

        RectTransform Stack(RectTransform parent, float left)
        {
            var v = Ui.Node("Stack", parent);

            Ui.Column(v, Tokens.Space1);
            return v;
        }

        // ── Tab Thông tin ────────────────────────────────────────────────────────

        void BuildInfo(BuildingPanelVM vm)
        {
            var left = Column("Left", 0, 0.6f);
            // Ảnh bên trái, thông tin bên phải để thân bảng không trống một nửa.
            var summary = Ui.Node("Summary", left);
            Ui.Row(summary, Tokens.Space4, TextAnchor.UpperLeft);
            var img = BuildingArt.Create(summary, vm.TypeId, vm.Initial, false);
            Ui.Size(img, 104, 104);
            UxId.Tag(img.gameObject, "bld.info.image");

            var stack = Stack(summary, 104 + Tokens.Space4);
            Ui.Le(stack).flexibleWidth = 1;
            if (!string.IsNullOrEmpty(vm.EffectText))
            {
                var effect = Ui.Text(stack, "Effect", vm.EffectText, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                UxId.Tag(effect.gameObject, "bld.info.effect");
                Ui.Size(effect, null, 40);
            }
            if (vm.HasBuffer)
            {
                _bufferBar = Ui.Bar(stack, "Buffer", Tokens.Info, 12);
                UxId.Tag(_bufferBar.gameObject, "bld.info.buffer");
                Ui.Size(_bufferBar, null, 12);
                _bufferText = Ui.Text(stack, "BufferText", vm.BufferText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(_bufferText, null, 18);
            }
            if (vm.Storage.Count > 0) AddStorage(stack, vm, compact: vm.Job != null);
            foreach (var line in vm.InfoLines)
            {
                var t = Ui.Text(stack, "Info", line, Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                UxId.Tag(t.gameObject, "bld.info.line");
                Ui.Size(t, null, 22);
            }
            if (vm.Job != null) AddJob(stack, vm.Job, vm.Cancel);

            // Nút hành động đứng cạnh thông tin để thấy ngay không cần cuộn; chữ phóng to thì xuống dòng dưới.
            bool beside = DisplaySettings.TextScale <= 1.3f;
            var right = beside ? Ui.Node("Right", summary) : Column("Right", 0.6f, 1f);
            if (beside)
            {
                Ui.Column(right, Tokens.Space2);
                Ui.Size(right, 208, null);
            }
            if (vm.Hatch != null)
            {
                var hatch = Ui.Button(right, ButtonKind.Secondary, vm.Hatch.LabelText, vm.Hatch.UxId);
                Ui.FitWidth(hatch, 160);
                Ui.Size(hatch, null, Tokens.TouchMin);
                var a = vm.Hatch;
                hatch.Clicked += () => ActionBinder.Run(Ctx, a);
            }
            if (vm.Collect != null)
            {
                var collect = Ui.Button(right, ButtonKind.Secondary, vm.Collect.LabelText, "bld.info.collect");
                ActionBinder.Apply(collect, vm.Collect);
                Ui.FitWidth(collect, 160);
                Ui.Size(collect, null, Tokens.TouchMin);
                var a = vm.Collect;
                collect.Clicked += () => ActionBinder.Run(Ctx, a);
            }
            if (vm.Craft != null)
            {
                var craft = Ui.Button(right, ButtonKind.Secondary, vm.Craft.LabelText, vm.Craft.UxId);
                Ui.FitWidth(craft, 160);
                Ui.Size(craft, null, Tokens.TouchMin);
                var a = vm.Craft;
                craft.Clicked += () => ActionBinder.Run(Ctx, a);
            }
            AddPrimary(right, vm.Primary);
            right.gameObject.SetActive(right.childCount > 0);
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
            Ui.Column(row, Tokens.Space1);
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
            var left = Column("Compare", 0, 0.3f);
            var compare = Stack(left, 0);
            UxId.Tag(compare.gameObject, "bld.up.compare");
            foreach (var r in vm.Compare)
            {
                var label = Ui.Text(compare, "Label", r.LabelText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(label, null, 16);
                string value = r.NextText == null ? r.CurrentText + "  (" + Loc.Get("ui.bld.max") + ")" : r.CurrentText + " → " + r.NextText + (r.Up ? " ▲" : "");
                var v = Ui.Text(compare, "Value", value, Tokens.TypeBody, r.Up ? Tokens.SuccessText : Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                Ui.Size(v, null, 22);
            }
            if (vm.Compare.Count == 0 && !vm.MaxLevel)
            {
                var hq = Ui.Text(compare, "Note", Loc.Get("ui.bld.hq_unlocks"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                Ui.Size(hq, null, 44);
            }
            if (vm.StepsText != null)
            {
                var steps = Ui.Text(compare, "Steps", vm.StepsText, Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                UxId.Tag(steps.gameObject, "bld.up.steps");
                Ui.Size(steps, null, 18);
            }

            var mid = Column("Cost", 0.3f, 0.6f);
            var cost = Stack(mid, 0);
            UxId.Tag(cost.gameObject, "bld.up.cost");
            if (vm.MaxLevel)
            {
                var max = Ui.Text(cost, "Max", Loc.Get("ui.reason.max_level"), Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(max, null, 22);
            }
            else if (vm.Job != null)
            {
                AddJob(cost, vm.Job, vm.Cancel);
            }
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

            var right = Column("Right", 0.6f, 1f);
            AddPrimary(right, vm.Upgrade);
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
