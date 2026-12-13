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
    /// Panel rồng, mẫu K2 (H04 §2, UX08 C2): đáy màn, cao 45%. Thanh đầu 56: tên + cấp, chip hệ, "Hồ sơ", ×.
    /// Thân trái: ba chỉ số sinh học 0–100 (no, năng lượng, sức khỏe) mỗi hàng 40; phải: việc hiện tại, trạng thái,
    /// "Giao việc" (C-01b 48) và "Cho ăn" (C-01 64). Deeplink: <c>dragon_panel?id=&lt;dragon_id&gt;</c>.
    /// </summary>
    public sealed class DragonPanel : ViewBase
    {
        RectTransform _sheet, _head, _bodyArea;
        Text _title;
        RectTransform _chips;
        string _chipsFor;
        Text _task, _status;
        UiButton _profile, _assign, _feed;
        readonly List<(Text label, ProgressBar bar, Text value)> _bio = new List<(Text, ProgressBar, Text)>();
        DragonPanelVM _vm;
        string _id;
        float _slide;

        protected override void Build()
        {
            _id = Link.Arg("id");
            var root = (RectTransform)transform;
            var bg = Ui.Panel(root, "Sheet", Tokens.RadiusL);
            // Detail text and actions must not compete with the HUD behind them.
            var opaque = bg.color;
            opaque.a = 1f;
            bg.color = opaque;
            _sheet = bg.rectTransform;
            _sheet.anchorMin = new Vector2(0, 0);
            _sheet.anchorMax = new Vector2(1, Mathf.Min(0.8f, 0.45f * DisplaySettings.TextScale));
            _sheet.pivot = new Vector2(0.5f, 0);
            _sheet.offsetMin = new Vector2(Tokens.HudMargin, 0);
            _sheet.offsetMax = new Vector2(-Tokens.HudMargin, 0);
            UxId.Tag(bg.gameObject, "dragon_panel");

            // Thanh đầu: dpanel.name (tên, cấp, chip hệ) · Hồ sơ · đóng.
            var head = _head = Ui.Node("Head", _sheet);
            head.anchorMin = new Vector2(0, 1);
            head.anchorMax = new Vector2(1, 1);
            head.pivot = new Vector2(0.5f, 1);
            head.sizeDelta = new Vector2(0, Tokens.TopBarHeight);
            var row = Ui.Row(head, Tokens.Space2);
            row.padding = new RectOffset(16, 8, 4, 4);
            _title = Ui.Text(head, "Title", "", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            UxId.Tag(_title.gameObject, "dpanel.name");
            Ui.Size(_title, null, 48, 1);

            _profile = Ui.Button(head, ButtonKind.Flat, Loc.Get("ui.dpanel.profile"), "dpanel.profile");
            Ui.FitWidth(_profile, 112);
            _profile.Clicked += () => ActionBinder.Run(Ctx, _vm?.Profile);
            var close = Ui.Button(head, ButtonKind.Icon, "×", "dpanel.close");
            Ui.Size(close, 48, 48);
            close.Clicked += Ctx.Root.ClosePanel;

            _bodyArea = Ui.Node("Body", _sheet);
            Ui.Stretch(_bodyArea, 16, 16, Tokens.TopBarHeight, 12);
            var body = Ui.ScrollV(_bodyArea, Tokens.Space2, out _);
            _chips = Ui.Node("Elements", body);
            Ui.WrapRow(_chips, Tokens.Space1);

            // Trái 55%: dpanel.bio, ba hàng 40.
            var left = Column(body, "Bio", 0, 0.55f);
            var bio = Ui.Node("Rows", left);

            Ui.Column(bio, 0);
            UxId.Tag(bio.gameObject, "dpanel.bio");
            for (int i = 0; i < 3; i++)
            {
                var r = Ui.Node("BioRow" + i, bio);
                Ui.Row(r, Tokens.Space3);
                Ui.Size(r, null, 40);
                var label = Ui.Text(r, "Label", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
                Ui.Size(label, 112, 24, 1);
                var bar = Ui.Bar(r, "Bar", Tokens.SuccessText);
                Ui.Size(bar, null, 12, 1);
                var value = Ui.Text(r, "Value", "", Tokens.TypeNumber, Tokens.TextPrimary, TextAnchor.MiddleRight, true);
                Ui.Size(value, 72, 24);
                _bio.Add((label, bar, value));
            }

            // Phải 45%: dpanel.task + trạng thái ở trên, Giao việc · Cho ăn ở dưới.
            var right = Column(body, "Right", 0.55f, 1f);
            var info = Ui.Node("Info", right);
            Ui.Size(info, null, 48);
            Ui.Column(info, 2);
            _task = Ui.Text(info, "Task", "", Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_task.gameObject, "dpanel.task");
            Ui.Size(_task, null, 22);
            _status = Ui.Text(info, "Status", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.MiddleLeft, true);
            UxId.Tag(_status.gameObject, "dpanel.bio.status");
            Ui.Size(_status, null, 20);

            _assign = Ui.Button(right, ButtonKind.Secondary, Loc.Get("ui.dpanel.assign"), "dpanel.assign");
            _assign.Clicked += () => ActionBinder.Run(Ctx, _vm?.Assign);
            _feed = Ui.Button(right, ButtonKind.Primary, "", "dpanel.feed");
            _feed.Clicked += () => ActionBinder.Run(Ctx, _vm?.Feed);
        }

        static RectTransform Column(RectTransform body, string name, float from, float to)
        {
            var col = Ui.Node(name, body);
            Ui.Column(col, Tokens.Space2);
            return col;
        }

        void LateUpdate()
        {
            if (_head == null || _bodyArea == null) return;
            float height = Mathf.Max(Tokens.TopBarHeight, LayoutUtility.GetPreferredHeight(_head));
            _head.sizeDelta = new Vector2(0, height);
            _bodyArea.offsetMax = new Vector2(-16, -(height + Tokens.Space2));
        }

        void Update()
        {
            if (_slide >= 1f) return;
            _slide = DisplaySettings.ReducedMotion ? 1f : Mathf.Min(1f, _slide + Time.unscaledDeltaTime / Tokens.MotionPanel);
            float k = 1f - Mathf.Pow(1f - _slide, 3f);
            _sheet.anchoredPosition = new Vector2(0, -(1f - k) * _sheet.rect.height);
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
                _bio[i].bar.Set(r.Value / 100f, r.Warning ? Tokens.DangerText : Tokens.SuccessText);
                _bio[i].bar.SetThresholds(r.Thresholds);
            }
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
