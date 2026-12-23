using System;
using System.Collections;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// S01 <c>boot</c> (UX08 A1, W52) trên lớp hệ thống, dùng <see cref="BootFrame"/>: logo, việc đang làm, thanh tải theo bước
    /// thật, mẹo ≤ 80 ký tự, Thử lại khi lỗi mạng hoặc bước quá 10 giây, góc dưới phải phiên bản + mã rút gọn (giữ 2 giây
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
        BootFrame _frame;
        CanvasGroup _group;

        public static BootScreen Create(RectTransform layer, GameContext ctx, Action onDone)
        {
            var host = Ui.Node("Boot", layer);
            Ui.Stretch(host);
            UxId.Tag(host.gameObject, "boot");
            var o = host.gameObject.AddComponent<BootScreen>();
            o._ctx = ctx;
            o._onDone = onDone;
            o._group = host.gameObject.AddComponent<CanvasGroup>();
            o._frame = BootFrame.Build(host);
            o._frame.Retry.Clicked += o.Retry;
            o._frame.Version.raycastTarget = true;
            o._frame.Version.gameObject.AddComponent<HoldToCopy>().Ctx = ctx;
            // Phiên chơi thật: đảo đã nhận xong ở màn trước, chỉ còn dựng cảnh.
            o._step = ctx.Campaign ? BootStep.Island : BootStep.Version;
            o._stepStart = Time.unscaledTime;
            o.Refresh();
            o.StartCoroutine(o.Run());
            return o;
        }

        IEnumerator Run()
        {
            if (_ctx.Campaign)
            {
                // Hai khung đầu của đảo dựng dưới màn tải, người chơi không thấy cảnh dở dang.
                yield return null;
                yield return null;
                _step = BootStep.Done;
            }
            // IslandStartup already established the campaign session. Only
            // isolated shell tests simulate loading and reconnect steps here.
            while (_step < BootStep.Done)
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
            if (!DisplaySettings.ReducedMotion) yield return new WaitForSecondsRealtime(ProgressBar.SmoothSeconds);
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
            var vm = BootPresenter.View(_step, _failed, Time.unscaledTime - _stepStart, BootFrame.TipIndex, Application.version,
                _ctx.State.Account.Uid, Loc.Current);
            _frame.Show(vm.Progress01, vm.StatusText ?? vm.StageText, vm.StatusText != null, vm.TipText, vm.VersionText, vm.ShowRetry);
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
