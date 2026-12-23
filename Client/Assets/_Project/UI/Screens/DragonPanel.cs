using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Panel rồng, mẫu K2 (H04 §2, UX08 C2): thẻ đáy màn BottomCard. Thanh đầu: tên + cấp, "Hồ sơ", ×.
    /// Thân trái: chip hệ, ba chỉ số sinh học 0–100 (no, năng lượng, sức khỏe), việc hiện tại, trạng thái; phải:
    /// "Giao việc" (C-01b 48) và "Cho ăn" (C-01 64). Deeplink: <c>dragon_panel?id=&lt;dragon_id&gt;</c>.
    /// </summary>
    public sealed class DragonPanel : ViewBase
    {
        Text _title;
        RectTransform _chips;
        string _chipsFor;
        Text _task, _status;
        UiButton _profile, _assign, _feed;
        readonly List<(Text label, ProgressBar bar, Text value)> _bio = new List<(Text, ProgressBar, Text)>();
        DragonPanelVM _vm;
        string _id;
        bool _bioShown;

        protected override void Build()
        {
            _id = Link.Arg("id");
            var card = BottomCard.Create((RectTransform)transform, "dragon_panel");
            // Thanh đầu: dpanel.name (tên, cấp) · chip hệ · Hồ sơ · đóng.
            _title = card.Title("", "dpanel.name");
            _profile = Ui.Button(card.Head, ButtonKind.Flat, Loc.Get("ui.dpanel.profile"), "dpanel.profile");
            _profile.SetSelected(false);
            Ui.FitWidth(_profile, 96);
            BottomCard.Slim(_profile, 4);
            _profile.Clicked += () => ActionBinder.Run(Ctx, _vm?.Profile);
            card.Close("dpanel.close").Clicked += Ctx.Root.ClosePanel;

            var left = card.Columns(null, out var right);
            _chips = Ui.Node("Elements", left);
            Ui.WrapRow(_chips, Tokens.Space1);

            // dpanel.bio: ba thanh, nhãn · thanh · số thẳng cột.
            var bio = Ui.Node("Rows", left);
            Ui.Column(bio, 0);
            UxId.Tag(bio.gameObject, "dpanel.bio");
            for (int i = 0; i < 3; i++)
            {
                var r = Ui.Node("BioRow" + i, bio);
                Ui.Row(r, Tokens.Space3);
                Ui.Size(r, null, 26);
                var label = Ui.Text(r, "Label", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(label, 92, 24);
                var bar = Ui.Bar(r, "Bar", Tokens.SuccessText);
                Ui.Size(bar, null, 12, 1);
                var value = Ui.Text(r, "Value", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleRight, true, FontStyle.Bold);
                Ui.Size(value, 72, 24);
                _bio.Add((label, bar, value));
            }

            // dpanel.task + trạng thái dưới ba thanh; Giao việc · Cho ăn ở cột phải, luôn thấy ngay.
            var info = Ui.Node("Task", left);
            Ui.Column(info, 0);
            _task = Ui.Text(info, "Task", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_task.gameObject, "dpanel.task");
            Ui.Size(_task, null, 22);
            _status = Ui.Text(info, "Status", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_status.gameObject, "dpanel.bio.status");
            Ui.Size(_status, null, 20);

            _assign = Ui.Button(right, ButtonKind.Secondary, Loc.Get("ui.dpanel.assign"), "dpanel.assign");
            BottomCard.Slim(_assign, 3);
            _assign.Clicked += () => ActionBinder.Run(Ctx, _vm?.Assign);
            _feed = Ui.Button(right, ButtonKind.Primary, "", "dpanel.feed");
            BottomCard.Slim(_feed, 5);
            _feed.Clicked += () => ActionBinder.Run(Ctx, _vm?.Feed);
        }

        public override void Refresh()
        {
            _vm = DragonPresenter.Panel(Ctx.State, _id, Ctx.Now, Loc.Current, Ctx.Rules);
            if (_vm == null)
            {
                // H01 §6 luật 1: rồng không còn → đóng, không để panel trống.
                Ctx.Root.ClosePanel();
                return;
            }
            _title.text = _vm.TitleText;
            string chipsFor = string.Join(",", _vm.Card.ElementIds);
            if (chipsFor != _chipsFor)
            {
                _chipsFor = chipsFor;
                for (int i = _chips.childCount - 1; i >= 0; i--) Destroy(_chips.GetChild(i).gameObject);
                float w = 0;
                foreach (var e in _vm.Card.ElementIds)
                    w += Ui.ElementChip(_chips, e, Loc.Get("element." + e)).sizeDelta.x + Tokens.Space1;
                Ui.Size(_chips, null, 26);
            }

            for (int i = 0; i < _bio.Count && i < _vm.Bio.Count; i++)
            {
                var r = _vm.Bio[i];
                _bio[i].label.text = r.LabelText;
                _bio[i].value.text = r.ValueText;
                if (_bioShown) _bio[i].bar.SetSmooth(r.Value / 100f, r.Warning ? Tokens.DangerText : Tokens.SuccessText);
                else _bio[i].bar.Set(r.Value / 100f, r.Warning ? Tokens.DangerText : Tokens.SuccessText);
                _bio[i].bar.SetThresholds(r.Thresholds);
            }
            _bioShown = true;
            _task.text = _vm.TaskText;
            _status.text = _vm.BioStatusText;

            ActionBinder.Apply(_profile, _vm.Profile);
            ActionBinder.Apply(_assign, _vm.Assign);
            Ui.FitWidth(_assign, 120);
            Ui.Size(_assign, null, Tokens.TouchMin);
            ActionBinder.Apply(_feed, _vm.Feed);
            Ui.FitWidth(_feed, 160);
            Ui.Size(_feed, null, Tokens.TouchPrimary);
        }
    }
}
