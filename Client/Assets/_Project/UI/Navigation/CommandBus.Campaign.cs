#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Threading.Tasks;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    public sealed partial class CommandBus
    {
        IslandConnection _connection;
        Task<IslandReply> _exchange;
        IslandRequest _write;
        Unresolved _callback;
        long _sequence;
        bool _sent;
        float _nextCheck;

        public void InitCampaign(GameContext ctx, IslandConnection connection, IslandReply first)
        {
            if (_ctx != null || connection == null || ctx == null || !ctx.Campaign || ctx.GameState != null ||
                first?.State == null || ctx.State != first.State || first.Error != null || first.Receipt != null ||
                ctx.Uid != first.State.Account.Uid || !(ctx.Clock is ServerSyncedClock))
                throw new InvalidOperationException("Invalid island connection");
            _ctx = ctx;
            _connection = connection;
            _sequence = first.Sequence;
            ctx.SavedAt = first.SavedAt;
            ctx.LastVisitAt = first.LastVisitAt;
            ctx.FinishedWhileAway = first.FinishedWhileAway;
            ctx.GrownWhileAway = first.GrownWhileAway;
            _nextCheck = Time.unscaledTime + 1f;
        }

        // PlayMode domain reload can occur before OnDestroy. The next host
        // must be able to acquire the lock without taking over a live profile.
        void OnDisable() => CloseCampaign();

        void CloseCampaign()
        {
            var connection = _connection;
            _connection = null;
            connection?.Dispose();
        }

        bool SendCampaign(string endpoint, string target, string key, Action<FakeReceipt> done, string payload)
        {
            var island = _ctx.State;
            string block = SystemPresenter.MutationBlock(island, key);
            if (block != null || _write != null || string.IsNullOrEmpty(endpoint))
            {
                if (!string.IsNullOrEmpty(block)) _ctx.Root.Toast(Loc.Get(block), ToastKind.Info);
                return false;
            }
            _write = new IslandRequest
            {
                Uid = _ctx.Uid, Sequence = checked(_sequence + 1), Id = Guid.NewGuid().ToString("N"),
                Endpoint = endpoint, Target = target, Payload = payload,
            };
            _callback = new Unresolved { OnDone = done, PendingKey = key };
            _ctx.CampaignBusy = true;
            island.Pending.Add(key);
            if (_exchange == null) BeginExchange(_write);
            island.NotifyPresentationChanged();
            return true;
        }

        void SyncCampaign()
        {
            var island = _ctx.State;
            if (island.Syncing || _sent) return;
            island.Syncing = _ctx.CampaignBusy = true;
            if (_exchange == null) BeginExchange(null);
            island.NotifyPresentationChanged();
        }

        void BeginExchange(IslandRequest command)
        {
            _sent = command != null;
            _exchange = _connection.Exchange(command ?? new IslandRequest());
        }

        void UpdateCampaign()
        {
            var island = _ctx.State;
            if (_exchange == null)
            {
                if (island.Online && Time.unscaledTime >= _nextCheck) BeginExchange(null);
                return;
            }
            if (!_exchange.IsCompleted) return;

            var reply = _exchange.Status == TaskStatus.RanToCompletion ? _exchange.Result : null;
            _exchange = null;
            _nextCheck = Time.unscaledTime + 1f;
            bool command = _sent;
            _sent = false;
            if (reply?.State?.Account == null || reply.Error != null || reply.State.Account.Uid != _ctx.Uid ||
                reply.Sequence < _sequence || (command && reply.Receipt == null))
            {
                // Retain the very same sequence and ID across a broken pipe. A
                // full read must succeed before any outstanding write is retried.
                island.Online = island.Syncing = _ctx.CampaignBusy = false;
                island.NotifyPresentationChanged();
                _ctx.Root.ShowSystem(SystemKind.OfflineFull);
                return;
            }

            bool wasOffline = !island.Online;
            bool refresh = command || wasOffline || island.Syncing || _sequence != reply.Sequence ||
                reply.State.Revision != island.Revision || _ctx.SavedAt != reply.SavedAt;
            ((ServerSyncedClock)_ctx.Clock).Sync(reply.Now);
            _sequence = reply.Sequence;
            _ctx.SavedAt = reply.SavedAt;
            island.Online = true;
            island.Syncing = false;
            if (refresh) IslandSnapshotCodec.CopyInto(island, reply.State);
            if (wasOffline) _ctx.Root.HideSystem();

            Unresolved callback = null;
            if (command)
            {
                // The server has already applied the receipt. The client only
                // publishes the returned state and tells the initiating view.
                callback = _callback;
                island.Pending.Remove(callback.PendingKey);
                _write = null;
                _callback = null;
            }
            _ctx.CampaignBusy = _write != null;
            if (_write != null) BeginExchange(_write);
            if (refresh) island.NotifyPresentationChanged();
            if (callback != null) Complete(callback, reply.Receipt);
        }
    }
}
#endif
