#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.Threading.Tasks;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using UnityEngine;
using Dravio.UI.World;

namespace Dravio.UI.Navigation
{
    public sealed partial class CommandBus
    {
        IslandConnection _connection;
        CampaignPending _pending;
        bool _pendingStorageBlocked;
        IslandBattleAudio _harvestAudio;
        Task<IslandReply> _exchange;
        IslandRequest _write;
        Unresolved _callback;
        long _sequence;
        bool _sent;
        bool _campaignSuspended, _resumeReadRequired;
        NetworkReachability _lastReachability;
        bool _reachabilityKnown;

        // Reachability is advisory, not proof of a live server. A carrier or
        // Wi-Fi transition invalidates the channel even if OS reports online.
        bool StagingNetworkReady()
        {
            if (_connection?.StagingP1 != true || !Application.isMobilePlatform) return true;
            var current = Application.internetReachability;
            if (!_reachabilityKnown || current != _lastReachability ||
                (current == NetworkReachability.NotReachable && _ctx.State.Online))
            {
                bool changed = _reachabilityKnown;
                _reachabilityKnown = true;
                _lastReachability = current;
                if (changed || current == NetworkReachability.NotReachable)
                    RequireFreshCampaignRead();
            }
            return current != NetworkReachability.NotReachable;
        }

        void RequireFreshCampaignRead()
        {
            _resumeReadRequired = true;
            _ctx.State.Online = _ctx.State.Syncing = _ctx.CampaignBusy = false;
            _reconnect.Reset();
            _connection.Disconnect();
            _ctx.State.NotifyPresentationChanged();
        }

        internal void CampaignPresence(bool foreground)
        {
            if (_connection?.StagingP1 != true || _campaignSuspended == !foreground) return;
            _campaignSuspended = !foreground;
            if (foreground) return;
            RequireFreshCampaignRead(); // never open a new room from the background
        }

        float _nextCheck;
        readonly CampaignReconnect _reconnect = new CampaignReconnect();
        readonly System.Random _retryJitter = new System.Random();

        void ResumeCampaign()
        {
            // Foreground events do not bypass backoff or an explicit admission
            // refusal. A live connection may refresh; an offline one uses its
            // scheduler or the manual retry button.
            if (_ctx.State.Online) SyncCampaign();
        }

        public void InitCampaign(GameContext ctx, IslandConnection connection, IslandReply first, CampaignPending pending)
        {
            if (_ctx != null || connection == null || ctx == null || !ctx.Campaign || ctx.GameState != null ||
                first?.State == null || ctx.State != first.State || first.Error != null || first.Receipt != null ||
                ctx.Uid != first.State.Account.Uid || !(ctx.Clock is ServerSyncedClock))
                throw new InvalidOperationException("Invalid island connection");
            _ctx = ctx;
            _connection = connection;
            _pending = pending;
            ctx.CampaignRealtime = connection.Realtime;
            ctx.CampaignRemoteRealm = connection.RemoteRealm;
            _sequence = first.Sequence;
            ctx.SavedAt = first.SavedAt;
            ctx.LastVisitAt = first.LastVisitAt;
            ctx.FinishedWhileAway = first.FinishedWhileAway;
            ctx.GrownWhileAway = first.GrownWhileAway;
            _nextCheck = Time.unscaledTime + 1f;
            if (connection.StagingP1 && Application.isMobilePlatform)
            { _lastReachability = Application.internetReachability; _reachabilityKnown = true; }
        }

        internal bool TryRealmSocial(out Uri uri, out string token)
        {
            uri = null;
            token = null;
            return _ctx?.CampaignRemoteRealm == true && _connection != null &&
                _connection.TrySocial(out uri, out token);
        }

        // PlayMode domain reload can occur before OnDestroy. The next host
        // must be able to acquire the lock without taking over a live profile.
        void OnDisable() => CloseCampaign();

        void CloseCampaign()
        {
            var connection = _connection;
            _connection = null;
            connection?.Dispose();
            _harvestAudio?.Dispose();
            _harvestAudio = null;
        }

        bool SendCampaign(string endpoint, string target, string key, Action<FakeReceipt> done, string payload)
        {
            if (!StagingNetworkReady()) return false;
            var island = _ctx.State;
            string block = SystemPresenter.MutationBlock(island, key);
            if (_campaignSuspended || _resumeReadRequired || block != null || _write != null || string.IsNullOrEmpty(endpoint))
            {
                if (!string.IsNullOrEmpty(block)) _ctx.Root.Toast(Loc.Get(block), ToastKind.Info);
                return false;
            }
            if ((_pending != null && !CampaignPending.Allowed(endpoint)) ||
                (_connection.StagingP1 && (endpoint.StartsWith("mission.", StringComparison.Ordinal) || endpoint.StartsWith("core.", StringComparison.Ordinal))))
            {
                _ctx.Root.Toast(Loc.Get("error.FEATURE_LOCKED"), ToastKind.Info);
                return false;
            }
            var write = new IslandRequest
            {
                Uid = _ctx.Uid, Sequence = checked(_sequence + 1), Id = Guid.NewGuid().ToString("N"),
                Endpoint = endpoint, Target = target, Payload = payload,
            };
            try { _pending?.Save(write); }
            catch (Exception) { BlockPendingStorage(); return false; }
            _write = write;
            AlphaPlaytestTelemetry.Sent(endpoint, target);
            Dravio.Core.Network.QaContext.PlayerId = _ctx.Uid;
            Dravio.Core.Network.QaContext.LastRequestId = _write.Id;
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
            if (_pendingStorageBlocked || _campaignSuspended || _resumeReadRequired || !StagingNetworkReady()) return;
            if (island.Syncing || _sent) return;
            island.Syncing = _ctx.CampaignBusy = true;
            if (_exchange == null) BeginExchange(null);
            island.NotifyPresentationChanged();
        }

