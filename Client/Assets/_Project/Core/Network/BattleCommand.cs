using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Globalization;

namespace Dravio.Core.Network
{
    // Local selection only; fields emitted are exactly the existing
    // battle.resolve payload. Stage/HQ/previous-stage admission is server-owned.
    public sealed class BattleSelection
    {
        public sealed class Member
        {
            public string DragonId;
            public int Position;
            public string TargetPriority;
            public string[] SkillOrder;
        }
        public string StageId;
        public Member[] Team;

        public static bool IsStage(string id) => id == "PVE_001" || id == "PVE_002" ||
            id == "PVE_003" || id == "PVE_004";
        public static bool Eligible(SliceSnapshot.DragonRow d) => d != null &&
            (d.Age == "juvenile" || d.Age == "adult") && d.Activity == "idle" && d.HealthMilli >= 40000;
        static bool Priority(string s) => s == "nearest" || s == "lowest_hp" || s == "strongest" || s == "protect_ally";
        static bool Id(string s) => !string.IsNullOrEmpty(s) && s.Length <= 128;

        // Escape each UTF-16 code unit (including surrogate pairs). The
        // approved strict codec independently rejects malformed Unicode.
        static string Quote(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c < 32 || c == '"' || c == '\\' || c > 126)
                    b.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }

