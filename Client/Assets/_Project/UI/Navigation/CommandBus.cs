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

        /// <param name="pendingKey">Mục tiêu đang chờ, ví dụ "feed:DRG_A2"; cùng khóa thì không gửi lần hai.</param>
        public bool Send(string endpoint, string targetId, string pendingKey, Action<FakeReceipt> onDone = null, string payload = null)
        {
            var s = _ctx.State;
            if (!s.Online)
            {
                _ctx.Root.Toast(Loc.Get("error.OFFLINE"), ToastKind.Error);
                return false;
            }
            if (s.Pending.Contains(pendingKey)) return false;
            s.Pending.Add(pendingKey);
            s.NotifyChanged();
            StartCoroutine(Resolve(Guid.NewGuid().ToString("N"), endpoint, targetId, payload, pendingKey, onDone));
            return true;
        }

        void Update()
        {
            if (_ctx == null || _server == null) return;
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

        IEnumerator Resolve(string requestId, string endpoint, string targetId, string payload, string pendingKey, Action<FakeReceipt> onDone)
        {
            yield return new WaitForSecondsRealtime(FakeLatencySeconds);
            var receipt = _server.Resolve(requestId, endpoint, targetId, payload);
            FakeServer.Apply(_ctx.State, receipt);
            _ctx.State.Pending.Remove(pendingKey);
            _ctx.State.NotifyChanged();
            if (!receipt.Accepted)
            {
                // H06 §1: SESSION_REPLACED/MAINTENANCE mở màn hệ thống L5 thay cho toast.
                var sys = SystemPresenter.FromError(receipt.ErrorCode);
                if (sys != null) _ctx.Root.ShowSystem(sys.Value);
                else _ctx.Root.Toast(Loc.Get("error." + receipt.ErrorCode), ToastKind.Error);
            }
            onDone?.Invoke(receipt);
        }
    }
}