        void BlockPendingStorage()
        {
            _pendingStorageBlocked = true;
            _reconnect.Reset();
            _ctx.State.Online = _ctx.State.Syncing = _ctx.CampaignBusy = false;
            _ctx.State.NotifyPresentationChanged();
            _ctx.Root.ShowSystem(SystemKind.PendingStorage);
        }

        void BeginExchange(IslandRequest command)
        {
            _sent = command != null;
            _exchange = _connection.Exchange(command ?? new IslandRequest());
        }

        void UpdateCampaign()
        {
            var island = _ctx.State;
            if (_pendingStorageBlocked || _campaignSuspended || !StagingNetworkReady()) return;
            if (_resumeReadRequired)
            {
                // Discard any reply that arrived during suspension, including
                // an already committed command receipt. Retain the exact
                // persisted envelope and resolve it after a new server read.
                if (_exchange != null && !_exchange.IsCompleted) return;
                _exchange = null;
                _sent = false;
                _resumeReadRequired = false;
                _connection.Disconnect();
                SyncCampaign();
                return;
            }
            IslandReply reply;
            if (_exchange == null)
            {
                if (_connection == null) return;
                if (!island.Online)
                {
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (_ctx.CampaignRealtime && _ctx.Root.SystemShown == null && _reconnect.CanRetry(now))
                        SyncCampaign();
                    else if (_reconnect.Expired(now))
                    {
                        _reconnect.Reset();
                        if (_ctx.Root.SystemShown == null) _ctx.Root.ShowSystem(SystemKind.OfflineFull);
                    }
                    return;
                }
                if (!_connection.Realtime)
                {
                    if (Time.unscaledTime >= _nextCheck) BeginExchange(null);
                    return;
                }
                // No timer reads in a room. The single receive loop enqueues
                // server updates and never touches Unity or the live island.
                if (!_connection.TryReceivePush(out reply)) return;
            }
            else
            {
                if (!_exchange.IsCompleted) return;
                reply = _exchange.Status == TaskStatus.RanToCompletion ? _exchange.Result : null;
                _exchange = null;
                _nextCheck = Time.unscaledTime + 1f;
            }
            bool command = _sent;
            _sent = false;
            if (reply?.State?.Account == null || reply.Error != null || reply.State.Account.Uid != _ctx.Uid ||
                reply.Sequence < _sequence || (_connection.StagingP1 && (reply.State.Revision < island.Revision || reply.SavedAt < _ctx.SavedAt)) || (command && !CampaignPending.Terminal(_write, reply)))
            {
                // Retain the very same sequence and ID across a broken pipe. A
                // full read must succeed before any outstanding write is retried.
                island.Online = island.Syncing = _ctx.CampaignBusy = false;
                if (command && _pending != null && reply?.Receipt?.ErrorCode == "REQUEST_CONFLICT")
                {
                    BlockPendingStorage();
                    return;
                }
                string code = reply == null ? "DISCONNECTED" : reply.Error ?? "SYNC_BLOCKED";
                bool transient = CampaignReconnect.Transient(code);
                island.NotifyPresentationChanged();
                if (_ctx.CampaignRealtime && transient && _ctx.Root.SystemShown == null)
                {
                    double now = Time.realtimeSinceStartupAsDouble;
                    _reconnect.Failed(now, _retryJitter.NextDouble(), _connection.StagingP1);
                    // Keep the scene for the whole grace window, not just three
                    // failed attempts. The full-screen retry owns later recovery.
                    if (_reconnect.InGrace(now)) return;
                }
                _reconnect.Reset();
                _ctx.Root.ShowSystem(SystemPresenter.FromError(code) ??
                    (transient ? SystemKind.OfflineFull : SystemKind.SyncBlocked));
                return;
            }

            if (!command && _write != null && !CampaignPending.CanReplay(_write, reply))
            {
                BlockPendingStorage();
                return;
            }
            if (command && _pending != null)
            {
                try { _pending.Clear(_write); }
                catch (Exception) { BlockPendingStorage(); return; }
            }

            bool wasOffline = !island.Online;
            if (command || _write == null) _reconnect.Reset();
            bool refresh = command || _ctx.CampaignRealtime || wasOffline || island.Syncing || _sequence != reply.Sequence ||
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
                AlphaPlaytestTelemetry.Receipt(_write.Endpoint, reply.Receipt, island);
                island.Pending.Remove(callback.PendingKey);
                _write = null;
                _callback = null;
            }
            _ctx.CampaignBusy = _write != null;
            if (_write != null) BeginExchange(_write);
            if (refresh) island.NotifyPresentationChanged();
            if (callback != null)
            {
                // Only a confirmed harvest receipt; no cue for a rejected tap,
                // background settlement, heartbeat or history replay.
                Complete(callback, reply.Receipt);
                if (reply.Receipt.Accepted && reply.Receipt.BuildingsCollected > 0 && isActiveAndEnabled)
                {
                    // Presentation failure must not interrupt receipt handling.
                    try
                    {
                        _harvestAudio ??= new IslandBattleAudio(transform);
                        _harvestAudio.Harvest();
                    }
                    catch (UnityException) { }
                }
            }
        }
    }
}
#endif
