extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dravio.Core.Network;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeCore = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    // Live probe of the REAL Editor bridge controller against a disposable
    // `run-local.sh --serve-pve` stack (Auth + PostgreSQL + ENGINE_V1 worker).
    // Runs only when DRAVIO_PVE_DESCRIPTOR names that stack's descriptor; the
    // pending store is in memory because DPAPI is Windows-only. Not Unity,
    // Android or balance evidence.
    [Category("LocalPveLive")]
    public sealed class LocalPveLiveTests
    {
        sealed class MemoryStore : BridgeCore.IPendingCommandStore
        {
            readonly Wire.SliceCodec _codec;
            BridgeCore.PendingCommand _saved;
            public int Writes, Deletes;
            public MemoryStore(Wire.SliceCodec codec) { _codec = codec; }
            public BridgeCore.PendingCommand Load(string uid) => _saved?.Uid == uid ? _saved : null;
            public void Save(BridgeCore.PendingCommand command)
            {
                _codec.ValidatePayload(command.Endpoint, command.CopyPayload());
                if (_saved != null) throw new InvalidOperationException("One sealed command only");
                _saved = command; Writes++;
            }
            public void Delete(string uid, string requestId)
            {
                if (_saved?.RequestId == requestId) { _saved = null; Deletes++; }
            }
            public string Endpoint => _saved?.Endpoint;
        }

        static string Repo()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json")))
                    return d.FullName;
            throw new InvalidOperationException("Repository required");
        }

        static LocalTransportFrame Frame(Bridge.EditorBridgeController bridge) =>
            JsonSerializer.Deserialize<LocalTransportFrame>(bridge.ExportFrame(), new JsonSerializerOptions { IncludeFields = true });

        [Test]
        public async Task Editor_bridge_plays_engine_v1_pve_on_the_shared_gate()
        {
            string descriptor = Environment.GetEnvironmentVariable("DRAVIO_PVE_DESCRIPTOR");
            if (string.IsNullOrEmpty(descriptor)) Assert.Ignore("Set DRAVIO_PVE_DESCRIPTOR to a run-local.sh --serve-pve descriptor");
            MemoryStore store = null;
            using var bridge = new Bridge.EditorBridgeController(descriptor, Repo(), (uid, codec) => store = new MemoryStore(codec));
            await bridge.Connect();
            var f = Frame(bridge);
            Assert.IsTrue(f.HasSnapshot && f.HasBattle, f.Status);
            Assert.IsFalse(f.Battle.CanStart, "No battle before the tutorial");

            for (int i = 0; i < 40 && f.Snapshot.CompletedSteps.Length < 11; i++)
            {
                int before = f.Snapshot.CompletedSteps.Length;
                await bridge.Next();
                f = Frame(bridge);
                if (f.Snapshot.CompletedSteps.Length == before) await Task.Delay(1000);
            }
            Assert.AreEqual(11, f.Snapshot.CompletedSteps.Length, f.Status);
            var dragon = f.Snapshot.ActiveDragons.Single();
            Assert.IsTrue(BattleSelection.Eligible(dragon), "Controlled birth time makes the starter juvenile: " + dragon.Age);
            Assert.IsTrue(f.Battle.CanStart && f.CanStart && !f.Battle.Pending);

            // A stale displayed checkpoint is refused before anything is sealed.
            int writes = store.Writes;
            await bridge.StartBattle(f.Snapshot.Uid, f.Snapshot.Epoch, f.Snapshot.ConfigVersion, f.Snapshot.Revision - 1,
                "PVE_001", new[] { dragon.Id }, new[] { 0 }, new[] { "nearest" });
            Assert.AreEqual(writes, store.Writes, "Stale selection must not seal a command");
            await bridge.Refresh();
            f = Frame(bridge);
            Assert.IsTrue(f.CanStart, f.Status);

            string firstBattle = null;
            foreach (var stage in new[] { "PVE_001", "PVE_002" })
            {
                long revision = f.Snapshot.Revision;
                long gold = f.Snapshot.Wallet.Single(w => w.Id == "gold").Amount;
                string status = await bridge.StartBattle(f.Snapshot.Uid, f.Snapshot.Epoch, f.Snapshot.ConfigVersion,
                    f.Snapshot.Revision, stage, new[] { dragon.Id }, new[] { 0 }, new[] { "nearest" });
                f = Frame(bridge);
                var b = f.Battle;
                Assert.IsNotNull(b.Outcome, stage + ": " + status);
                Assert.AreEqual("Committed", b.Phase);
                Assert.AreEqual(stage, b.StageId);
                Assert.IsFalse(b.Pending); Assert.IsNull(store.Endpoint, "Terminal + ready read deleted the sealed battle");
                Assert.IsTrue(f.CanStart && b.CanStart, "Gate is writable again for battle and P1");
                Assert.Greater(b.Ticks, 0); Assert.Greater(b.ReplayBytes, 0);
                Assert.Greater(f.Snapshot.Revision, revision);
                Assert.AreEqual("battle.resolve", f.ActionReceipt?.Endpoint);
                if (b.Outcome == "win")
                {
                    Assert.AreEqual("battle.resolve", f.Rewards?.Endpoint, "Win grants are presented from the receipt");
                    var granted = f.Rewards.Entries.Where(e => e.Id == "gold").Sum(e => e.Amount);
                    Assert.AreEqual(gold + granted, f.Snapshot.Wallet.Single(w => w.Id == "gold").Amount, "Wallet comes from the read");
                }

                await bridge.LoadReplay();
                f = Frame(bridge);
                Assert.IsNotNull(f.Battle.ReplayBase64, f.Status);
                var replay = BattleReplayV1.FromBase64(f.Battle.ReplayBase64);
                Assert.AreEqual(f.Battle.BattleId, replay.BattleId);
                Assert.AreEqual(f.Battle.Ticks, replay.Ticks);
                Assert.AreEqual(f.Battle.Outcome == "win", replay.Win);
                var playback = new BattleReplayPlayback(replay);
                playback.AdvanceTo(replay.Ticks);
                Assert.IsTrue(playback.Finished);
                Assert.AreNotEqual(firstBattle, f.Battle.BattleId);
                firstBattle = f.Battle.BattleId;
                TestContext.Progress.WriteLine(JsonSerializer.Serialize(new { stage, outcome = f.Battle.Outcome, ticks = f.Battle.Ticks,
                    replay_bytes = f.Battle.ReplayBytes, events = replay.Events.Count, revision = f.Snapshot.Revision }));
            }

            // P1 on the same gate still works after battles (one command at a time).
            await bridge.FeedDragon(f.Snapshot.Uid, f.Snapshot.Epoch, f.Snapshot.ConfigVersion, f.Snapshot.Revision,
                f.Snapshot.AsOfMilliseconds, dragon.Id, 1);
            var after = Frame(bridge);
            Assert.AreEqual("dragon.feed", after.ActionReceipt?.Endpoint, after.Status + " | " + after.ConnectionReason);
            Assert.IsTrue(after.CanStart && after.Battle.CanStart, after.Status);

            // Older --serve-pve descriptors still run the battle and feed probe.
            if (after.SupportsHatch) await StartRewardHatch(bridge, store, after);
        }

        static async Task StartRewardHatch(Bridge.EditorBridgeController bridge, MemoryStore store, LocalTransportFrame frame)
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(frame) && state.CanHatch, frame.Status);
            var s = state.Snapshot;
            var egg = s.Eggs.Single(e => e.SpeciesId == "DRG_002"); // PVE_001 first win
            int writes = store.Writes;
            await bridge.HatchPreview(s.Uid, s.Epoch, s.ConfigVersion, s.Revision, s.AsOfMilliseconds, egg.Id);
            frame = Frame(bridge);
            Assert.IsTrue(state.Apply(frame) && state.HatchPreview?.Eligible == true, frame.Status);
            var preview = state.HatchPreview;
            Assert.AreEqual(egg.Id, preview.EggId);
            Assert.AreEqual(0, preview.PendingHatch);
            Assert.AreEqual(writes, store.Writes, "Preview must not seal a command");
            Assert.IsNull(frame.ActionReceipt);

            await bridge.HatchStart(s.Uid, s.Epoch, s.ConfigVersion, s.Revision, s.AsOfMilliseconds,
                egg.Id, preview.SlotIds.Single(), preview.PreviewId);
            frame = Frame(bridge);
            Assert.IsTrue(state.Apply(frame) && frame.ActionReceipt?.Committed == true, frame.Status);
            Assert.AreEqual("egg.hatch_start", state.LastAction?.Endpoint);
            var start = state.LastAction.Hatch;
            Assert.AreEqual(egg.Id, start.EggId);
            Assert.AreEqual(writes + 1, store.Writes);
            Assert.IsNull(store.Endpoint);

            var started = state.Snapshot;
            await bridge.HatchClaim(started.Uid, started.Epoch, started.ConfigVersion, started.Revision,
                started.AsOfMilliseconds, start.JobId);
            Assert.AreEqual(writes + 1, store.Writes, "An early claim must not pass the bridge gate");

            // A reservation must survive another read without granting a dragon early.
            await bridge.Refresh();
            frame = Frame(bridge);
            Assert.IsTrue(state.Apply(frame) && state.CanHatch && frame.Battle.CanStart, frame.Status);
            Assert.IsNull(frame.ActionReceipt);
            var pending = state.Snapshot;
            Assert.IsFalse(pending.Eggs.Any(e => e.Id == egg.Id));
            Assert.AreEqual(s.OwnedCount, pending.OwnedCount);
            var job = pending.Jobs.Single(j => j.Id == start.JobId && j.Kind == "hatch");
            Assert.AreEqual(egg.Id, job.TargetId);
            Assert.AreEqual("started", job.State);
            Assert.AreEqual(start.ReadyAtMilliseconds, job.EndAtMilliseconds);
            Assert.Greater(job.EndAtMilliseconds, frame.ServerTimeMilliseconds);
            TestContext.Progress.WriteLine(JsonSerializer.Serialize(new { egg.SpeciesId, job.State, preview.DurationSeconds }));
        }
    }
}
