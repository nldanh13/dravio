using System;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Network;

namespace Dravio.Domain.Fixtures
{
    // Internal adapter result, not a server DTO or a new resume field.
    // Only the reviewed Auth/strict wire decoder may populate this result.
    public sealed class VerifiedBattleRead
    {
        public SliceSnapshot Snapshot;
        public bool VerifiedNewBinding, TakeoverRequired, CanRecoverTakeover;
    }

    public interface IApprovedBattleWire : IPendingPayloadValidator, IDisposable
    {
        // Must validate raw response schema, verified UID/epoch/config, delta
        // continuity and explicit takeover. No implicit takeover on Connect.
        Task<VerifiedBattleRead> Read(LocalOperation operation, BindingStamp stamp, CancellationToken ct);
        // Send only over approved authenticated HTTPS. Validate the complete
        // battle.resolve response (including grants, but do not apply them).
        // Classify durable receipts separately from transport/admission errors.
        Task<VerifiedBattleReply> Send(string endpoint, byte[] exactRequest, BindingStamp stamp, CancellationToken ct);
    }

    public interface IApprovedBattleCommandTransport : IAuthoritativeCommandTransport
    {
        BattlePhase Phase { get; }
        string BattleId { get; }
        string Outcome { get; }
        string ErrorCode { get; }
        bool BattlePending { get; }
        bool CanStartBattle { get; }
        long RetryRemainingMs { get; }
        Task<LocalTransportFrame> SubmitBattle(BattleSelection selection);
        Task<LocalTransportFrame> RetryBattle();
        void Suspend();
    }

    // Disposable Editor PvE only (run-local.sh --serve-pve, ENGINE_V1 loopback).
    // Battle and P1 share the bridge's single SessionBarrier, so a sealed battle
    // blocks P1 writes and vice versa (decision 2026-12-15). Not an Android or
    // production provider.
    public interface ILocalBattleCommandTransport : ILocalP1CommandTransport, IApprovedBattleCommandTransport
    {
        // True only when the descriptor declares the ENGINE_V1 PvE routes.
        bool BattleServed { get; }
        // Copy of the last verified battle receipt projection (null until one).
        LocalBattleFrame LastBattle { get; }
        // Fetch the stored replay_v1 bytes of the last committed battle.
        Task<LocalTransportFrame> LoadReplay();
    }

    // This class is used only by a separately reviewed non-fixture provider.
    // All methods and continuations must run on its owning main thread.
    // One gate covers the entire admitted mutation scope of this transport;
    // all other mutation methods are disabled. No FakeServer dependency.
    public sealed class AuthoritativeBattleTransport : IApprovedBattleCommandTransport
    {
        readonly IApprovedBattleWire _wire;
        readonly IAndroidPendingVault _vault;
        readonly SessionBarrier _gate;
        readonly BattleCommandFlow _battle;
        readonly GameState _state = new GameState();
        readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        bool _disposed, _busy, _takeover, _recoverTakeover;
        long _operation;
        string _status = "Waiting for verified backend";
        RewardReceipt _reward;

        public AuthoritativeBattleTransport(IApprovedBattleWire wire, IAndroidPendingVault vault, Func<long> monotonicMs)
        {
            _wire = wire ?? throw new ArgumentNullException(nameof(wire));
            _vault = vault ?? throw new ArgumentNullException(nameof(vault));
            _gate = new SessionBarrier(new EncryptedPendingStore(vault, vault, wire), allowBattle: true);
            _battle = new BattleCommandFlow(_gate, wire, monotonicMs);
        }

        public BattlePhase Phase => _battle.Phase;
        public string BattleId => _battle.BattleId;
        public string Outcome => _battle.Outcome;
        public string ErrorCode => _battle.ErrorCode;
        public bool BattlePending => _battle.HasPending;
        public bool CanStartBattle => !_disposed && !_busy && !_takeover && !_recoverTakeover && _battle.CanStart &&
            _state.Snapshot?.CompletedSteps.Length == 11;
        public long RetryRemainingMs => _battle.RetryRemainingMs;

