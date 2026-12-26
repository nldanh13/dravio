using System;

namespace WingsToLight.Core.Network
{
    // All methods are called on the client main thread. Authentication, raw
    // DTO validation and atomic read-model application belong to the adapter.
    // This class is not itself proof of a verified server response.
    public readonly struct BindingStamp
    {
        public readonly string Uid;
        public readonly long Generation, Epoch;
        internal readonly object Owner;
        internal BindingStamp(object owner, string uid, long generation, long epoch)
        { Owner = owner; Uid = uid; Generation = generation; Epoch = epoch; }
    }

    // Immutable command identity. Transport epoch is intentionally separate:
    // an explicit takeover may retry the same command with the new epoch.
    public sealed class PendingCommand
    {
        public string Uid { get; }
        public string RequestId { get; }
        public string Endpoint { get; }
        public long ConfigVersion { get; }
        public long ExpectedRevision { get; }
        readonly byte[] _payload;
        public byte[] CopyPayload() => (byte[])_payload.Clone();

        public PendingCommand(string uid, string requestId, string endpoint,
            long configVersion, long expectedRevision, byte[] validatedPayload)
        {
            if (string.IsNullOrEmpty(uid) || !Guid.TryParseExact(requestId, "D", out var id)
                || id == Guid.Empty || requestId != id.ToString("D")
                || !(SessionBarrier.IsTutorialEndpoint(endpoint) || SessionBarrier.IsLocalP1Endpoint(endpoint) || endpoint == "battle.resolve")
                || configVersion < 1 || configVersion > SessionBarrier.MaxWireInteger
                || expectedRevision < 0 || expectedRevision > SessionBarrier.MaxWireInteger
                || validatedPayload == null || validatedPayload.Length == 0
                || validatedPayload.Length > 1000000)
                throw new ArgumentException("Invalid pending command identity");
            Uid = uid; RequestId = requestId; Endpoint = endpoint;
            ConfigVersion = configVersion; ExpectedRevision = expectedRevision;
            _payload = (byte[])validatedPayload.Clone();
        }
    }

    // Implement using account-scoped authenticated encryption + atomic durable
    // write. No PlayerPrefs/raw-file implementation or fallback is provided.
    // Load must return null only for a genuinely absent record, not corrupt data.
    public interface IPendingCommandStore
    {
        PendingCommand Load(string uid);
        void Save(PendingCommand command);
        void Delete(string uid, string requestId);
    }

    public readonly struct DispatchTicket
    {
        public readonly BindingStamp Binding;
        public readonly long Attempt;
        public readonly PendingCommand Command;
        internal DispatchTicket(BindingStamp binding, long attempt, PendingCommand command)
        { Binding = binding; Attempt = attempt; Command = command; }
    }

    public sealed class SessionBarrier
    {
        public const long MaxWireInteger = 9007199254740991L;
        readonly IPendingCommandStore _store;
        readonly bool _allowBattle, _allowLocalP1, _allowCollectAll, _allowHatch;
        readonly object _owner = new object();
        string _uid;
        long _generation, _epoch, _attempt;
        long _config, _revision = -1;
        bool _ready, _storageBlocked, _inFlight;
        long? _terminalRevision;
        PendingCommand _pending;

        // Defaults stay tutorial-only. Each provider opts into its own exact
        // capability. The disposable Editor bridge may enable battle and P1
        // together (decision 2026-12-15): they still share this one gate, so at
        // most one sealed command of either kind exists or is in flight.
        public SessionBarrier(IPendingCommandStore store, bool allowBattle = false, bool allowLocalP1 = false,
            bool allowCollectAll = false, bool allowHatch = false)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _allowBattle = allowBattle; _allowLocalP1 = allowLocalP1;
            _allowCollectAll = allowLocalP1 && allowCollectAll;
            _allowHatch = allowLocalP1 && allowHatch;
        }

