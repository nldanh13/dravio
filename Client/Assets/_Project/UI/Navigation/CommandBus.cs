using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dravio.Core.Audio;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    /// <summary>
    /// Mỗi lần chỉ một lệnh ghi. Đảo cá nhân, kết nối 015 và kiểm thử dùng các transport riêng.
    /// </summary>
    public sealed partial class CommandBus : MonoBehaviour
    {
        public float FakeLatencySeconds = 0.8f;

        GameContext _ctx;
        IDemoCommandTransport _server;
        IAuthoritativeCommandTransport _local;
        float _advanceTimer;
        public bool LocalBusy { get; private set; }
        IApprovedBattleCommandTransport BattleTransport => _local as IApprovedBattleCommandTransport;
        ILocalBattleCommandTransport LocalBattle => _local as ILocalBattleCommandTransport;
        // The Editor fixture offers battle only when its descriptor serves ENGINE_V1;
        // it then shares one gate with P1 (one sealed command at a time).
        public bool BattleAvailable => BattleTransport != null &&
            (!(_local is ILocalTutorialCommandTransport) || LocalBattle?.BattleServed == true);
        public bool LocalBattleAvailable => LocalBattle?.BattleServed == true;
        public LocalBattleFrame LastBattle => LocalBattle?.LastBattle;
        public bool LoadReplay()
        {
            if (LocalBattle == null || LocalBusy || string.IsNullOrEmpty(LastBattle?.Outcome)) return false;
            return StartLocal(() => LocalBattle.LoadReplay());
        }
        public bool TutorialAvailable => _local is ITutorialCommandTransport;
        public bool LocalP1Available => _local is ILocalP1CommandTransport;
        public LocalP1Block LocalP1Block(LocalP1Command command)
        {
            if (!LocalP1Available) return Dravio.Core.Network.LocalP1Block.Unavailable;
            if (command == null) return Dravio.Core.Network.LocalP1Block.InvalidInput;
            if (command.Action == LocalP1Action.CollectAll && (!_ctx.GameState.CanCollectAll || BattlePending))
                return Dravio.Core.Network.LocalP1Block.Unavailable;
            if (command.IsHatch && (!_ctx.GameState.CanHatch || BattlePending))
                return Dravio.Core.Network.LocalP1Block.Unavailable;
            var route = P1ActionRouter.Find(command.ActionId);
            if (route == null || route.Feature != "P1" || !route.HasWireContract || route.Endpoint != command.Endpoint)
                return Dravio.Core.Network.LocalP1Block.Unavailable;
            var state = _ctx.GameState;
            return command.Check(state.Snapshot, !LocalBusy && state.CanWrite, state.HatchPreview, state.ServerTimeMilliseconds);
        }
        public bool SendLocalP1(LocalP1Command command)
        {
            if (LocalP1Block(command) != Dravio.Core.Network.LocalP1Block.None) return false;
            var copy = command.Copy();
            return StartLocal(() => ((ILocalP1CommandTransport)_local).SubmitLocalP1(copy));
        }
        public bool CanStartBattle => BattleAvailable && !LocalBusy && _ctx?.GameState?.CanWrite == true && BattleTransport?.CanStartBattle == true;
        public bool BattlePending => BattleTransport?.BattlePending == true;
        public long BattleRetryRemainingMs => BattleTransport?.RetryRemainingMs ?? 0;
        /// <summary>Trạng thái trận cho người chơi: không kèm mã trận, tên pha hay mã lỗi.</summary>
        public string BattleStatus => BattleTransport == null ? PlayerError.Text("FEATURE_LOCKED") :
            BattleTransport.ErrorCode != null ? PlayerError.Text(BattleTransport.ErrorCode) :
            BattleTransport.BattlePending ? Loc.Get("ui.banner.syncing") : "";

        public bool SendBattle(BattleSelection selection)
        {
            if (!CanStartBattle || selection == null) return false;
            var route = P1ActionRouter.Find("UI_pve_resolve");
            if (route == null || route.Feature != "P1" || !route.HasWireContract ||
                route.Endpoint != "battle.resolve" || !BattleSelection.IsStage(selection.StageId)) return false;
            return StartLocal(() => BattleTransport.SubmitBattle(selection));
        }

        public bool RetryBattle()
        {
            if (!BattleAvailable || LocalBusy || !BattlePending || BattleRetryRemainingMs > 0) return false;
            return StartLocal(() => BattleTransport.RetryBattle());
        }

        bool _resumeLocalRead;
        void OnApplicationPause(bool paused)
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_connection?.StagingP1 == true) return; // AppLifecycleDriver owns staging pause/focus.
            if (_connection != null && !paused) { ResumeCampaign(); return; }