        public byte[] BuildPayload(SliceSnapshot snapshot)
        {
            if (snapshot == null || !snapshot.ServerReady || snapshot.CompletedSteps?.Length != 11 ||
                !IsStage(StageId) || Team == null || Team.Length < 1 || Team.Length > 5)
                throw new InvalidOperationException("Battle selection unavailable");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var positions = new HashSet<int>();
            var lineup = new List<string>();
            var tactics = new List<string>();
            foreach (var m in Team)
            {
                if (m == null || !Id(m.DragonId) || m.Position < 0 || m.Position > 4 ||
                    !ids.Add(m.DragonId) || !positions.Add(m.Position) || !Priority(m.TargetPriority) ||
                    m.SkillOrder == null || m.SkillOrder.Length > 5 ||
                    m.SkillOrder.Any(id => !Id(id)) || m.SkillOrder.Distinct(StringComparer.Ordinal).Count() != m.SkillOrder.Length)
                    throw new InvalidOperationException("Invalid lineup/tactics");
                var dragon = snapshot.ActiveDragons.SingleOrDefault(d => d.Id == m.DragonId);
                if (!Eligible(dragon) || dragon.EquippedSkillIds == null ||
                    m.SkillOrder.Any(id => !dragon.EquippedSkillIds.Contains(id)))
                    throw new InvalidOperationException("Dragon not eligible");
                string idJson = Quote(m.DragonId);
                lineup.Add("{\"dragon_id\":" + idJson + ",\"position\":" + m.Position.ToString(CultureInfo.InvariantCulture) + "}");
                tactics.Add("{\"dragon_id\":" + idJson + ",\"target_priority\":" + Quote(m.TargetPriority) +
                    ",\"skill_order\":[" + string.Join(",", m.SkillOrder.Select(Quote)) + "]}");
            }
            return Encoding.UTF8.GetBytes("{\"stage_id\":" + Quote(StageId) + ",\"lineup\":[" +
                string.Join(",", lineup) + "],\"tactics\":[" + string.Join(",", tactics) + "]}");
        }
    }

    // NOT a new server DTO. This is a projection of a response that has
    // passed the approved raw codec and authenticated transport. Never map
    // HTTP errors or client predictions into durable receipts.
    public sealed class VerifiedBattleReply
    {
        public string RequestId, Status, BattleId, Outcome, ErrorCode;
        public long RetryAfterMs, Revision;
        // Exact grants projected only after strict committed response validation.
        public RewardReceipt.Entry[] Grants;
        // Provider must distinguish durable rejection from transient admission,
        // transport/session errors. BATTLE_BUSY is never terminal.
        public bool DurableTerminal;
    }

    public enum BattlePhase { Idle, AwaitingRead, Recovering, Waiting, Busy, Committed, Aborted, Rejected, Blocked }

    public sealed class BattleCommandFlow
    {
        readonly SessionBarrier _gate;
        readonly IPendingPayloadValidator _codec;
        readonly Func<long> _monotonicMs;
        long _retryAt;
        string _request, _battleId;
        BattlePhase _phase = BattlePhase.Idle;
        public BattlePhase Phase => _phase;
        public string BattleId => _battleId;
        public string Outcome { get; private set; }
        public string ErrorCode { get; private set; }
        public bool HasPending => _gate.HasBattlePending;
        public bool CanStart => _gate.CanStart;
        public bool CanRetry => _gate.CanDispatchBattle && _monotonicMs() >= _retryAt;
        public long RetryRemainingMs => Math.Max(0L, _retryAt - _monotonicMs());

        public BattleCommandFlow(SessionBarrier sharedGate, IPendingPayloadValidator codec, Func<long> monotonicMs)
        {
            _gate = sharedGate ?? throw new ArgumentNullException(nameof(sharedGate));
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
            _monotonicMs = monotonicMs ?? throw new ArgumentNullException(nameof(monotonicMs));
        }

        // Call after verified binding/read, not on a challenge. After process
        // restart only the encrypted command is known; no invented battle ID.
        public void ObserveRead()
        {
            if (_gate.StorageBlocked) { _phase = BattlePhase.Blocked; return; }
            if (_gate.HasBattlePending && _phase == BattlePhase.Idle) _phase = BattlePhase.Recovering;
            if (_gate.HasBattlePending && _phase == BattlePhase.Blocked) _phase = BattlePhase.Recovering;
        }

        public bool TryStart(BattleSelection selection, SliceSnapshot snapshot)
        {
            if (!_gate.CanStart || snapshot == null || snapshot.Uid != _gate.Stamp.Uid ||
                snapshot.Epoch != _gate.Stamp.Epoch || snapshot.Revision != _gate.Revision) return false;
            var payload = selection.BuildPayload(snapshot);
            _codec.Validate("battle.resolve", (byte[])payload.Clone());
            if (!_gate.TryStart("battle.resolve", payload)) return false;
            _request = null; _battleId = null; Outcome = null; ErrorCode = null; _retryAt = 0;
            _phase = BattlePhase.Recovering;
            return true;
        }

        public bool TryDispatch(out DispatchTicket ticket)
        {
            ticket = default;
            if (!CanRetry || !_gate.TryDispatch(out ticket)) return false;
            if (_request != ticket.Command.RequestId)
            {
                _request = ticket.Command.RequestId; _battleId = null; Outcome = null; ErrorCode = null;
            }
            return true;
        }

        void Delay(long ms)
        {
            long now = Math.Max(0, _monotonicMs());
            _retryAt = ms > long.MaxValue - now ? long.MaxValue : now + ms;
        }

        // Unknown/transport failure must leave pending sealed. Ignore callbacks
        // from older generations or attempts (the gate owns callback identity).
        public bool Unknown(DispatchTicket ticket)
        {
            if (!_gate.TransportUnknown(ticket)) return false;
            _phase = BattlePhase.AwaitingRead;
            return true;
        }

        static bool BoundedId(string s) => !string.IsNullOrEmpty(s) && s.Length <= 128;
        static bool Revision(long n) => n >= 0 && n <= SessionBarrier.MaxWireInteger;

        public bool Accept(DispatchTicket ticket, VerifiedBattleReply reply)
        {
            if (ticket.Command == null || ticket.Command.Endpoint != "battle.resolve") return false;
            if (reply == null || reply.RequestId != ticket.Command.RequestId) { Unknown(ticket); return false; }
            if (reply.Status == "pending")
            {
                if (reply.DurableTerminal || !BoundedId(reply.BattleId) || reply.RetryAfterMs < 1 ||
                    reply.RetryAfterMs > SessionBarrier.MaxWireInteger ||
                    (_battleId != null && _battleId != reply.BattleId))
                { Unknown(ticket); return false; }
                if (!_gate.TransportUnknown(ticket)) return false;
                _battleId = reply.BattleId; Delay(reply.RetryAfterMs);
                _phase = BattlePhase.Waiting; return true;
            }
            if (reply.Status == "rejected" && reply.ErrorCode == "BATTLE_BUSY")
            {
                if (!Revision(reply.Revision) || !_gate.TransportUnknown(ticket)) return false;
                // D23 default polling interval; no retry_after_ms in rejected DTO.
                Delay(1000); ErrorCode = "BATTLE_BUSY"; _phase = BattlePhase.Busy; return true;
            }
            bool committed = reply.Status == "committed" && BoundedId(reply.BattleId) &&
                (reply.Outcome == "win" || reply.Outcome == "loss") &&
                (_battleId == null || _battleId == reply.BattleId);
            bool rejected = reply.Status == "rejected" && !string.IsNullOrEmpty(reply.ErrorCode) &&
                reply.ErrorCode != "SESSION_REPLACED" && reply.ErrorCode != "REQUEST_CONFLICT" &&
                reply.ErrorCode != "VERSION_MISMATCH";
            if (!reply.DurableTerminal || !Revision(reply.Revision) || !(committed || rejected))
            { Unknown(ticket); return false; }
            if (!_gate.AcceptTerminal(ticket, reply.RequestId, reply.Revision)) return false;
            _retryAt = 0;
            if (committed) { _battleId = reply.BattleId; Outcome = reply.Outcome; ErrorCode = null; _phase = BattlePhase.Committed; }
            else
            {
                Outcome = null; ErrorCode = reply.ErrorCode;
                _phase = reply.ErrorCode == "BATTLE_ABORTED" ? BattlePhase.Aborted : BattlePhase.Rejected;
            }
            // Terminal is not permission to write. Gate waits for ready read,
            // reconciles revision, and atomically deletes the pending blob.
            return true;
        }
    }
}
