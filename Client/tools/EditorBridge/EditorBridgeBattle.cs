using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Disposable Editor PvE (ENGINE_V1 loopback, run-local.sh --serve-pve).
    // Battle shares the P1 gate: one sealed command of either kind at a time.
    // The server owns admission, seed, simulation, result and grants; this
    // side only seals the selection, polls the same request_id and projects
    // verified receipts. Enabled only when the descriptor says pve_engine.
    public sealed partial class EditorBridgeController
    {
        const int MaxBattlePolls = 60;
        readonly Stopwatch battleClock = Stopwatch.StartNew();
        BattleCommandFlow? battle;
        LocalBattleFrame lastBattle = new LocalBattleFrame();

        sealed class PayloadCheck : IPendingPayloadValidator
        {
            readonly SliceCodec codec;
            public PayloadCheck(SliceCodec codec) { this.codec = codec; }
            public void Validate(string endpoint, byte[] exactPayload) => codec.ValidatePayload(endpoint, exactPayload);
        }

        BattleCommandFlow Flow()
        {
            if (!codec.LocalBattleEnabled) throw new InvalidOperationException("PvE engine not served by this descriptor");
            if (session == null) throw new InvalidOperationException("No verified binding");
            return battle ??= new BattleCommandFlow(session.Gate, new PayloadCheck(codec), () => battleClock.ElapsedMilliseconds);
        }

        // Named selection only: stage plus up to five (dragon, slot, priority).
        // Skill order stays empty (server default rotation). The displayed
        // checkpoint must still be the current one, as for P1 commands.
        public Task<string> StartBattle(string uid, long epoch, long config, long revision, string stageId,
            string[] dragons, int[] positions, string[] priorities) => Run(async () =>
        {
            if (session?.CanStart != true || session.View == null || driver == null || challenge != null ||
                confirmation != null || takeoverReceipt != null)
                throw new InvalidOperationException("No coherent writable checkpoint");
            var view = session.View;
            if (view.Uid != uid || view.Epoch != epoch || view.ConfigVersion != config || view.Revision != revision)
                throw new InvalidOperationException("Displayed checkpoint is stale");
            if (dragons == null || positions == null || priorities == null || dragons.Length != positions.Length ||
                dragons.Length != priorities.Length)
                throw new ArgumentException("Invalid lineup");
            var selection = new BattleSelection
            {
                StageId = stageId,
                Team = dragons.Select((id, i) => new BattleSelection.Member { DragonId = id, Position = positions[i],
                    TargetPriority = priorities[i], SkillOrder = Array.Empty<string>() }).ToArray()
            };
            var flow = Flow();
            if (!flow.TryStart(selection, EditorSnapshotMapper.Map(view)))
                throw new InvalidOperationException("Battle not admitted locally");
            lastBattle = new LocalBattleFrame { StageId = stageId };
            await BattleLoop();
        });

        public Task<string> RetryBattle() => Run(ResumeBattle);

        // Fetch the stored replay_v1 bytes of the last committed battle. A failed
        // replay read is presentation only: it never blocks writes.
        public Task<string> LoadReplay() => Run(async () =>
        {
            if (boundLogin == null || lastBattle.Outcome == null || string.IsNullOrEmpty(lastBattle.BattleId))
                throw new InvalidOperationException("No committed battle");
            try
            {
                var bytes = await http.SendReplayFixture(lastBattle.BattleId, boundLogin.AccessToken, Ct);
                if (lastBattle.ReplayBytes != 0 && bytes.Length != lastBattle.ReplayBytes)
                    throw new FormatException("Replay size differs from receipt");
                lastBattle.ReplayBase64 = Convert.ToBase64String(bytes);
                audit = "Replay loaded: " + bytes.Length + " bytes; " + audit;
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                audit = "Replay unavailable; " + audit;
            }
        });

        async Task ResumeBattle()
        {
            var flow = Flow();
            if (!flow.HasPending) throw new InvalidOperationException("No sealed battle");
            await BattleLoop();
        }

        // Dispatch, then poll the SAME request after each verified read until a
        // durable receipt. Pending and BATTLE_BUSY are never terminal.
        async Task BattleLoop()
        {
            var flow = Flow();
            for (int poll = 0; poll < MaxBattlePolls && flow.HasPending; poll++)
            {
                long wait = flow.RetryRemainingMs;
                if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(wait, 5000)), Ct);
                if (!session!.Gate.CanDispatchBattle)
                {
                    // Pending, busy or unknown retired the transport: a fresh
                    // coherent read comes first (and may reconcile a terminal).
                    await Read(false);
                    if (!session.IsSynchronized || Reason != LocalConnectionReason.None) return;
                    continue;
                }
                if (!await DispatchBattle()) return;
            }
            audit = "Battle " + flow.Phase + (lastBattle.Outcome == null ? "" : " " + lastBattle.Outcome) +
                (lastBattle.ErrorCode == null ? "" : " " + lastBattle.ErrorCode) + "; " + audit;
        }

        async Task<bool> DispatchBattle()
        {
            var flow = Flow();
            if (!flow.TryDispatch(out var ticket)) return true; // retry delay not yet elapsed
            var token = boundLogin?.AccessToken ?? throw new InvalidOperationException("No verified binding");
            JsonElement receipt;
            try { receipt = await Observe(() => http.SendMutation(ticket, token, Ct)); }
            catch { flow.Unknown(ticket); throw; }
            var reply = Project(receipt);
            if (!flow.Accept(ticket, reply)) { audit = "Battle reply not accepted; refresh required"; return false; }
            if (flow.Phase == BattlePhase.Committed || flow.Phase == BattlePhase.Aborted || flow.Phase == BattlePhase.Rejected)
            {
                CaptureBattle(ticket.Command, receipt);
                await Read(false);
            }
            return true;
        }

        static VerifiedBattleReply Project(JsonElement r)
        {
            string status = r.GetProperty("status").GetString()!;
            var reply = new VerifiedBattleReply { RequestId = r.GetProperty("request_id").GetString()!, Status = status };
            if (status == "pending")
            {
                reply.BattleId = r.GetProperty("battle_id").GetString()!;
                reply.RetryAfterMs = r.GetProperty("retry_after_ms").GetInt64();
                return reply;
            }
            reply.Revision = r.GetProperty("revision").GetInt64();
            if (status == "committed")
            {
                var result = r.GetProperty("result");
                reply.BattleId = result.GetProperty("battle_id").GetString()!;
                reply.Outcome = result.GetProperty("outcome").GetString()!;
                reply.DurableTerminal = true;
                return reply;
            }
            reply.ErrorCode = r.GetProperty("error_code").GetString()!;
            reply.DurableTerminal = reply.ErrorCode != "BATTLE_BUSY";
            return reply;
        }

        void CaptureBattle(PendingCommand command, JsonElement receipt)
        {
            var frame = new LocalBattleFrame { StageId = lastBattle.StageId ?? StageOf(command) };
            if (receipt.GetProperty("status").GetString() == "committed")
            {
                var result = receipt.GetProperty("result");
                frame.BattleId = result.GetProperty("battle_id").GetString()!;
                frame.Outcome = result.GetProperty("outcome").GetString()!;
                var summary = result.GetProperty("summary");
                frame.Ticks = summary.GetProperty("ticks").GetInt64();
                frame.Reason = summary.GetProperty("reason").GetString()!;
                var replay = result.GetProperty("replay");
                frame.ReplayBytes = replay.ValueKind == JsonValueKind.Object ? replay.GetProperty("bytes").GetInt64() : 0;
            }
            else frame.ErrorCode = receipt.GetProperty("error_code").GetString()!;
            lastBattle = frame;
            CaptureReceipt("battle.resolve", receipt, command.CopyPayload(), command.ConfigVersion);
        }

        static string StageOf(PendingCommand command) =>
            SliceCodec.Raw(command.CopyPayload()).GetProperty("stage_id").GetString()!;

        void AttachBattle(LocalTransportFrame frame)
        {
            frame.HasBattle = codec.LocalBattleEnabled && session != null;
            if (!frame.HasBattle) return;
            var copy = lastBattle.Copy();
            copy.Phase = (battle?.Phase ?? BattlePhase.Idle).ToString();
            copy.Pending = session!.Gate.HasBattlePending;
            copy.CanStart = frame.CanStart && (frame.Snapshot?.CompletedSteps?.Length ?? 0) == 11;
            copy.RetryRemainingMs = battle?.RetryRemainingMs ?? 0;
            frame.Battle = copy;
        }
    }
}
