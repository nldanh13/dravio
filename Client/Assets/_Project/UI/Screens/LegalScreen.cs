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
    /// <summary>Nội dung Điều khoản / Chính sách cuộn dọc, dùng ở màn khởi động và trong Cài đặt.</summary>
    public static class LegalReader
    {
        public static void Fill(RectTransform content, LegalDocVM doc)
        {
            var note = Ui.Image(content, "Note", Tokens.BgRaised, Tokens.RadiusM);
            Ui.Column(note.rectTransform, 0).padding = new RectOffset(14, 14, 10, 10);
            Ui.Text(note.rectTransform, "Text", doc.NoteText, Tokens.TypeSmall, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(note.gameObject, "legal.note");
            foreach (var section in doc.Sections)
            {
                var block = Ui.Node("Section", content);
                Ui.Column(block, Tokens.Space1);
                Ui.Text(block, "Heading", section.HeadingText, Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.UpperLeft, true, FontStyle.Bold);
                Ui.Text(block, "Body", section.BodyText, Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            }
            if (string.IsNullOrEmpty(doc.Url)) return;
            var row = Ui.Node("Web", content);
            Ui.WrapRow(row, Tokens.Space2);
            var web = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.legal.open_web"), "legal.open_web");
            Ui.FitWidth(web, 160);
            string url = doc.Url;
            web.Clicked += () => Application.OpenURL(url);
        }
    }

    /// <summary>Màn <c>legal?doc=terms|privacy</c> mở từ Cài đặt → Pháp lý.</summary>
    public sealed class LegalScreen : ViewBase
    {
        protected override void Build()
        {
            var doc = LegalPresenter.Doc(Link.Arg("doc"), Loc.Current);
            var chrome = ScreenChrome.Build((RectTransform)transform, "legal", Ctx.Root);
            chrome.Title.text = doc.TitleText;
            LegalReader.Fill(Ui.ScrollV(chrome.Body, Tokens.Space4, out _), doc);
        }

        public override void Refresh() { }
        public override void Tick() { }
    }

    /// <summary>
    /// S56 §3 <c>account_delete</c>: ba bước, không có đường nào xóa bằng một chạm. Bước cuối đưa nội dung yêu cầu để sao chép
    /// vì máy chủ chưa có lệnh nhận yêu cầu; màn nói rõ là chưa gửi.
    /// </summary>
    public sealed class AccountDeleteScreen : ViewBase
    {
        ScreenChrome _chrome;
        RectTransform _content;
        UiButton _primary;
        InputField _word;
        int _step = 1;

        protected override void Build()
        {
            _chrome = ScreenChrome.Build((RectTransform)transform, "account_delete", Ctx.Root);
            _chrome.Title.text = Loc.Get("ui.del.title");
            _content = Ui.ScrollV(_chrome.Body, Tokens.Space3, out _);
            _primary = Ui.Button(_chrome.PrimaryHost, ButtonKind.Primary, "", "del.primary", new Vector2(176, Tokens.TouchMin));
            _primary.Clicked += Next;
            Show();
        }

        public override void Refresh() { }
        public override void Tick() { }

        /// <summary>Back lùi một bước trước khi rời màn; sau khi đã tạo yêu cầu thì rời màn luôn.</summary>
        public override bool OnBack()
        {
            if (_step != 2) return false;
            _step = 1;
            Show();
            return true;
        }

        void Next()
        {
            if (_step == 3)
            {
                GUIUtility.systemCopyBuffer = AccountDeletePresenter.Request(Ctx.Uid, Application.version, Loc.Current);
                Ctx.Root.Toast(Loc.Get("ui.del.copied"), ToastKind.Success);
                return;
            }
            if (_step == 2 && !AccountDeletePresenter.WordMatches(_word.text, Loc.Current)) return;
            _step++;
            Show();
        }

        void Show()
        {
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                var child = _content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            _word = null;
            var step = Text(Loc.Format("ui.del.step", ("n", Fmt.Number(_step, NumberStyle.Full, Loc.Current))), Tokens.TypeSmall, Tokens.TextTertiary);
            UxId.Tag(step.gameObject, "del.step");
            string word = Loc.Get("ui.del.word");
            _primary.SetDanger(_step == 2);
            if (_step == 1)
            {
                Text(Loc.Get("ui.del.1.lead"), Tokens.TypeLabel, Tokens.TextPrimary);
                var list = Ui.Image(_content, "List", Tokens.BgRaised, Tokens.RadiusM);
                Ui.Column(list.rectTransform, Tokens.Space2).padding = new RectOffset(16, 16, 12, 12);
                foreach (var key in new[] { "ui.del.1.a", "ui.del.1.b", "ui.del.1.c", "ui.del.1.d" })
                    Ui.Text(list.rectTransform, "Item", "• " + Loc.Get(key), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
                _primary.SetLabel(Loc.Get("ui.del.continue"));
                _primary.SetEnabled(true);
            }
            else if (_step == 2)
            {
                Text(Loc.Format("ui.del.2.lead", ("word", word)), Tokens.TypeLabel, Tokens.TextPrimary);
                _word = SystemInput.Create(_content, "del.word", word, 16);
                _word.onValueChanged.AddListener(_ => CheckWord());
                _primary.SetLabel(Loc.Get("ui.del.create"));
                CheckWord();
            }
            else
            {
                Text(Loc.Get("ui.del.3.lead"), Tokens.TypeLabel, Tokens.TextPrimary);
                bool web = !string.IsNullOrEmpty(LegalInfo.DeletionUrl);
                Text(Loc.Get(web ? "ui.del.3.body_web" : "ui.del.3.body"), Tokens.TypeBody, Tokens.TextSecondary);
                var box = Ui.Image(_content, "Request", Tokens.BgRaised, Tokens.RadiusM);
                UxId.Tag(box.gameObject, "del.request");
                Ui.Column(box.rectTransform, 0).padding = new RectOffset(16, 16, 12, 12);
                Ui.Text(box.rectTransform, "Text", AccountDeletePresenter.Request(LeaderPresenter.ShortUid(Ctx.Uid), Application.version, Loc.Current),
                    Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.UpperLeft, true);
                if (web)
                {
                    var row = Ui.Node("Web", _content);
                    Ui.WrapRow(row, Tokens.Space2);
                    var open = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.del.open_web"), "del.open_web");
                    Ui.FitWidth(open, 140);
                    open.Clicked += () => Application.OpenURL(LegalInfo.DeletionUrl);
                }
                _primary.SetLabel(Loc.Get("ui.del.copy"));
                _primary.SetEnabled(true);
            }
            Ui.FitWidth(_primary, 176);
        }

        void CheckWord() => _primary.SetEnabled(AccountDeletePresenter.WordMatches(_word.text, Loc.Current),
            Loc.Format("ui.del.need_word", ("word", Loc.Get("ui.del.word"))));

        Text Text(string value, int size, Color color) => Ui.Text(_content, "Text", value, size, color, TextAnchor.UpperLeft, true);
    }

    /// <summary>Ô nhập một dòng 48 dp trên nền giấy, dùng ở màn khởi động và xóa tài khoản.</summary>
    public static class SystemInput
    {
        public static InputField Create(RectTransform parent, string uxId, string placeholder, int limit)
        {
            var bg = Ui.Image(parent, "Input", Tokens.BgRaised, Tokens.RadiusM, raycast: true);
            Ui.Size(bg, null, Tokens.TouchMin);
            UxId.Tag(bg.gameObject, uxId);
            // InputField cần một Text đứng riêng để tự cuộn theo con trỏ; mặt nạ giữ chữ dài trong ô.
            var mask = Ui.Node("Area", bg.rectTransform);
            Ui.Stretch(mask, 12, 12, 4, 4);
            mask.gameObject.AddComponent<RectMask2D>();
            var text = Ui.Text(mask, "Text", "", Tokens.TypeLabel, Tokens.TextPrimary, TextAnchor.MiddleLeft);
            Ui.Stretch(text.rectTransform);
            text.supportRichText = false;
            var hint = Ui.Text(mask, "Placeholder", placeholder, Tokens.TypeBody, Tokens.TextDisabled, TextAnchor.MiddleLeft, true);
            Ui.Stretch(hint.rectTransform);
            var field = bg.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = hint;
            field.lineType = InputField.LineType.SingleLine;
            field.characterLimit = limit;
            return field;
        }
    }
}