#endif
#if UNITY_EDITOR
            // Only restore a previously writable idle Editor session. Never
            // replay a mutation, retry a failed read or take over a session.
            if (_local is ILocalP1CommandTransport)
            {
                var state = _ctx.GameState;
                if (paused)
                {
                    if (_resumeLocalRead) return;
                    _resumeLocalRead = !LocalBusy && state.CanWrite && !state.Pending && !BattlePending;
                    BattleTransport?.Suspend();
                    if (_resumeLocalRead) state.BlockWrites("Paused; refresh before retry");
                }
                else if (_resumeLocalRead)
                {
                    _resumeLocalRead = false;
                    if (!LocalBusy && !state.CanWrite && !state.Pending && !BattlePending &&
                        !state.StorageBlocked && !state.TakeoverRequired && !state.CanRecoverTakeover &&
                        state.ConnectionReason == LocalConnectionReason.None)
                        LocalAction(LocalOperation.Reconnect);
                }
                return;
            }
#endif
            if (!paused || BattleTransport == null) return;
            var gs = _ctx.GameState;
            // Same rule as the Editor path: only an idle, writable session reopens by itself.
            _resumeAfterPause = !LocalBusy && gs.CanWrite && !gs.Pending && !BattlePending;
            BattleTransport.Suspend();
            gs.BlockWrites("Paused; refresh before retry");
        }

        bool _resumeAfterPause;

        /// <summary>
        /// Called by AppLifecycleDriver after the OS resumed the app. Re-reads server state and time
        /// before any write; never replays a mutation, retries a failed read or takes over a session.
        /// </summary>
        public void ResumeFromBackground()
        {
            if (!_resumeAfterPause || _ctx?.GameState == null) return;
            _resumeAfterPause = false;
            var state = _ctx.GameState;
            if (LocalBusy || state.Pending || BattlePending || state.StorageBlocked || state.TakeoverRequired ||
                state.CanRecoverTakeover || state.ConnectionReason != LocalConnectionReason.None) return;
            Resync();
        }

        public P1ActionBlock P1Block(string actionId, string targetId = null) =>
            P1ActionRouter.Check(actionId, _ctx?.GameState, _local is ITutorialCommandTransport, targetId);

        public bool SendP1(string actionId, string targetId)
        {
            if (_local == null || LocalBusy || P1Block(actionId, targetId) != P1ActionBlock.None) return false;
            var route = P1ActionRouter.Find(actionId);
            // The adapter builds the canonical payload from its validated
            // checkpoint; the view cannot inject a different building ID.
            return StartLocal(() => _local.Submit(route.Endpoint));
        }

        public void Init(GameContext ctx, ICommandTransport transport)
        {
            if (_ctx != null || ctx == null || transport == null) throw new InvalidOperationException("Invalid command bus initialization");
            var demo = transport as IDemoCommandTransport;
            var local = transport as IAuthoritativeCommandTransport;
            if ((demo == null) == (local == null) ||
                (demo != null && (ctx.State == null || ctx.GameState != null)) ||
                (local != null && (ctx.GameState == null || ctx.State != null)))
                throw new InvalidOperationException("Transport/state mode mismatch");
#if !UNITY_EDITOR
            if (demo != null || local is ILocalTutorialCommandTransport)
                throw new InvalidOperationException("Fixture transport forbidden in player");
#endif
            _ctx = ctx;
            _server = demo;
            _local = local;
        }

        public bool LocalAction(LocalOperation operation)
        {
            if (_local == null || LocalBusy) return false;
            var state = _ctx.GameState;
            if (operation == LocalOperation.ConfirmTakeover && !state.TakeoverRequired && !state.CanRecoverTakeover) return false;
            if (operation == LocalOperation.RetryPending && !state.Pending) return false;
            if ((operation == LocalOperation.LoseFeedReceipt || operation == LocalOperation.CheckStaleSession) &&
                !(_local is ILocalTutorialCommandTransport)) return false;
            if (operation == LocalOperation.LoseFeedReceipt && !state.Allows("tutorial.feed") &&
                !(LocalP1Available && state.CanWrite && state.StepCount == 11)) return false;
            if (operation == LocalOperation.NewSession && state.CanRecoverTakeover) return false;
            return StartLocal(() => _local.Operate(operation));
        }

        bool StartLocal(Func<Task<LocalTransportFrame>> start)
        {
            if (_local == null || LocalBusy) return false;
            LocalBusy = true;
            _ctx.GameState.BlockWrites("Local operation in progress");
            StartCoroutine(ResolveLocal(start));
            return true;
        }

        IEnumerator ResolveLocal(Func<Task<LocalTransportFrame>> start)
        {
            Task<LocalTransportFrame> task = null;
            try { task = start(); }
            catch (Exception) { _ctx.GameState.BlockWrites("Local transport unavailable; no fallback", LocalConnectionReason.UnknownFailure); }
            if (task != null)
            {
                while (!task.IsCompleted) yield return null;
                if (task.Status == TaskStatus.RanToCompletion)
                    _ctx.GameState.Apply(task.Result);
                else
                {
                    // Observe the exception but never log its body, path, or credentials.
                    if (task.IsFaulted) _ = task.Exception;
                    _ctx.GameState.BlockWrites("Local operation failed; recover explicitly",
                        task.IsCanceled ? LocalConnectionReason.Cancelled : LocalConnectionReason.UnknownFailure);
                }
            }
            LocalBusy = false;
        }

        void OnDestroy()
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            CloseCampaign();
#endif
            _local?.Dispose();
            _server?.Dispose();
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
            if (_local != null)
            {
                // Local tutorial uses the validated server-ID plan, not legacy
                // query strings, fake receipt callbacks or force bypasses.
                if (!(_local is ITutorialCommandTransport) || force || onDone != null ||
                    targetId != null || payload != null || !_ctx.GameState.Allows(endpoint)) return false;
                if (endpoint == "building.collect")
                    return SendP1("UI_building_collect", _ctx.GameState.Snapshot?.TutorialState.StarterFarmId);
                return StartLocal(() => _local.Submit(endpoint));
            }
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_connection != null) return SendCampaign(endpoint, targetId, pendingKey, onDone, payload);
#endif
            if (_server == null) return false;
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
            s.NotifyPresentationChanged();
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
            _ctx.State.NotifyPresentationChanged();
            yield return new WaitForSecondsRealtime(FakeSyncSeconds);
            if (!_ctx.State.Online) yield break;
            _ctx.State.Syncing = false;
            _ctx.State.NotifyPresentationChanged();
            var u = _unresolved;
            _unresolved = null;
            if (u != null) StartCoroutine(Resolve(u));
        }

        /// <summary>Nút "Đồng bộ lại" của hộp lỗi trận: làm mới trạng thái như khi vừa có mạng lại.</summary>
        public void Resync()
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_connection != null) { SyncCampaign(); return; }
#endif
            if (_local != null) { LocalAction(LocalOperation.Reconnect); return; }
            if (_server != null && _ctx.State.Online && !_ctx.State.Syncing) StartCoroutine(Reconnect());
        }

        void Update()
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (_connection != null) { UpdateCampaign(); return; }
#endif
            if (_ctx == null || _server == null) return;
            bool online = _ctx.State.Online;
            if (online != _wasOnline)
            {
                _wasOnline = online;
                if (online) StartCoroutine(Reconnect());
                else if (_ctx.State.Syncing)
                {
                    _ctx.State.Syncing = false;
                    _ctx.State.NotifyPresentationChanged();
                }
            }
            _advanceTimer += Time.unscaledDeltaTime;
            if (_advanceTimer < 1f) return;
            _advanceTimer = 0f;
            SettleDemo(false);
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        internal void AdvanceDemoJob(GameContext source, string id)
        {
            if (_server == null || _local != null || _ctx != source || !source.CanSkipDemoJob(id)) return;
            var end = source.State.Jobs.Find(j => j.Id == id).EndAt;
            if (end <= source.Now) return;
            ((Dravio.Core.ServerSyncedClock)source.Clock).Sync(end);
            SettleDemo(true);
        }

        internal void AdvanceDemoRest(GameContext source, long deadline)
        {
            if (_server == null || _local != null || _ctx != source || deadline <= 0 ||
                source.DemoRestDeadline != deadline) return;
            ((Dravio.Core.ServerSyncedClock)source.Clock).Sync(deadline);
            SettleDemo(true);
        }

        internal void AdvanceDemoGrowth(GameContext source, string id, long deadline)
        {
            if (_server == null || _local != null || _ctx != source || deadline <= 0 ||
                source.DemoGrowthDeadline(id) != deadline) return;
            ((Dravio.Core.ServerSyncedClock)source.Clock).Sync(deadline);
            SettleDemo(true);
        }
