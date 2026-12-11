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
    /// để sao chép). Xong thì mờ 300 ms rồi gọi <c>onDone</c>. Bản khung: các bước là giả, chỉ bước phiên lỗi khi tắt mạng giả.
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

            var logo = Ui.Image(safe, "Logo", Color.clear);
            Ui.Place(logo.rectTransform, Ui.Center, new Vector2(0, 56), new Vector2(320, 160));
            UxId.Tag(logo.gameObject, "boot.logo");
            if (!Skin.Apply(logo, "logo.dravio"))
            {
                // Chữ giữ chỗ cho logo tới khi có art đã duyệt.
                var word = Ui.Text(logo.rectTransform, "Word", "DRAVIO", Tokens.TypeDisplay, Tokens.BrandPrimary, TextAnchor.MiddleCenter, false, FontStyle.Bold);
                Ui.Stretch(word.rectTransform);
            }

            o._bar = Ui.Bar(safe, "Progress", Tokens.BrandPrimary, 12);
            var barRt = (RectTransform)o._bar.transform;
            barRt.anchorMin = new Vector2(0.25f, 0);
            barRt.anchorMax = new Vector2(0.75f, 0);
            barRt.pivot = new Vector2(0.5f, 0);
            barRt.anchoredPosition = new Vector2(0, 112);
            barRt.sizeDelta = new Vector2(0, 12);
            UxId.Tag(o._bar.gameObject, "boot.progress");

            o._tipText = Ui.Text(safe, "Tip", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter, true);
            Ui.Place(o._tipText.rectTransform, Ui.BottomCenter, new Vector2(0, 76), new Vector2(560, 24));
            UxId.Tag(o._tipText.gameObject, "boot.tip");

            o._status = Ui.Text(safe, "Status", "", Tokens.TypeCaption, Tokens.Warning, TextAnchor.MiddleCenter, true);
            Ui.Place(o._status.rectTransform, Ui.BottomCenter, new Vector2(0, 132), new Vector2(560, 18));

            o._retry = Ui.Button(safe, ButtonKind.Secondary, Loc.Get("ui.btn.retry"), "boot.retry", new Vector2(160, 48));
            Ui.Place((RectTransform)o._retry.transform, Ui.BottomCenter, new Vector2(0, 20), new Vector2(160, 48));
            o._retry.Clicked += o.Retry;

            o._version = Ui.Text(safe, "Version", "", Tokens.TypeCaption, Tokens.TextTertiary, TextAnchor.LowerRight);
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
            for (_step = BootStep.Version; _step < BootStep.Done; )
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
            _bar.Set(_step == BootStep.Done ? 1f : vm.Progress01);
            _tipText.text = vm.TipText;
            _status.text = vm.StatusText ?? "";
            _retry.SetLabel(Loc.Get("ui.btn.retry"));
            _retry.gameObject.SetActive(vm.ShowRetry);
            _version.text = vm.VersionText;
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
