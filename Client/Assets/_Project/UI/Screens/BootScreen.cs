using System;
using System.Collections;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// S01 <c>boot</c> (UX08 A1, W52) trên lớp hệ thống: nền tĩnh, logo 160, thanh tải 50% rộng cao 12 theo bước thật,
    /// mẹo ≤ 80 ký tự, Thử lại khi lỗi mạng hoặc bước quá 10 giây, góc dưới phải phiên bản + mã rút gọn (giữ 2 giây
    /// để sao chép). Xong thì mờ 300 ms rồi gọi <c>onDone</c>. Phiên chơi đã nhận đảo từ máy chủ trước khi mở màn này.
    /// </summary>
    public sealed class BootScreen : MonoBehaviour
    {
        /// <summary>Thời gian giả của mỗi bước (giây), đủ để thấy thanh tải đi theo bước.</summary>
        static readonly float[] FakeSeconds = { 0.35f, 0.35f, 0.45f, 0.35f };

        GameContext _ctx;
        Action _onDone;
        BootStep _step;
        bool _failed;
        float _stepStart;
        int _tip;
        ProgressBar _bar;
        Text _tipText, _status, _version;
        UiButton _retry;
        CanvasGroup _group;
        RectTransform _safe, _viewport, _content, _logo, _footer;
        Vector2 _layoutSize;

        public static BootScreen Create(RectTransform layer, GameContext ctx, Action onDone)
        {
            var host = Ui.Node("Boot", layer);
            Ui.Stretch(host);
            UxId.Tag(host.gameObject, "boot");
            var bg = Ui.Image(host, "Bg", Tokens.Pal("boot.bg", "#14202A"), 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            Skin.Apply(bg, "bg.boot");
            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var o = host.gameObject.AddComponent<BootScreen>();
            o._ctx = ctx;
            o._onDone = onDone;
            o._group = host.gameObject.AddComponent<CanvasGroup>();
            o._tip = UnityEngine.Random.Range(0, BootPresenter.TipCount);
            o._safe = safe;
            o._viewport = Ui.Node("BootDetails", safe);
            o._content = Ui.ScrollV(o._viewport, Tokens.Space4, out _);
            var column = o._content.GetComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.UpperCenter;
            column.childForceExpandWidth = false;
            o._footer = Ui.Node("Footer", safe);

            var logo = Ui.Image(o._content, "Logo", Color.clear);
            o._logo = logo.rectTransform;
            Ui.Size(logo, 320, 160);
            UxId.Tag(logo.gameObject, "boot.logo");
            if (!Skin.Apply(logo, "logo.dravio"))
            {
                // Chữ giữ chỗ cho logo tới khi có art đã duyệt.
                var word = Ui.Text(logo.rectTransform, "Word", "DRAVIO", Tokens.TypeDisplay, Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(word.rectTransform);
            }

            o._bar = Ui.Bar(o._content, "Progress", Tokens.BrandPrimary, 12);
            Ui.Size(o._bar, 320, 12);
            UxId.Tag(o._bar.gameObject, "boot.progress");

            o._tipText = Ui.Text(o._content, "Tip", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            UxId.Tag(o._tipText.gameObject, "boot.tip");

            o._status = Ui.Text(o._content, "Status", "", Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleCenter, true);
            o._status.transform.SetSiblingIndex(1);

            o._retry = Ui.Button(o._footer, ButtonKind.Secondary, Loc.Get("ui.btn.retry"), "boot.retry", new Vector2(160, 48));
            Ui.Place((RectTransform)o._retry.transform, Ui.BottomCenter, new Vector2(0, 20), new Vector2(160, 48));
            o._retry.Clicked += o.Retry;

            o._version = Ui.Text(o._footer, "Version", "", Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.MiddleRight, true);
            Ui.Place(o._version.rectTransform, Ui.BottomRight, new Vector2(-12, 8), new Vector2(240, 48));
            o._version.raycastTarget = true;
            UxId.Tag(o._version.gameObject, "boot.version");
            var hold = o._version.gameObject.AddComponent<HoldToCopy>();
            hold.Ctx = ctx;

            o.StartCoroutine(o.Run());
            return o;
        }

        IEnumerator Run()
        {
            // IslandStartup already established the campaign session. Only
            // isolated shell tests simulate loading and reconnect steps here.
            for (_step = _ctx.Campaign ? BootStep.Done : BootStep.Version; _step < BootStep.Done; )
            {
                _stepStart = Time.unscaledTime;
                _failed = false;
                Refresh();
                yield return new WaitForSecondsRealtime(FakeSeconds[(int)_step]);
                // Bước 3 (làm mới token / tạo khách) cần mạng: mạng giả tắt thì dừng ở đây với Thử lại.
                if (_step == BootStep.Session && !_ctx.State.Online)
                {
                    _failed = true;
                    Refresh();
                    while (_failed) yield return null;
                    continue;
                }
                _step++;
            }
            Refresh();
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                _group.alpha = 1f - t / 0.3f;
                yield return null;
            }
            gameObject.SetActive(false);
            Destroy(gameObject);
            _onDone?.Invoke();
        }

        void Retry()
        {
            _failed = false; // Run thử lại đúng bước đang dừng
            _stepStart = Time.unscaledTime;
        }

        void Update()
        {
            if (_step < BootStep.Done) Refresh();
        }

        void Refresh()
        {
            var vm = BootPresenter.View(_step, _failed, Time.unscaledTime - _stepStart, _tip, Application.version,
                _ctx.State.Account.Uid, Loc.Current);
            bool changed = _tipText.text != vm.TipText || _status.text != (vm.StatusText ?? "") ||
                _version.text != vm.VersionText || _retry.gameObject.activeSelf != vm.ShowRetry || _safe.rect.size != _layoutSize;
            _bar.Set(_step == BootStep.Done ? 1f : vm.Progress01);
            _tipText.text = vm.TipText;
            _status.text = vm.StatusText ?? "";
            _status.gameObject.SetActive(!string.IsNullOrEmpty(_status.text));
            _retry.SetLabel(Loc.Get("ui.btn.retry"));
            _retry.gameObject.SetActive(vm.ShowRetry);
            _version.text = vm.VersionText;
            if (changed) Layout();
        }

        void Layout()
        {
            _layoutSize = _safe.rect.size;
            float safeWidth = _safe.rect.width > 0 ? _safe.rect.width : Tokens.CanvasDp.x;
            float safeHeight = _safe.rect.height > 0 ? _safe.rect.height : Tokens.CanvasDp.y;
            float width = Mathf.Max(1, Mathf.Min(560, safeWidth - 2 * Tokens.HudMargin));
            bool retry = _retry.gameObject.activeSelf;
            float retryWidth = Mathf.Min(width, Mathf.Max(160, _retry.Label.preferredWidth + 24));
            ((RectTransform)_retry.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, retryWidth);
            float retryHeight = retry ? _retry.preferredHeight : 0;
            bool stacked = retry && width - retryWidth - Tokens.Space4 < 160;
            float versionWidth = !retry || stacked ? width : width - retryWidth - Tokens.Space4;
            float versionHeight = Mathf.Max(Tokens.TouchMin, Ui.TextHeight(_version, versionWidth));
            float footerHeight = stacked ? versionHeight + Tokens.Space2 + retryHeight : Mathf.Max(versionHeight, retryHeight);
            Ui.Place(_footer, Ui.BottomCenter, new Vector2(0, Tokens.HudMargin), new Vector2(width, footerHeight));
            Ui.Place(_version.rectTransform, Ui.BottomRight, new Vector2(0, stacked ? retryHeight + Tokens.Space2 : 0),
                new Vector2(versionWidth, versionHeight));
            Ui.Place((RectTransform)_retry.transform, Ui.BottomLeft, Vector2.zero, new Vector2(retryWidth, retryHeight));
            float detailsHeight = Mathf.Max(1, safeHeight - 2 * Tokens.HudMargin - footerHeight - Tokens.Space4);
            Ui.Place(_viewport, Ui.TopCenter, new Vector2(0, -Tokens.HudMargin), new Vector2(width, detailsHeight));
            Ui.Size(_logo, Mathf.Min(320, width), 160);
            Ui.Size(_bar, Mathf.Min(width, safeWidth * .5f), 12);
            Ui.Size(_tipText, width, Ui.TextHeight(_tipText, width));
            Ui.Size(_status, width, Ui.TextHeight(_status, width));
        }

        /// <summary>Giữ 2 giây trên dòng phiên bản: sao chép mã người chơi đầy đủ (hỗ trợ khi không vào được game).</summary>
        sealed class HoldToCopy : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            [System.NonSerialized] public GameContext Ctx;
            float _down = -1;

            public void OnPointerDown(PointerEventData e) { if (e != null && e.button == PointerEventData.InputButton.Left) _down = Time.unscaledTime; }
            public void OnPointerUp(PointerEventData e) => _down = -1;
            public void OnPointerExit(PointerEventData e) => _down = -1;

            void Update()
            {
                if (_down < 0 || Time.unscaledTime - _down < BootPresenter.HoldToCopySeconds) return;
                _down = -1;
                var uid = Ctx?.State?.Account?.Uid;
                if (string.IsNullOrEmpty(uid)) return;
                GUIUtility.systemCopyBuffer = uid;
                Ctx.Root.Toast(Loc.Get("ui.boot.copied"), ToastKind.Info);
            }
        }
    }
}