        void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != _thread)
                throw new InvalidOperationException("Battle transport requires owning thread");
        }
        bool Current(long generation) => !_disposed && generation == _operation;
        public void Suspend()
        {
            CheckThread();
            _operation++;
            _gate.InvalidateTransport();
            _state.BlockWrites("Disconnected; refresh required");
            _status = "Disconnected; refresh required";
        }

        LocalTransportFrame Frame()
        {
            var s = _state.Snapshot;
            var reward = _reward != null && s != null && _gate.CanStart && !_takeover && !_recoverTakeover &&
                s.Revision >= _reward.Revision ? _reward : null;
            var frame = new LocalTransportFrame { HasSnapshot = s != null, Snapshot = s, Rewards = reward,
                CanStart = !_disposed && !_takeover && !_recoverTakeover && _gate.CanStart,
                Pending = _gate.HasPending, StorageBlocked = _gate.StorageBlocked,
                TakeoverRequired = _takeover, CanRecoverTakeover = _recoverTakeover, Status = _status };
            if (reward != null) _reward = null;
            return frame;
        }

        async Task<LocalTransportFrame> Run(Func<long, Task> action)
        {
            CheckThread();
            if (_disposed || _busy) throw new InvalidOperationException("Battle transport unavailable");
            _busy = true;
            long generation = ++_operation;
            try { await action(generation); CheckThread(); }
            catch (Exception)
            {
                if (Current(generation))
                {
                    _gate.InvalidateTransport();
                    _state.BlockWrites("Unknown response; refresh before retry");
                    _status = "Unknown response; refresh before retry";
                }
            }
            finally { _busy = false; }
            if (!Current(generation)) throw new OperationCanceledException("Retired transport operation");
            return Frame();
        }

        async Task Read(LocalOperation operation, long generation)
        {
            // Every read retires old callbacks; a read cannot implicitly bind
            // a new epoch unless verified by Auth/bootstrap/explicit takeover.
            _gate.InvalidateTransport();
            _state.BlockWrites("Synchronizing");
            var result = await _wire.Read(operation, _gate.Stamp, _lifetime.Token);
            CheckThread();
            if (!Current(generation)) return;
            if (result == null) throw new InvalidOperationException("Missing verified read");
            _takeover = result.TakeoverRequired;
            _recoverTakeover = result.CanRecoverTakeover;
            if (_takeover || _recoverTakeover)
            {
                if (result.Snapshot != null || result.VerifiedNewBinding) throw new InvalidOperationException("Invalid takeover challenge");
                _status = "Explicit takeover required";
                return;
            }
            var s = result.Snapshot ?? throw new InvalidOperationException("Missing checkpoint");
            var previous = _state.Snapshot;
            if (previous != null && previous.Uid != s.Uid) throw new InvalidOperationException("Account changed");
            if (result.VerifiedNewBinding)
            {
                // Provisioning is intentionally NOT done here. The approved
                // account enrollment path owns it, before normal binding.
                _gate.InstallVerifiedBinding(s.Uid, s.Epoch);
            }
            var stamp = _gate.Stamp;
            if (!_gate.IsCurrent(stamp) || s.Uid != stamp.Uid || s.Epoch != stamp.Epoch || s.Revision < _gate.Revision ||
                !_state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = false }))
                throw new InvalidOperationException("Invalid checkpoint");
            if (!_gate.AcceptRead(stamp, s.ConfigVersion, s.Revision, s.ServerReady))
                throw new InvalidOperationException("Checkpoint fence rejected");
            _battle.ObserveRead();
            _status = _gate.StorageBlocked ? "Secure storage blocked" : s.ServerReady ? "Ready checkpoint" : "Synchronizing";
        }

        // Actual wire envelope uses the persisted identity and current
        // verified transport epoch. No client hash/seed/result/reward fields.
        // The optional expected_revision is the originally persisted value.
        public static byte[] Encode(DispatchTicket ticket)
        {
            if (ticket.Command == null || ticket.Command.Endpoint != "battle.resolve" ||
                ticket.Binding.Uid != ticket.Command.Uid || ticket.Binding.Epoch < 1)
                throw new ArgumentException("Invalid battle dispatch");
            string N(long v) => v.ToString(CultureInfo.InvariantCulture);
            string prefix = "{\"request_id\":\"" + ticket.Command.RequestId + "\",\"session_epoch\":" +
                N(ticket.Binding.Epoch) + ",\"config_version\":" + N(ticket.Command.ConfigVersion) +
                ",\"expected_revision\":" + N(ticket.Command.ExpectedRevision) + ",\"payload\":";
            var a = Encoding.UTF8.GetBytes(prefix);
            var b = ticket.Command.CopyPayload();
            var result = new byte[a.Length + b.Length + 1];
            Buffer.BlockCopy(a, 0, result, 0, a.Length);
            Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
            result[result.Length - 1] = (byte)'}';
            return result;
        }

        async Task Dispatch(long generation)
        {
            if (!Current(generation) || !_battle.TryDispatch(out var ticket)) return;
            VerifiedBattleReply reply;
            try { reply = await _wire.Send("battle.resolve", Encode(ticket), ticket.Binding, _lifetime.Token); CheckThread(); }
            catch (Exception) { if (Current(generation)) { _battle.Unknown(ticket); _status = "Battle response unknown; refresh before retry"; } return; }
            if (!Current(generation)) return;
            if (!_battle.Accept(ticket, reply)) { _status = "Battle reply not accepted; refresh required"; return; }
            _status = "Battle: " + _battle.Phase;
            if (_battle.Phase == BattlePhase.Committed && reply.Grants != null && reply.Grants.Length > 0)
                _reward = new RewardReceipt { RequestId = reply.RequestId, Endpoint = "battle.resolve",
                    Revision = reply.Revision, Entries = reply.Grants }.Copy();
            if (_battle.Phase == BattlePhase.Committed || _battle.Phase == BattlePhase.Aborted || _battle.Phase == BattlePhase.Rejected)
                await Read(LocalOperation.Refresh, generation);
        }

        public Task<LocalTransportFrame> SubmitBattle(BattleSelection selection)
        {
            if (!CanStartBattle) throw new InvalidOperationException("Battle not ready");
            return Run(async generation =>
            {
                if (!_battle.TryStart(selection, _state.Snapshot)) { _status = "Battle not admitted"; return; }
                await Dispatch(generation);
            });
        }

        public Task<LocalTransportFrame> RetryBattle() => Run(async generation =>
        {
            if (!_battle.HasPending || _battle.RetryRemainingMs > 0 || _takeover || _recoverTakeover) return;
            // Never send before a verified read after unknown/pending/busy.
            await Read(LocalOperation.Refresh, generation);
            if (Current(generation) && !_takeover && !_recoverTakeover) await Dispatch(generation);
        });

        public Task<LocalTransportFrame> Operate(LocalOperation operation)
        {
            if (operation == LocalOperation.RetryPending) return RetryBattle();
            if (operation != LocalOperation.Connect && operation != LocalOperation.Refresh &&
                operation != LocalOperation.Reconnect && operation != LocalOperation.NewSession &&
                operation != LocalOperation.ConfirmTakeover)
                throw new InvalidOperationException("Operation outside approved battle scope");
            if (operation == LocalOperation.ConfirmTakeover && !_takeover && !_recoverTakeover)
                throw new InvalidOperationException("No explicit takeover challenge");
            if (_recoverTakeover && operation != LocalOperation.ConfirmTakeover)
                throw new InvalidOperationException("Resolve takeover confirmation first");
            return Run(generation => Read(operation, generation));
        }

        public Task<LocalTransportFrame> Submit(string endpoint) =>
            throw new InvalidOperationException("Only typed battle.resolve is supported");

        public void Dispose()
        {
            CheckThread();
            if (_disposed) return;
            Suspend(); _disposed = true; _lifetime.Cancel();
            _wire.Dispose(); _vault.Dispose(); _lifetime.Dispose();
        }
    }
}