#endif

        void SettleDemo(bool refresh)
        {
            // Giả delta máy chủ: việc nâng cấp tới giờ thì máy chủ chốt, client chỉ nhận kết quả.
            var done = _server.AdvanceTo(_ctx.Now);
            if (!refresh && done.Count == 0) return;
            _ctx.State.NotifyChanged();
            if (_ctx.Root == null) return;
            foreach (var c in done)
            {
                if (c.Biology || c.JourneyChanged) continue;
                if (c.Breed) _ctx.Root.Toast(Loc.Get("ui.toast.breed_done"), ToastKind.Success);
                else
                {
                    _ctx.Root.Toast(Loc.Format("ui.toast.upgrade_done", ("building", c.BuildingName.Get(Loc.Current)), ("n", c.Level.ToString())),
                        ToastKind.Success);
                    Built();
                }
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
            _server.ApplyReceipt(_ctx.State, receipt);
            _ctx.State.Pending.Remove(u.PendingKey);
            if (receipt.Accepted) _ctx.State.NotifyChanged();
            else _ctx.State.NotifyPresentationChanged();
            Complete(u, receipt);
        }

        readonly List<SfxCue> _cues = new List<SfxCue>();

        /// <summary>Âm và rung của một biên nhận đã áp; lệnh bị từ chối thì im lặng (đã có toast nêu lý do).</summary>
        void Feedback(FakeReceipt receipt)
        {
            SfxEvents.ForReceipt(receipt, _cues);
            foreach (var cue in _cues)
            {
                Sfx.Play(cue);
                if (cue == SfxCue.Harvest) Dravio.Core.Haptics.Play(Dravio.Core.HapticKind.Tick, Time.unscaledTimeAsDouble);
                else if (cue == SfxCue.LevelUp || cue == SfxCue.BuildDone)
                    Dravio.Core.Haptics.Play(Dravio.Core.HapticKind.Confirm, Time.unscaledTimeAsDouble);
            }
        }

        static void Built()
        {
            Sfx.Play(SfxCue.BuildDone);
            Dravio.Core.Haptics.Play(Dravio.Core.HapticKind.Confirm, Time.unscaledTimeAsDouble);
        }

        void Complete(Unresolved u, FakeReceipt receipt)
        {
            Feedback(receipt);
            if (!receipt.Accepted)
            {
                // H06 §1: SESSION_REPLACED/MAINTENANCE mở màn hệ thống L5 thay cho toast.
                var sys = SystemPresenter.FromError(receipt.ErrorCode);
                if (sys != null) _ctx.Root.ShowSystem(sys.Value);
                else if (SystemPresenter.IsSyncModal(receipt.ErrorCode)) _ctx.Root.ShowSyncError(receipt.ErrorCode);
                else _ctx.Root.Toast(PlayerError.Text(receipt.ErrorCode), ToastKind.Error);
            }
            u.OnDone?.Invoke(receipt);
        }
    }
}
