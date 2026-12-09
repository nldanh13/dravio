using System;
using System.Collections;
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
    /// Màn hệ thống L5 (K7, S01-system §2): nền tối phủ toàn màn, minh họa 120 dp, tiêu đề 26 sp, thân 16 sp ≤ 3 dòng,
    /// một nút chính 64 dp ở dưới giữa, không có ×. Chặn chạm mọi lớp dưới; Back không làm gì.
    /// </summary>
    public sealed class SystemOverlay : MonoBehaviour
    {
        GameContext _ctx;
        public SystemKind Kind { get; private set; }
        long _endAt;
        bool _pending;
        int _attempt;
        float _autoRetry;
        Text _icon, _title, _body;
        UiButton _primary, _secondary;

        public static SystemOverlay Create(RectTransform layer, GameContext ctx, SystemKind kind, long maintenanceEndAt)
        {
            var host = Ui.Node("System_" + SystemPresenter.Id(kind), layer);
            Ui.Stretch(host);
            var bg = Ui.Image(host, "Bg", Tokens.BgPanelOpaque, 0, raycast: true);
            Ui.Stretch(bg.rectTransform);
            var safe = Ui.Node("Safe", host);
            Ui.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var o = host.gameObject.AddComponent<SystemOverlay>();
            o._ctx = ctx;
            o.Kind = kind;
            o._endAt = maintenanceEndAt;
            UxId.Tag(host.gameObject, SystemPresenter.Id(kind));

            var col = Ui.Node("Column", safe);
            Ui.Place(col, Ui.Center, new Vector2(0, 0), new Vector2(480, 416));
            var layout = Ui.Column(col, Tokens.Space4);
            layout.childAlignment = TextAnchor.MiddleCenter;

            var ring = Ui.Ring(col, "Icon", Tokens.TextSecondary, 60, 4);
            Ui.Size(ring, 120, 120);
            UxId.Tag(ring.gameObject, "sys.icon");
            o._icon = Ui.Text(ring.rectTransform, "Glyph", "", Tokens.TypeDisplay, Tokens.TextPrimary, TextAnchor.MiddleCenter);
            Ui.Stretch(o._icon.rectTransform);
            // Minh họa 120 dp từ skin (đã duyệt) thay vòng + ký hiệu tạm.
            if (Skin.Apply(ring, "illus.sys." + SystemPresenter.Id(kind))) o._icon.gameObject.SetActive(false);

            o._title = Ui.Text(col, "Title", "", Tokens.TypeTitle, Tokens.TextPrimary, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UxId.Tag(o._title.gameObject, "sys.title");
            o._body = Ui.Text(col, "Body", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.UpperCenter, true);
            UxId.Tag(o._body.gameObject, "sys.body");

            o._primary = Ui.Button(col, ButtonKind.Primary, "", "sys.primary", new Vector2(240, 64));
            Ui.Size(o._primary, 240, 64);
            o._primary.Clicked += o.OnPrimary;
            o._secondary = Ui.Button(col, ButtonKind.Secondary, "", "sys.secondary", new Vector2(240, 48));
            Ui.Size(o._secondary, 240, 48);
            o._secondary.Clicked += Application.Quit;
            o.Refresh();
            return o;
        }

        public void Refresh()
        {
            var vm = SystemPresenter.View(Kind, _endAt, Loc.Current,
                t => Fmt.ClockTime(DateTimeOffset.FromUnixTimeSeconds(t).ToLocalTime().DateTime), _pending);
            _icon.text = vm.IconText;
            _title.text = vm.TitleText;
            _body.text = vm.BodyText;
            ActionBinder.Apply(_primary, vm.Primary);
            Ui.FitWidth(_primary, 240);
            _secondary.gameObject.SetActive(vm.Secondary != null);
            if (vm.Secondary != null) ActionBinder.Apply(_secondary, vm.Secondary);
        }

        void Update()
        {
            if (Kind != SystemKind.OfflineFull || _pending) return;
            _autoRetry += Time.unscaledDeltaTime;
            if (_autoRetry >= SystemPresenter.RetryDelay(_attempt)) StartCoroutine(Retry());
        }

        void OnPrimary()
        {
            if (_pending) return;
            switch (Kind)
            {
                case SystemKind.ForceUpdate:
                    // Đường dẫn cửa hàng theo nền tảng chưa có nguồn (H06 §2): báo thay vì mở trang trống.
                    _ctx.Root.Toast(Loc.Get("ui.sys.store_missing"), ToastKind.Info);
                    break;
                case SystemKind.TakeoverRequired:
                    Takeover();
                    break;
                default:
                    StartCoroutine(Retry());
                    break;
            }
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
            if (Kind != SystemKind.OfflineFull || _ctx.State.Online)
            {
                _ctx.Root.HideSystem();
                yield break;
            }
            Refresh();
        }
    }
}
