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
    /// S07 <c>leader_create</c> (W61, UX08 A5): hai thẻ mẫu 240 × 320 bên trái, cột phải là ô tên 56 + dòng lỗi đỏ "!",
    /// Xác nhận (64) ở DP → <c>leader.create</c>. Là bước bắt buộc nên không có ‹ và ×, Back không làm gì.
    /// Nút 🎲 "Tên ngẫu nhiên" chưa có vì GameData thiếu <c>ui.leader.random_parts.*</c>.
    /// </summary>
    public sealed class LeaderCreateScreen : ViewBase
    {
        const float CardW = 240, CardH = 320;

        ScreenChrome _chrome;
        readonly UiButton[] _cards = new UiButton[2];
        Text _nameLabel, _hint, _error;
        InputField _name;
        UiButton _confirm;
        string _template;
        string _serverError, _serverErrorFor;
        LeaderCreateVM _vm;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "leader_create", Ctx.Root);
            foreach (var id in new[] { "leader_create.top.back", "leader_create.top.close" })
            {
                var b = UxId.Find(transform, id);
                if (b != null) b.gameObject.SetActive(false);
            }

            var content = Ui.ScrollV(_chrome.Body, Tokens.Space4, out _);
            var cards = Ui.Node("Models", content);
            Ui.WrapRow(cards, Tokens.Space4);
            for (int i = 0; i < 2; i++)
            {
                string t = LeaderCreatePresenter.Templates[i];
                var c = Ui.Button(cards, ButtonKind.Secondary, "", i == 0 ? "leader.model_a" : "leader.model_b", new Vector2(CardW, CardH));
                Ui.Size(c, CardW, CardH);
                c.Label.alignment = TextAnchor.LowerCenter;
                Ui.Stretch(c.Label.rectTransform, 8, 8, 8, 16);
                // Hình mẫu tạm (chưa có art): bóng tròn đầu + thân.
                var head = Ui.Image(c.transform, "Head", Tokens.BgPanelOpaque, Tokens.RadiusPill);
                Ui.Place(head.rectTransform, Ui.TopCenter, new Vector2(0, -40), new Vector2(96, 96));
                var body = Ui.Image(c.transform, "Body", Tokens.BgPanelOpaque, Tokens.RadiusL);
                Ui.Place(body.rectTransform, Ui.TopCenter, new Vector2(0, -144), new Vector2(144, 112));
                head.raycastTarget = body.raycastTarget = false;
                // Art mẫu thủ lĩnh (đã duyệt) thay hình bóng tạm.
                var art = Ui.Image(c.transform, "Art", Color.white);
                Ui.Place(art.rectTransform, Ui.TopCenter, new Vector2(0, -16), new Vector2(200, 252));
                art.raycastTarget = false;
                bool hasArt = Skin.Apply(art, "portrait.leader." + t);
                if (!hasArt) art.color = new Color(1, 1, 1, 0);
                head.gameObject.SetActive(!hasArt);
                body.gameObject.SetActive(!hasArt);
                c.Clicked += () =>
                {
                    _template = t;
                    Refresh();
                };
                _cards[i] = c;
            }

            var col = Ui.Node("NameColumn", content);
            Ui.Column(col, Tokens.Space2);
            _nameLabel = Ui.Text(col, "Label", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            _name = Input(col);
            _hint = Ui.Text(col, "Hint", "", Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            _error = Ui.Text(col, "Error", "", Tokens.TypeBody, Tokens.DangerText, TextAnchor.UpperLeft, true);
            UxId.Tag(_error.gameObject, "leader.name.error");

            _confirm = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "leader.confirm");
            _confirm.Clicked += Submit;
        }

        InputField Input(RectTransform parent)
        {
            var bg = Ui.Image(parent, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Size(bg, null, 56);
            UxId.Tag(bg.gameObject, "leader.name");
            var text = Ui.Text(bg.rectTransform, "Text", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Stretch(text.rectTransform, 12, 12, 4, 4);
            text.supportRichText = false;
            var hint = Ui.Text(bg.rectTransform, "Placeholder", Loc.Get("ui.lc.name"), Tokens.TypeLabel, Tokens.TextDisabled, TextAnchor.MiddleLeft, true);
            Ui.Stretch(hint.rectTransform, 12, 12, 4, 4);
            var f = bg.gameObject.AddComponent<InputField>();
            f.textComponent = text;
            f.placeholder = hint;
            f.lineType = InputField.LineType.SingleLine;
            // Cho gõ dư vài ký tự để còn thấy lỗi độ dài thay vì bị cắt im lặng.
            f.characterLimit = LeaderCreatePresenter.NameMax + 4;
            f.onValueChanged.AddListener(_ => Refresh());
            return f;
        }

        public override void Refresh()
        {
            if (_name == null) return;
            string name = _name.text;
            string serverError = _serverErrorFor == LeaderCreatePresenter.Normalize(name) ? _serverError : null;
            _vm = LeaderCreatePresenter.View(Ctx.State, _template, name, serverError, Loc.Current);
            _chrome.Title.text = _vm.TitleText;
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].SetLabel(_vm.Models[i].LabelText);
                _cards[i].SetSelected(_vm.Models[i].Selected);
                float labelHeight = Ui.TextHeight(_cards[i].Label, CardW - 16);
                Ui.Size(_cards[i], CardW, Mathf.Max(CardH, 292 + labelHeight));
                Ui.Place(_cards[i].Label.rectTransform, Ui.BottomCenter, new Vector2(0, 16), new Vector2(CardW - 16, labelHeight));
            }
            _nameLabel.text = _vm.NameLabelText;
            _hint.text = _vm.NameHintText;
            _error.text = _vm.ErrorText != null ? "! " + _vm.ErrorText : "";
            ActionBinder.Apply(_confirm, _vm.Confirm);
            Ui.FitWidth(_confirm, 160);
        }

        void LateUpdate()
        {
            if (_name == null) return;
            var rect = (RectTransform)_name.transform;
            if (rect.rect.width <= 24) return;
            float width = Mathf.Max(1, rect.rect.width - 24);
            float height = Mathf.Max(56, Ui.TextHeight(_name.placeholder as Text, width) + 8);
            Ui.Size(_name, null, height);
        }

        void Submit()
        {
            var a = _vm?.Confirm;
            if (a == null || !a.Enabled) return;
            string sent = LeaderCreatePresenter.Normalize(_name.text);
            Ctx.Bus.Send(a.Endpoint, null, a.PendingKey, r =>
            {
                if (r.Accepted)
                {
                    Ctx.Root.CloseAllScreens();
                    return;
                }
                _serverError = r.ErrorCode;
                _serverErrorFor = sent;
                Refresh();
            }, a.Payload);
        }

        /// <summary>Bước bắt buộc: Back không rời màn.</summary>
        public override bool OnBack() => true;
    }
}
