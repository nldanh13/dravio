using System;
using Dravio.Core.Net;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Mọi thứ người chơi thấy từ lúc mở icon tới khi có đảo: khung khởi động (<see cref="BootFrame"/>), điều khoản lần đầu
    /// (S04), nhập mã mời và lỗi kết nối. Không biết gì về lớp mạng: App gọi Show… và nhận lại hành động của người chơi.
    /// Không hiện địa chỉ máy chủ hay mã lỗi.
    /// </summary>
    public sealed class LaunchScreen : MonoBehaviour
    {
        BootFrame _frame;
        RectTransform _host, _overlay;
        BootStep _step = BootStep.Version;
        bool _retrying;
        float _since;
        Action _retry;
        InputField _secret;
        SystemCard _card;
        Text _notice;
        string _noticeKey;
        InputField _birth;
        bool _terms, _privacy;
        Action _accepted;

        /// <summary>Canvas riêng, nằm dưới UiRoot (thứ tự 10+) để lúc đảo dựng xong BootScreen phủ lên cùng một hình.</summary>
        public static LaunchScreen Create()
        {
            var go = new GameObject("Launch", typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            CanvasFit.Apply(go.AddComponent<CanvasScaler>());
            go.AddComponent<GraphicRaycaster>();
            return Build((RectTransform)go.transform);
        }

        public static LaunchScreen Build(RectTransform parent)
        {
            var host = Ui.Node("LaunchHost", parent);
            Ui.Stretch(host);
            UxId.Tag(host.gameObject, "launch");
            var o = host.gameObject.AddComponent<LaunchScreen>();
            o._host = host;
            o._frame = BootFrame.Build(host);
            o._frame.Retry.Clicked += () => o._retry?.Invoke();
            o.Progress(BootStep.Version);
            return o;
        }

        /// <summary>Gỡ cả canvas (nếu do <see cref="Create"/> dựng).</summary>
        public void Close()
        {
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null && canvas.gameObject.name == "Launch" ? canvas.gameObject : gameObject;
            root.SetActive(false);
            Destroy(root);
        }

        // ── Tiến trình ────────────────────────────────────────────────────────────

        /// <param name="retrying">Lượt tự thử lại: giữ nguyên khung và báo mạng chậm, không bật hộp lỗi rồi tắt liên tục.</param>
        /// <param name="retry">Có thì hiện Thử lại (đang chờ giữa hai lượt); null khi yêu cầu đang chạy.</param>
        public void Progress(BootStep step, bool retrying = false, Action retry = null)
        {
            ClearOverlay();
            if (step != _step || retrying != _retrying) _since = Time.unscaledTime;
            _step = step;
            _retrying = retrying;
            _retry = retry;
            Draw();
        }

        void Draw()
        {
            bool slow = _retrying || (_step == BootStep.Session && Time.unscaledTime - _since > BootPresenter.SlowAfterSeconds);
            _frame.Show(BootPresenter.ProgressAt(_step), slow ? Loc.Get("ui.boot.slow") : BootPresenter.StageText(_step, Loc.Current), slow,
                BootPresenter.Tip(BootFrame.TipIndex, Loc.Current), Loc.Format("ui.boot.version_only", ("v", Application.version)), _retry != null);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
            if (_overlay == null) Draw();
        }

        // ── Hộp lỗi ───────────────────────────────────────────────────────────────

        public void Error(string titleKey, string bodyKey, string primaryKey, Action onPrimary)
        {
            var card = Overlay("launch.error");
            // Không đủ tuổi thì không vẽ hình mất mạng.
            if (titleKey != "ui.gate.too_young_title")
                card.Icon("☁", titleKey == "ui.sys.maintenance_title" ? "illus.sys.maintenance" : "illus.sys.offline_full");
            card.Title.text = Loc.Get(titleKey);
            card.Body.text = Loc.Get(bodyKey);
            card.Primary.SetLabel(Loc.Get(primaryKey ?? "ui.btn.quit"));
            if (onPrimary == null) card.Primary.Clicked += Quit;
            else
            {
                card.Primary.Clicked += onPrimary;
                card.Secondary.gameObject.SetActive(true);
                card.Secondary.SetLabel(Loc.Get("ui.btn.quit"));
                card.Secondary.Clicked += Quit;
            }
            card.Layout();
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ── Mã mời ────────────────────────────────────────────────────────────────

        /// <summary>Mã chỉ nằm trong ô nhập tới lúc gửi rồi bị xóa; không ghi đĩa, không in lại.</summary>
        public void Invite(string errorKey, Action<string> submit)
        {
            var card = Overlay("launch.invite");
            card.Title.text = Loc.Get("ui.campaign.invite_title");
            card.Body.text = Loc.Get("ui.campaign.invite_body");
            card.Extra.gameObject.SetActive(true);
            _secret = SystemInput.Create(card.Extra, "launch.invite.code", Loc.Get("ui.launch.invite_placeholder"), 96);
            _secret.contentType = InputField.ContentType.Custom;
            _secret.inputType = InputField.InputType.Password;
            _secret.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _notice = Ui.Text(card.Extra, "Notice", errorKey != null ? Loc.Get(errorKey) : "", Tokens.TypeSmall, Tokens.DangerText, TextAnchor.UpperLeft, true);
            UxId.Tag(_notice.gameObject, "launch.invite.error");
            card.Primary.SetLabel(Loc.Get("ui.campaign.invite_connect"));
            void Check()
            {
                // Dán từ tin nhắn hay kèm dấu cách, xuống dòng.
                bool ok = RealmInvitePolicy.ValidToken(_secret.text.Trim());
                card.Primary.SetEnabled(ok, Loc.Get("ui.launch.invite_invalid"));
            }
            _secret.onValueChanged.AddListener(_ => Check());
            card.Primary.Clicked += () =>
            {
                string code = _secret.text.Trim();
                if (!RealmInvitePolicy.ValidToken(code)) return;
                _secret.text = "";
                submit(code);
            };
            _notice.gameObject.SetActive(errorKey != null);
            ExplainLockedPrimary(card);
            Check();
            card.Layout();
        }

        // ── Điều khoản lần đầu (S04) ──────────────────────────────────────────────

        public void Legal(Action accepted)
        {
            _accepted = accepted;
            _terms = _privacy = false;
            if (LegalConsentStore.AgeBlocked) { Error("ui.gate.too_young_title", "ui.gate.too_young", null, null); return; }
            Gate();
        }

        void Gate()
        {
            var card = Overlay("launch.legal");
            card.Width = 560;
            card.Title.text = Loc.Get("ui.gate.title");
            card.Body.gameObject.SetActive(false);
            card.Extra.gameObject.SetActive(true);

            var year = Ui.Node("Birth", card.Extra);
            Ui.Row(year, Tokens.Space3);
            var label = Ui.Text(year, "Label", Loc.Get("ui.gate.birth"), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(label, null, null, 1);
            _birth = SystemInput.Create(year, "gate.birth", Loc.Get("ui.gate.birth_hint"), 4);
            Ui.Size(_birth, 160, Tokens.TouchMin, 0);
            _birth.keyboardType = TouchScreenKeyboardType.NumberPad;
            _birth.onValidateInput = (text, index, c) => c >= '0' && c <= '9' ? c : '\0';

            Agree(card.Extra, "gate.terms", "ui.gate.terms", LegalPresenter.Terms, v => _terms = v);
            Agree(card.Extra, "gate.privacy", "ui.gate.privacy", LegalPresenter.Privacy, v => _privacy = v);

            _notice = Ui.Text(card.Extra, "Notice", Loc.Get("ui.gate.note"), Tokens.TypeCaption, Tokens.TextSecondary, TextAnchor.UpperLeft, true);
            UxId.Tag(_notice.gameObject, "gate.note");
            card.Primary.SetLabel(Loc.Get("ui.gate.start"));
            card.Primary.Clicked += () =>
            {
                if (LegalPresenter.BirthYear(_birth.text, DateTime.Now.Year) == BirthYearState.TooYoung)
                {
                    LegalConsentStore.AgeBlocked = true;
                    Error("ui.gate.too_young_title", "ui.gate.too_young", null, null);
                    return;
                }
                LegalConsentStore.Accept();
                var go = _accepted;
                _accepted = null;
                ClearOverlay();
                go?.Invoke();
            };
            _birth.onValueChanged.AddListener(_ => Lock());
            ExplainLockedPrimary(card);
            Lock();
            card.Layout();
        }

        void Lock()
        {
            string key = LegalPresenter.BlockedKey(LegalPresenter.BirthYear(_birth.text, DateTime.Now.Year), _terms, _privacy);
            _card.Primary.SetEnabled(key == null, key != null ? Loc.Get(key) : null);
            // Vừa sửa xong mục còn thiếu thì trả lại dòng giải thích thường.
            _notice.text = Loc.Get("ui.gate.note");
            _notice.color = Tokens.TextSecondary;
            _card.Layout();
        }

        /// <summary>Một dòng: ô đánh dấu 48 dp (mặc định trống) + câu đồng ý chạm được + nút Xem mở toàn văn.</summary>
        void Agree(RectTransform parent, string uxId, string labelKey, string doc, Action<bool> changed)
        {
            var row = Ui.Node("Agree", parent);
            Ui.Row(row, Tokens.Space3);
            var box = Ui.Button(row, ButtonKind.Flat, "", uxId, new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            Ui.Size(box, Tokens.TouchMin, Tokens.TouchMin);
            box.SetSelected(false);
            var label = Ui.Text(row, "Label", Loc.Get(labelKey), Tokens.TypeBody, Tokens.TextPrimary, TextAnchor.MiddleLeft, true);
            Ui.Size(label, null, Tokens.TouchMin, 1);
            label.raycastTarget = true;
            bool on = false;
            void Toggle()
            {
                on = !on;
                box.SetLabel(on ? "✓" : "");
                box.SetSelected(on);
                changed(on);
                Lock();
            }
            box.Clicked += Toggle;
            var tap = label.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(Toggle);
            var read = Ui.Button(row, ButtonKind.Secondary, Loc.Get("ui.gate.read"), uxId + ".read", new Vector2(80, Tokens.TouchMin));
            Ui.FitWidth(read, 80);
            read.Clicked += () => Read(doc);
        }

        RectTransform _reader;

        /// <summary>Toàn văn phủ lên màn điều khoản; đóng lại thì các ô đã đánh dấu vẫn còn.</summary>
        void Read(string id)
        {
            if (_reader != null) return;
            var doc = LegalPresenter.Doc(id, Loc.Current);
            _reader = Ui.Node("Reader", _host);
            Ui.Stretch(_reader);
            var bg = Ui.Image(_reader, "Bg", Tokens.BgPanelOpaque, 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            var safe = Ui.Node("Safe", _reader);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            const float header = 52;
            var back = Ui.Button(safe, ButtonKind.Flat, "‹", "launch.reader.back", new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            Ui.Bold(back.Label, Tokens.TypeTitle);
            back.Label.fontSize = Tokens.TypeTitle;
            Ui.Place((RectTransform)back.transform, Ui.TopLeft, new Vector2(8, -2), new Vector2(Tokens.TouchMin, Tokens.TouchMin));
            back.Clicked += CloseReader;
            var title = Ui.Text(safe, "Title", doc.TitleText, Tokens.TypeHeading, Tokens.TextPrimary, TextAnchor.MiddleLeft, true, FontStyle.Bold);
            float titleWidth = Mathf.Max(1, (_host.rect.width > 0 ? _host.rect.width : Tokens.CanvasDp.x) - 2 * (Tokens.TouchMin + 16));
            float height = Mathf.Max(header, Ui.TextHeight(title, titleWidth) + 4);
            Ui.Place(title.rectTransform, Ui.TopLeft, new Vector2(16 + Tokens.TouchMin, 0), new Vector2(titleWidth, height));
            var area = Ui.Node("Area", safe);
            Ui.Stretch(area, Tokens.HudMargin, Tokens.HudMargin, height + Tokens.Space2, Tokens.HudMargin);
            LegalReader.Fill(Ui.ScrollV(area, Tokens.Space4, out _), doc);
            UxId.Tag(_reader.gameObject, "launch.reader");
        }

        void CloseReader()
        {
            if (_reader == null) return;
            _reader.gameObject.SetActive(false);
            Destroy(_reader.gameObject);
            _reader = null;
        }

        /// <summary>Back của Android: đóng trang đang đọc; các hộp khác của màn khởi động không đóng bằng Back.</summary>
        public void Back() => CloseReader();

        // ── Khung hộp ─────────────────────────────────────────────────────────────

        SystemCard Overlay(string uxId)
        {
            ClearOverlay();
            _overlay = Ui.Node("Overlay", _host);
            Ui.Stretch(_overlay);
            return _card = SystemCard.Create(_overlay, uxId);
        }

        void ClearOverlay()
        {
            CloseReader();
            if (_secret != null) _secret.text = "";
            _secret = null;
            _birth = null;
            _card = null;
            _notice = null;
            if (_overlay == null) return;
            _overlay.gameObject.SetActive(false);
            Destroy(_overlay.gameObject);
            _overlay = null;
        }

        Action<string> _explain;

        /// <summary>Chưa có UiRoot nên lý do nút khóa (D21.31) hiện ngay trong hộp thay cho toast.</summary>
        void ExplainLockedPrimary(SystemCard card)
        {
            _explain = reason =>
            {
                if (_notice == null || string.IsNullOrEmpty(reason)) return;
                _notice.gameObject.SetActive(true);
                _notice.text = reason;
                _notice.color = Tokens.DangerText;
                card.Layout();
            };
            UiButton.ShowDisabledReason = _explain;
        }

        void OnDestroy()
        {
            if (_explain != null && UiButton.ShowDisabledReason == _explain) UiButton.ShowDisabledReason = null;
        }
    }
}
