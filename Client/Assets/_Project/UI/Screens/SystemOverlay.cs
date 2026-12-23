using System;
using System.Collections;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    /// <summary>
    /// Màn hệ thống L5 (K7, S01-system §2) dạng popup: nền tối 55% chặn chạm mọi lớp dưới, <see cref="SystemCard"/> giữa màn,
    /// một nút vàng và một nút phụ. Popup mạng và bảo trì có Đóng; xung đột phiên chỉ có vào lại hoặc thoát.
    /// </summary>
    public sealed class SystemOverlay : MonoBehaviour
    {
        GameContext _ctx;
        public SystemKind Kind { get; private set; }
        long _endAt;
        bool _pending;
        int _attempt;
        float _autoRetry;
        SystemCard _card;

        public static SystemOverlay Create(RectTransform layer, GameContext ctx, SystemKind kind, long maintenanceEndAt)
        {
            string id = SystemPresenter.Id(kind);
            var host = Ui.Node("System_" + id, layer);
            Ui.Stretch(host);
            UxId.Tag(host.gameObject, id);
            var o = host.gameObject.AddComponent<SystemOverlay>();
            o._ctx = ctx;
            o.Kind = kind;
            o._endAt = maintenanceEndAt;
            o._card = SystemCard.Create(host);
            // Minh họa từ skin (đã duyệt) khi có, không thì ký hiệu tạm; Đang nối lại dùng chung hình với Mất kết nối.
            o._card.Icon(o.Model().IconText, "illus.sys." + (kind == SystemKind.Reconnecting ? "offline_full" : id));
            o._card.Primary.Clicked += o.OnPrimary;
            o._card.Secondary.Clicked += o.OnSecondary;
            o._card.ScrimTapped += o.OnScrim;
            o.Refresh();
            return o;
        }

        SystemScreenVM Model() => SystemPresenter.View(Kind, _endAt, Loc.Current,
            t => Fmt.ClockTime(DateTimeOffset.FromUnixTimeSeconds(t).ToLocalTime().DateTime), _pending);

        public void Refresh()
        {
            var vm = Model();
            if (_ctx.CampaignRemoteRealm && Kind == SystemKind.AuthRequired)
            {
                vm.BodyText = Loc.Get("ui.sys.realm_invite_reopen");
                vm.Primary.LabelText = Loc.Get("ui.btn.quit");
                vm.Secondary = null;
            }
            _card.Title.text = vm.TitleText;
            _card.Body.text = vm.BodyText;
            ActionBinder.Apply(_card.Primary, vm.Primary);
            _card.Secondary.gameObject.SetActive(vm.Secondary != null);
            if (vm.Secondary != null) ActionBinder.Apply(_card.Secondary, vm.Secondary);
            _card.Layout();
        }

        void Update()
        {
            if (_pending) return;
            // Đang nối lại: CommandBus tự thử theo nhịp riêng trong 30 giây đầu.
            float delay = Kind == SystemKind.OfflineFull ? SystemPresenter.RetryDelay(_attempt)
                : Kind == SystemKind.Maintenance && _ctx.Campaign ? SystemPresenter.MaintenanceRetrySeconds : -1;
            if (delay < 0) return;
            _autoRetry += Time.unscaledDeltaTime;
            if (_autoRetry >= delay) StartCoroutine(Retry());
        }

        void OnSecondary()
        {
            if (SystemPresenter.Dismissible(Kind)) _ctx.Root.DismissSystem();
            else QuitCampaign();
        }

        void OnScrim()
        {
            if (SystemPresenter.Dismissible(Kind)) _ctx.Root.DismissSystem();
        }

        void OnPrimary()
        {
            if (_pending) return;
            if (_ctx.CampaignRemoteRealm && Kind == SystemKind.AuthRequired)
            {
                // Keep any durable pending envelope: quit, then enter the
                // replacement invitation during the next startup.
                QuitCampaign();
                return;
            }
            switch (Kind)
            {
                case SystemKind.ForceUpdate:
                    // Đường dẫn cửa hàng theo nền tảng chưa có nguồn (H06 §2): báo thay vì mở trang trống.
                    _ctx.Root.Toast(Loc.Get("ui.sys.store_missing"), ToastKind.Info);
                    break;
                case SystemKind.PendingStorage:
                    QuitCampaign();
                    break;
                case SystemKind.TakeoverRequired:
                    Takeover();
                    break;
                default:
                    StartCoroutine(Retry());
                    break;
            }
        }

        static void QuitCampaign()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>session.takeover với xác nhận tường minh; xong thì đồng bộ lại (bootstrap ready), không mất việc đang chạy.</summary>
        void Takeover()
        {
            _pending = true;
            Refresh();
            bool sent = _ctx.Bus.Send(SystemPresenter.TakeoverEndpoint, null, "session.takeover", r =>
            {
                _pending = false;
                if (!r.Accepted) { Refresh(); return; }
                _ctx.Root.HideSystem();
                _ctx.Bus.Resync();
            }, SystemPresenter.TakeoverPayload(_ctx.State.SessionEpoch), force: true);
            if (!sent)
            {
                _pending = false;
                Refresh();
            }
        }

        /// <summary>
        /// Chưa có lớp Network/Auth: thử lại = chờ một nhịp rồi xem lại trạng thái. Mất mạng chỉ đóng khi mạng về;
        /// bảo trì và phiên bị thay thì coi như bootstrap lại thành công.
        /// </summary>
        IEnumerator Retry()
        {
            _pending = true;
            Refresh();
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_ctx.Campaign && (SystemPresenter.Dismissible(Kind) || Kind == SystemKind.SessionInUse || Kind == SystemKind.SessionReplaced ||
                Kind == SystemKind.AuthRequired || Kind == SystemKind.SyncBlocked))
            {
                if (!_ctx.CampaignBusy) _ctx.Bus.Resync();
                // Only a confirmed read can dismiss this screen. In particular
                // an explicit 409 must not become the demo takeover flow.
                while (_ctx.CampaignBusy) yield return null;
                _pending = false;
                _autoRetry = 0;
                _attempt++;
                if (_ctx.State.Online) _ctx.Root.HideSystem();
                else Refresh();
                yield break;
            }
#endif
            yield return new WaitForSecondsRealtime(0.8f);
            _pending = false;
            _autoRetry = 0;
            _attempt++;
            if (Kind == SystemKind.SessionReplaced)
            {
                // F-17: Vào lại trên máy này → bootstrap lại → máy chủ trả takeover_required → xác nhận tường minh.
                _ctx.Root.HideSystem();
                _ctx.Root.ShowSystem(SystemKind.TakeoverRequired);
                yield break;
            }
            if (!SystemPresenter.IsNetwork(Kind) || _ctx.State.Online)
            {
                _ctx.Root.HideSystem();
                yield break;
            }
            Refresh();
        }
    }
}