        bool AllowsEndpoint(string endpoint) => IsTutorialEndpoint(endpoint) || (_allowBattle && endpoint == "battle.resolve") ||
            (_allowLocalP1 && IsLocalP1Endpoint(endpoint) && (endpoint != "building.collect_all" || _allowCollectAll) &&
                (!IsHatchMutation(endpoint) || _allowHatch));
        public bool HasBattlePending => _pending?.Endpoint == "battle.resolve";
        public bool CanDispatchBattle => _allowBattle && HasBattlePending && _ready && !_storageBlocked && !_inFlight && !_terminalRevision.HasValue;

        public BindingStamp Stamp => new BindingStamp(_owner, _uid, _generation, _epoch);
        public bool CanStart => _ready && !_storageBlocked && _pending == null && !_inFlight;
        public bool HasPending => _pending != null;
        public bool StorageBlocked => _storageBlocked;
        public long Revision => _revision;

        public static bool IsTutorialEndpoint(string endpoint)
        {
            switch (endpoint)
            {
                case "region.profile_confirm": case "intro.complete_or_skip":
                case "leader.create": case "tutorial.find_egg": case "tutorial.place_egg":
                case "tutorial.hatch_complete": case "tutorial.dragon_seen":
                case "tutorial.build_farm": case "building.collect": case "tutorial.feed":
                case "tutorial.complete": return true;
                default: return false;
            }
        }

        public static bool IsLocalP1Endpoint(string endpoint) =>
            endpoint == "building.create" || endpoint == "building.upgrade" || endpoint == "quest.claim" ||
            endpoint == "dragon.feed" || endpoint == "building.collect_all" || IsHatchMutation(endpoint);

        // A preview never acquires a request ID or enters the pending store.
        public static bool IsHatchMutation(string endpoint) =>
            endpoint == "egg.hatch_start" || endpoint == "egg.hatch_claim";

        // Call ONLY after successful verified bootstrap or explicit takeover.
        // A takeover challenge is not a binding. Never choose an epoch locally.
        public BindingStamp InstallVerifiedBinding(string uid, long epoch)
        {
            if (string.IsNullOrEmpty(uid) || epoch < 1 || epoch > MaxWireInteger)
                throw new ArgumentException("Invalid binding");
            if (_uid == uid && epoch < _epoch)
                throw new InvalidOperationException("Epoch regression");
            // A verified new transport does not reset authoritative account progress.
            // Keep the last accepted revision for the same UID, never for another UID.
            bool sameAccount = _uid == uid;
            var knownTerminal = sameAccount ? _terminalRevision : null;
            var knownCommand = knownTerminal.HasValue ? _pending : null;
            long floor = sameAccount ? Math.Max(_revision, knownTerminal ?? -1) : -1;
            InvalidateTransport();
            _uid = uid; _epoch = epoch; _revision = floor; _config = 0;
            _pending = null; _terminalRevision = null; _storageBlocked = false;
            try
            {
                var loaded = _store.Load(uid);
                if (loaded != null && (loaded.Uid != uid || !AllowsEndpoint(loaded.Endpoint)))
                    throw new InvalidOperationException("Pending outside verified account or transport scope");
                _pending = loaded;
                // A persisted command proves that this account previously observed at
                // least ExpectedRevision, even after process restart or sign-out.
                if (loaded != null) _revision = Math.Max(_revision, loaded.ExpectedRevision);
                // Rebinding transport alone does not invalidate an authenticated
                // terminal receipt. Reconcile it with a fresh read, not a resend.
                if (knownCommand != null && loaded != null && loaded.RequestId == knownCommand.RequestId)
                {
                    if (loaded.Endpoint != knownCommand.Endpoint ||
                        loaded.ConfigVersion != knownCommand.ConfigVersion ||
                        loaded.ExpectedRevision != knownCommand.ExpectedRevision ||
                        !loaded.CopyPayload().AsSpan().SequenceEqual(knownCommand.CopyPayload()))
                        throw new InvalidOperationException("Pending identity changed");
                    _terminalRevision = knownTerminal;
                }
            }
            catch
            {
                _storageBlocked = true;
                // Preserve the in-memory proof across another attempt to recover
                // a temporarily unavailable store. No writes while blocked.
                _pending = knownCommand;
                _terminalRevision = knownTerminal;
            }
            return Stamp;
        }

