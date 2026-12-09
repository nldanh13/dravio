using System;
using System.Collections;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Mọi lệnh ghi đi qua đây (H01 quy tắc vàng 2). Bản khung dùng máy chủ giả có độ trễ để thấy trạng thái chờ:
    /// đánh dấu mục tiêu đang chờ, gửi một request_id, chỉ đổi kho khi có biên nhận, rồi bỏ đánh dấu.
    /// Khi có Network thật thì thay FakeServer bằng ApiClient + IdempotencyStore, giữ nguyên chỗ gọi.
    /// </summary>
    public sealed class CommandBus : MonoBehaviour
    {
        public float FakeLatencySeconds = 0.8f;

        GameContext _ctx;
        FakeServer _server;
        float _advanceTimer;

        public void Init(GameContext ctx, FakeServer server)
        {
            _ctx = ctx;
            _server = server;
        }

        /// <summary>Thời gian giả của session.delta sau khi có mạng lại (trạng thái syncing → ready).</summary>
        public float FakeSyncSeconds = 1.2f;

        /// <summary>Lệnh đã gửi nhưng chưa rõ kết quả (mất mạng giữa chừng): chỉ gửi lại đúng request_id này.</summary>
        sealed class Unresolved
        {
            public string RequestId, Endpoint, TargetId, Payload, PendingKey;
            public Action<FakeReceipt> OnDone;
            public bool PendingShown;
        }

        Unresolved _unresolved;
        bool _wasOnline = true;

        /// <param name="pendingKey">Mục tiêu đang chờ, ví dụ "feed:DRG_A2"; cùng khóa thì không gửi lần hai.</param>
        /// <param name="force">Chỉ session.takeover: gửi cả khi đang chặn ghi vì phiên (vẫn cần mạng).</param>
        public bool Send(string endpoint, string targetId, string pendingKey, Action<FakeReceipt> onDone = null, string payload = null,
            bool force = false)
        {
            var s = _ctx.State;
            string block = SystemPresenter.MutationBlock(s, pendingKey);
            if (force && block != "error.OFFLINE" && block != "") block = null;
            if (block != null)
            {
                // Chạm lúc mất mạng: báo "chưa gửi", không xếp hàng để gửi sau (MOBILE_RECONNECT_V1 §4).
                if (block.Length > 0) _ctx.Root.Toast(Loc.Get(block), block == "error.OFFLINE" ? ToastKind.Error : ToastKind.Info);
                return false;
            }
            s.Pending.Add(pendingKey);
            s.NotifyChanged();
            StartCoroutine(Resolve(new Unresolved
            {
                RequestId = Guid.NewGuid().ToString("N"), Endpoint = endpoint, TargetId = targetId, Payload = payload,
                PendingKey = pendingKey, OnDone = onDone,
            }));
            return true;
        }

        /// <summary>
        /// Có mạng lại: phiên ở trạng thái syncing (khóa ghi), giả session.delta, rồi ready; sau đó gửi lại lệnh chưa rõ
        /// kết quả với đúng request_id cũ. Máy chủ trả lại biên nhận cũ nếu đã ghi, không cộng hai lần.
        /// </summary>
        IEnumerator Reconnect()
        {
            _ctx.State.Syncing = true;
            _ctx.State.NotifyChanged();
            yield return new WaitForSecondsRealtime(FakeSyncSeconds);
            if (!_ctx.State.Online) yield break;
            _ctx.State.Syncing = false;
            _ctx.State.NotifyChanged();
            var u = _unresolved;
            _unresolved = null;
            if (u != null) StartCoroutine(Resolve(u));
        }

        /// <summary>Nút "Đồng bộ lại" của hộp lỗi trận: làm mới trạng thái như khi vừa có mạng lại.</summary>
        public void Resync()
        {
            if (_ctx.State.Online && !_ctx.State.Syncing) StartCoroutine(Reconnect());
        }

        void Update()
        {
            if (_ctx == null || _server == null) return;
            bool online = _ctx.State.Online;
            if (online != _wasOnline)
            {
                _wasOnline = online;
                if (online) StartCoroutine(Reconnect());
                else if (_ctx.State.Syncing)
                {
                    _ctx.State.Syncing = false;
                    _ctx.State.NotifyChanged();
                }
            }
            _advanceTimer += Time.unscaledDeltaTime;
            if (_advanceTimer < 1f) return;
            _advanceTimer = 0f;
            // Giả delta máy chủ: việc nâng cấp tới giờ thì máy chủ chốt, client chỉ nhận kết quả.
            var done = _server.AdvanceTo(_ctx.Now);
            if (done.Count == 0) return;
            _ctx.State.NotifyChanged();
            foreach (var c in done)
            {
                if (c.Breed) _ctx.Root.Toast(Loc.Get("ui.toast.breed_done"), ToastKind.Success);
                else _ctx.Root.Toast(Loc.Format("ui.toast.upgrade_done", ("building", c.BuildingName.Get(Loc.Current)), ("n", c.Level.ToString())),
                    ToastKind.Success);
            }
        }

        IEnumerator Resolve(Unresolved u)
        {
            yield return new WaitForSecondsRealtime(FakeLatencySeconds);
            if (!_ctx.State.Online)
            {
                // Không biết lệnh đã tới máy chủ chưa: giữ trạng thái chờ, không coi là bị từ chối, không tạo ID mới.
                _unresolved = u;
                yield break;
            }
            var receipt = _server.Resolve(u.RequestId, u.Endpoint, u.TargetId, u.Payload);
            if (receipt.Pending)
            {
                // Trận chưa xong: không phải kết quả cuối. Giữ trạng thái chờ, gửi lại đúng request_id sau retry_after_ms.
                if (!u.PendingShown) _ctx.Root.Toast(Loc.Get("ui.battle.pending"), ToastKind.Info);
                u.PendingShown = true;
                yield return new WaitForSecondsRealtime(Mathf.Max(0f, receipt.RetryAfterMs / 1000f - FakeLatencySeconds));
                StartCoroutine(Resolve(u));
                yield break;
            }
            FakeServer.Apply(_ctx.State, receipt);
            _ctx.State.Pending.Remove(u.PendingKey);
            _ctx.State.NotifyChanged();
            if (!receipt.Accepted)
            {
                // H06 §1: SESSION_REPLACED/MAINTENANCE mở màn hệ thống L5 thay cho toast.
                var sys = SystemPresenter.FromError(receipt.ErrorCode);
                if (sys != null) _ctx.Root.ShowSystem(sys.Value);
                else if (SystemPresenter.IsSyncModal(receipt.ErrorCode)) _ctx.Root.ShowSyncError(receipt.ErrorCode);
                else _ctx.Root.Toast(Loc.Get("error." + receipt.ErrorCode), ToastKind.Error);
            }
            u.OnDone?.Invoke(receipt);
        }
    }
}