        // Called on pause, timeout, offline, auth refresh or session replacement.
        // Invalidate every outstanding callback; preserve durable pending data.
        public void InvalidateTransport()
        {
            _generation = checked(_generation + 1);
            _ready = false; _inFlight = false;
        }

        public void SignOut()
        {
            InvalidateTransport();
            _uid = null; _epoch = 0; _config = 0; _revision = -1;
            _pending = null; _terminalRevision = null; _storageBlocked = false;
            // No deletion: the old UID can recover its own pending later.
        }

        public bool IsCurrent(BindingStamp stamp) =>
            _uid != null && ReferenceEquals(stamp.Owner, _owner) && stamp.Uid == _uid && stamp.Generation == _generation && stamp.Epoch == _epoch;

        // Invoke after the adapter has fully validated and atomically installed
        // a coherent snapshot/delta. Never pass a receipt as a read checkpoint.
        public bool AcceptRead(BindingStamp stamp, long config, long revision, bool ready)
        {
            if (!IsCurrent(stamp) || config < 1 || config > MaxWireInteger ||
                revision < 0 || revision > MaxWireInteger || revision < _revision) return false;
            _config = config; _revision = revision; _ready = ready;
            if (ready && !_storageBlocked && _terminalRevision.HasValue && revision >= _terminalRevision.Value && _pending != null)
            {
                try
                {
                    _store.Delete(_uid, _pending.RequestId);
                    _pending = null; _terminalRevision = null;
                }
                catch { _storageBlocked = true; _ready = false; }
            }
            return true;
        }

        // Payload must already have passed the endpoint-specific raw codec.
        // Persistence precedes transport; a failed/ambiguous store write blocks
        // further commands until the adapter recovers the secure store.
        public bool TryStart(string endpoint, byte[] validatedPayload)
        {
            if (!CanStart || !AllowsEndpoint(endpoint)) return false;
            var command = new PendingCommand(_uid, Guid.NewGuid().ToString("D"), endpoint,
                _config, _revision, validatedPayload);
            try { _store.Save(command); }
            catch { _storageBlocked = true; _ready = false; return false; }
            _pending = command;
            return true;
        }

        // Send only this command, with current transport epoch; config/payload/
        // expected_revision/request_id stay fixed even after takeover.
        public bool TryDispatch(out DispatchTicket ticket)
        {
            ticket = default;
            if (!_ready || _storageBlocked || _inFlight || _pending == null || _terminalRevision.HasValue || !AllowsEndpoint(_pending.Endpoint)) return false;
            _inFlight = true; _attempt = checked(_attempt + 1);
            ticket = new DispatchTicket(Stamp, _attempt, _pending);
            return true;
        }

        bool Matches(DispatchTicket ticket) =>
            _inFlight && IsCurrent(ticket.Binding) && ticket.Attempt == _attempt &&
            ReferenceEquals(ticket.Command, _pending);

        // A timeout is not a rejection. Wait for a fresh read, retry exact ID.
        public bool TransportUnknown(DispatchTicket ticket)
        {
            if (!Matches(ticket)) return false;
            InvalidateTransport(); return true;
        }

        // Only a validated, matching committed/rejected durable receipt.
        // Never apply wallet/XP from the receipt. Invalidate old callbacks and
        // require a NEW coherent read before deleting pending or enabling input.
        public bool AcceptTerminal(DispatchTicket ticket, string requestId, long receiptRevision)
        {
            if (!Matches(ticket) || requestId != _pending.RequestId ||
                receiptRevision < 0 || receiptRevision > MaxWireInteger) return false;
            _terminalRevision = receiptRevision;
            InvalidateTransport(); return true;
        }
    }
}
