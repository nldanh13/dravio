extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeCore = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    public sealed class LocalP1BridgeTests
    {
        const string Uid = "00000000-0000-4000-8000-000000000051";
        const string Time0 = "2026-12-11T00:00:00.000Z";
        static byte[] Raw(object value) => JsonSerializer.SerializeToUtf8Bytes(value);
        static Wire.SliceCodec Codec(bool local = true)
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json");
                if (File.Exists(p)) return new Wire.SliceCodec(File.ReadAllBytes(p), allowLocalP1: local);
            }
            throw new InvalidOperationException("Generated contract missing");
        }
        static byte[] Bootstrap(long revision = 11, long epoch = 1, int steps = 11)
        {
            string at = DateTimeOffset.Parse(Time0).AddMilliseconds(revision).ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            var snapshot = new
            {
                revision, as_of = at, hq_level = 2,
                tutorial_completed = Enumerable.Range(1, steps).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
                wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                    .Select(id => new { resource_id = id, amount = 1000, reserved = 0 }).ToArray(),
                buildings = new[] {
                    new { building_id = "actual-hq", def_id = "BLD_001", level = 2, x = -6, y = 0, rotation = 0, buffer_amount = 0, buffer_resource = (string)null },
                    new { building_id = "actual-farm", def_id = "BLD_004", level = 1, x = -6, y = 6, rotation = 0, buffer_amount = 200, buffer_resource = "food" }
                },
                active_dragons = new[] { new { dragon_id = "actual-dragon", species_id = "DRG_001", level = 2,
                    age = "baby", satiety_milli = 90000, energy_milli = 100000, health_milli = 100000,
                    activity = "idle", equipped_skill_ids = Array.Empty<string>() } },
                owned_count = 1, preserved_count = 0, eggs = Array.Empty<object>(), jobs = Array.Empty<object>(),
                quests = new[] { new { quest_id = "QST_021", period_id = "once", progress = 1, claimable = true, claimed = false } },
                tutorial_state = new { leader = new { template = "m", name = "Moc Long" }, intro_started_at = Time0,
                    starter_egg_id = "old-egg", starter_hatch_job_id = "old-hatch", starter_dragon_id = "actual-dragon", starter_farm_id = "actual-farm" }
            };
            return Raw(new { status = "ready", server_time = at, session_epoch = epoch, config_version = 1, revision, snapshot });
        }
        static Wire.TutorialReadView View(int steps = 11) => Wire.TutorialReadView.From(
            Wire.ReadCheckpoint.Accept(Codec(), Uid, "session.bootstrap", Bootstrap(steps: steps), 1, 1));
        static BridgeCore.LocalP1Command Command(BridgeCore.LocalP1Action action)
        {
            var c = BridgeCore.LocalP1Command.At(Bridge.EditorSnapshotMapper.Map(View()), action, "actual-farm");
            if (action == BridgeCore.LocalP1Action.CreateBuilding) { c.DefinitionId = "BLD_005"; c.X = -12; c.Y = -8; c.Rotation = 90; }
            if (action == BridgeCore.LocalP1Action.ClaimQuest) { c.TargetId = "QST_021"; c.PeriodId = "once"; }
            return c;
        }

        [Test]
        public void Four_named_actions_build_exact_schema_payloads_from_the_checkpoint()
        {
            var codec = Codec(); var view = View();
            foreach (BridgeCore.LocalP1Action action in Enum.GetValues(typeof(BridgeCore.LocalP1Action)))
            {
                var command = Command(action);
                var plan = Bridge.EditorP1Plan.Build(view, command);
                Assert.AreEqual(command.Endpoint, plan.Endpoint);
                codec.ValidatePayload(plan.Endpoint, plan.Payload);
                var payload = Wire.SliceCodec.Raw(plan.Payload);
                if (action == BridgeCore.LocalP1Action.UpgradeBuilding)
                {
                    Assert.AreEqual("actual-farm", payload.GetProperty("building_id").GetString());
                    Assert.AreEqual(2, payload.GetProperty("target_level").GetInt64());
                    Assert.AreEqual(1, payload.GetProperty("target_step").GetInt64());
                }
                if (action == BridgeCore.LocalP1Action.ClaimQuest)
                { Assert.AreEqual("QST_021", payload.GetProperty("quest_id").GetString()); Assert.AreEqual("once", payload.GetProperty("period_id").GetString()); }
                if (action == BridgeCore.LocalP1Action.CreateBuilding)
                { Assert.AreEqual(-12, payload.GetProperty("x").GetInt32()); Assert.AreEqual(-8, payload.GetProperty("y").GetInt32()); }
            }
        }

        [Test]
        public void Stale_identity_wrong_targets_and_unfinished_tutorial_do_not_create_commands()
        {
            var view = View();
            foreach (Action<BridgeCore.LocalP1Command> invalidate in new Action<BridgeCore.LocalP1Command>[] {
                c => c.Uid = "other", c => c.Epoch++, c => c.ConfigVersion++, c => c.Revision++, c => c.AsOfMilliseconds++, c => c.TargetId = "BLD_004" })
            {
                var command = Command(BridgeCore.LocalP1Action.CollectBuilding); invalidate(command);
                Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(view, command));
            }
            var wrongPeriod = Command(BridgeCore.LocalP1Action.ClaimQuest); wrongPeriod.PeriodId = "tomorrow";
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(view, wrongPeriod));
            var badCell = Command(BridgeCore.LocalP1Action.CreateBuilding); badCell.X = 32;
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(view, badCell));
            var tutorial = View(10);
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(tutorial,
                BridgeCore.LocalP1Command.At(Bridge.EditorSnapshotMapper.Map(tutorial), BridgeCore.LocalP1Action.CollectBuilding, "actual-farm")));
        }

        // Test-only durable identity stand-in. Real Windows DPAPI lifecycle
        // still requires an Editor machine; this test verifies the shared
        // session/codec protocol over persistence and process reconstruction.
        sealed class Store : BridgeCore.IPendingCommandStore
        {
            readonly Wire.SliceCodec _codec;
            public BridgeCore.PendingCommand Saved;
            public int Writes, Deletes;
            public bool FailNextDelete;
            public Store(Wire.SliceCodec codec) { _codec = codec; }
            public BridgeCore.PendingCommand Load(string uid)
            {
                if (Saved == null) return null;
                _codec.ValidatePayload(Saved.Endpoint, Saved.CopyPayload());
                return new BridgeCore.PendingCommand(Saved.Uid, Saved.RequestId, Saved.Endpoint,
                    Saved.ConfigVersion, Saved.ExpectedRevision, Saved.CopyPayload());
            }
            public void Save(BridgeCore.PendingCommand command)
            {
                Assert.IsNull(Saved, "An unresolved command cannot be replaced");
                _codec.ValidatePayload(command.Endpoint, command.CopyPayload()); Saved = command; Writes++;
            }
            public void Delete(string uid, string requestId)
            {
                Assert.AreEqual(uid, Saved.Uid); Assert.AreEqual(requestId, Saved.RequestId);
                if (FailNextDelete) { FailNextDelete = false; throw new IOException("Test storage unavailable"); }
                Saved = null; Deletes++;
            }
        }

        static byte[] Receipt(string endpoint, string requestId)
        {
            var job = new { job_id = "job-51", ready_at = Time0, config_version = 1 };
            object result = endpoint switch
            {
                "building.create" => new { building_id = "new-server-building", job },
                "building.upgrade" => new { building_id = "actual-farm", target_level = 2, target_step = 1, job },
                "building.collect" => new { entries = new[] { new { building_id = "actual-farm", resource_id = "food", collected = 7 } },
                    wallet_delta = new[] { new { resource_id = "food", amount = 7 } } },
                "quest.claim" => new { claim_key = "quest-QST_021-once", grants = new { resources = new[] { new { resource_id = "gold", amount = 5 } },
                    items = Array.Empty<object>(), gear_instance_ids = Array.Empty<string>(), entitlement_ids = Array.Empty<string>() } },
                _ => throw new ArgumentException()
            };
            return Raw(new { request_id = requestId, server_time = Time0, revision = 12, status = "committed", result, ledger_ids = Array.Empty<string>() });
        }

        [TestCase(BridgeCore.LocalP1Action.CollectBuilding)]
        [TestCase(BridgeCore.LocalP1Action.CreateBuilding)]
        [TestCase(BridgeCore.LocalP1Action.UpgradeBuilding)]
        [TestCase(BridgeCore.LocalP1Action.ClaimQuest)]
        public void Lost_receipt_restart_and_explicit_takeover_retry_preserve_one_command(BridgeCore.LocalP1Action action)
        {
            var codec = Codec(); var store = new Store(codec);
            var first = new Wire.TutorialClientSession(codec, store);
            first.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(first.AcceptRead(first.BeginRead("test", true), Bootstrap()));
            var plan = Bridge.EditorP1Plan.Build(first.View, Command(action));
            Assert.IsTrue(first.TryStart(plan.Endpoint, plan.Payload));
            Assert.IsTrue(first.TryDispatch(out var sent));
            byte[] original = codec.Mutation(sent);
            Assert.IsTrue(first.TransportUnknown(sent)); // server committed; reply was lost
            Assert.IsFalse(first.TryDispatch(out _), "A new read is mandatory after uncertainty");
            Assert.IsFalse(first.TryStart(plan.Endpoint, plan.Payload));

            // New process, independently verified explicit takeover epoch.
            var recovered = new Wire.TutorialClientSession(codec, store);
            recovered.InstallVerifiedBinding(Uid, 2, 1);
            Assert.IsFalse(recovered.TryDispatch(out _));
            Assert.IsTrue(recovered.AcceptRead(recovered.BeginRead("test", true), Bootstrap(12, 2)));
            Assert.IsFalse(recovered.CanStart, "An advanced snapshot alone does not resolve an unknown request");
            Assert.IsTrue(recovered.TryDispatch(out var retry));
            var a = Wire.SliceCodec.Raw(original); var b = Wire.SliceCodec.Raw(codec.Mutation(retry));
            foreach (string field in new[] { "request_id", "config_version", "expected_revision", "payload" })
                Assert.AreEqual(a.GetProperty(field).GetRawText(), b.GetProperty(field).GetRawText(), field);
            Assert.AreEqual(2, b.GetProperty("session_epoch").GetInt64());
            Assert.IsFalse(recovered.AcceptTerminal(sent, Receipt(plan.Endpoint, sent.Command.RequestId)), "A stale binding cannot finish the retry");
            Assert.IsTrue(recovered.AcceptTerminal(retry, Receipt(plan.Endpoint, retry.Command.RequestId)));
            Assert.IsFalse(recovered.CanStart); Assert.IsNotNull(store.Saved);
            Assert.IsTrue(recovered.AcceptRead(recovered.BeginRead("test", true), Bootstrap(12, 2)));
            Assert.IsTrue(recovered.CanStart); Assert.IsFalse(recovered.HasPending);
            Assert.AreEqual(1, store.Writes); Assert.AreEqual(1, store.Deletes);
        }

        [Test]
        public void Default_and_battle_scopes_reject_local_P1_even_when_pending_exists()
        {
            var codec = Codec(); var normal = Codec(false);
            foreach (var endpoint in new[] { "building.create", "building.upgrade", "quest.claim" })
            {
                Assert.IsFalse(Wire.SliceCodec.Enabled(endpoint));
                Assert.Throws<FormatException>(() => normal.ValidatePayload(endpoint, Raw(new { })));
            }
            Assert.Throws<FormatException>(() => codec.ValidatePayload("battle.resolve", Raw(new { })));
            var store = new Store(codec);
            var gate = new BridgeCore.SessionBarrier(store, allowLocalP1: true);
            var binding = gate.InstallVerifiedBinding(Uid, 1);
            Assert.IsTrue(gate.AcceptRead(binding, 1, 11, true));
            var plan = Bridge.EditorP1Plan.Build(View(), Command(BridgeCore.LocalP1Action.CreateBuilding));
            Assert.IsTrue(gate.TryStart(plan.Endpoint, plan.Payload));
            foreach (bool battle in new[] { false, true })
            {
                var other = new BridgeCore.SessionBarrier(store, allowBattle: battle);
                var stamp = other.InstallVerifiedBinding(Uid, 1);
                Assert.IsTrue(other.StorageBlocked);
                Assert.IsTrue(other.AcceptRead(stamp, 1, 11, true));
                Assert.IsFalse(other.TryDispatch(out _)); Assert.IsFalse(other.TryStart(plan.Endpoint, plan.Payload));
            }
            Assert.Throws<ArgumentException>(() => new BridgeCore.SessionBarrier(store, allowBattle: true, allowLocalP1: true));
        }

        static SliceSnapshot Snapshot() => JsonSerializer.Deserialize<SliceSnapshot>(
            JsonSerializer.Serialize(Bridge.EditorSnapshotMapper.Map(View()), new JsonSerializerOptions { IncludeFields = true }),
            new JsonSerializerOptions { IncludeFields = true });

        [Test]
        public void Construction_quote_uses_release_costs_and_blocks_unseen_instance_or_missing_rows()
        {
            var s = Snapshot();
            var command = LocalP1Command.At(s, LocalP1Action.CreateBuilding);
            command.DefinitionId = "BLD_005";
            Assert.IsTrue(LocalBuildingQuote.TryGet(s, command, out var quote));
            CollectionAssert.AreEqual(new[] { ("gold", 150L) }, quote.Cost);
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "build-unknown-def", Kind = "build", State = "started", TargetId = "not-in-buildings" } };
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _), "Missing job definition cannot justify a first-instance price");
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            s.Buildings.Single(b => b.Id == "actual-farm").Level = 12;
            var upgrade = LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, "actual-farm");
            s.HqLevel = 25;
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, upgrade, out _), "No extrapolation beyond the copied table");
            s.ConfigVersion = 2;
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, command, out _));
        }

        [Test]
        public void Every_local_action_block_has_VI_and_EN_copy()
        {
            foreach (LocalP1Block block in Enum.GetValues(typeof(LocalP1Block)))
                if (block != LocalP1Block.None)
                    foreach (var language in new[] { Lang.Vi, Lang.En })
                    {
                        string key = "ui.local_p1.block." + block;
                        Assert.IsTrue(Loc.Has(key)); Assert.AreNotEqual(key, Loc.Get(key, language));
                    }
            foreach (P1ActionBlock block in Enum.GetValues(typeof(P1ActionBlock)))
                if (block != P1ActionBlock.None) Assert.IsTrue(Loc.Has("ui.p1_reason." + block));
        }

        [Test]
        public void Receipt_feedback_waits_for_a_ready_read_and_never_changes_wallet()
        {
            var s = Snapshot();
            var state = new GameState();
            var id = "30000000-0000-4000-8000-000000000051";
            var frame = new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = false, Pending = true,
                ActionReceipt = new LocalActionReceipt { RequestId = id, Endpoint = "quest.claim", Revision = s.Revision, Committed = true },
                Rewards = new RewardReceipt { RequestId = id, Endpoint = "quest.claim", Revision = s.Revision,
                    Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 25 } } } };
            Assert.IsTrue(state.Apply(frame)); Assert.IsNull(state.LastAction); Assert.IsNull(state.TakeReward());
            frame.Pending = false; frame.CanStart = true;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.LastAction.Committed); Assert.AreEqual(25, state.TakeReward().Entries.Single().Amount);
            Assert.AreEqual(1000, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsTrue(state.Apply(frame)); Assert.IsNull(state.TakeReward());
            frame.Rewards = null;
            frame.ActionReceipt = new LocalActionReceipt { RequestId = "30000000-0000-4000-8000-000000000052",
                Endpoint = "building.create", Revision = s.Revision, ErrorCode = "CELL_OCCUPIED", Committed = false };
            Assert.IsTrue(state.Apply(frame)); Assert.AreEqual("CELL_OCCUPIED", state.LastAction.ErrorCode);
            Assert.AreEqual(2, state.Snapshot.Buildings.Length);
        }

        [Test]
        public void Failed_pending_delete_keeps_exported_reward_until_recovery_then_publishes_once()
        {
            var codec = Codec(); var store = new Store(codec) { FailNextDelete = true };
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap()));
            var plan = Bridge.EditorP1Plan.Build(session.View, Command(BridgeCore.LocalP1Action.ClaimQuest));
            Assert.IsTrue(session.TryStart(plan.Endpoint, plan.Payload));
            Assert.IsTrue(session.TryDispatch(out var dispatch));
            Assert.IsTrue(session.AcceptTerminal(dispatch, Receipt(plan.Endpoint, dispatch.Command.RequestId)));
            var outbox = new Bridge.EditorReceiptOutbox();
            outbox.RecordAction(new BridgeCore.LocalActionReceipt { RequestId = dispatch.Command.RequestId,
                Endpoint = plan.Endpoint, Revision = 12, Committed = true });
            outbox.RecordReward(new BridgeCore.RewardReceipt { RequestId = dispatch.Command.RequestId,
                Endpoint = plan.Endpoint, Revision = 12, Entries = new[] {
                    new BridgeCore.RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 5 } } });
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(session.IsSynchronized);
            Assert.IsTrue(session.StorageBlocked); Assert.IsFalse(session.CanStart);
            LocalTransportFrame Export() => JsonSerializer.Deserialize<LocalTransportFrame>(outbox.Export(
                new BridgeCore.LocalTransportFrame { HasSnapshot = true, Snapshot = Bridge.EditorSnapshotMapper.Map(session.View),
                    CanStart = session.CanStart, Pending = session.HasPending, StorageBlocked = session.StorageBlocked }),
                new JsonSerializerOptions { IncludeFields = true });
            var state = new GameState();
            var blocked = Export();
            Assert.IsNull(blocked.Rewards); Assert.IsNull(blocked.ActionReceipt);
            Assert.IsTrue(state.Apply(blocked)); Assert.IsNull(state.TakeReward());
            Assert.IsNotNull(store.Saved);

            // A verified rebind resets the storage fence and reconciles the
            // known terminal receipt without dispatching another command.
            session.InstallVerifiedBinding(Uid, 2, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12, 2)));
            Assert.IsTrue(session.CanStart); Assert.IsFalse(session.HasPending);
            var recovered = Export();
            Assert.IsNotNull(recovered.Rewards); Assert.IsNotNull(recovered.ActionReceipt);
            Assert.IsTrue(state.Apply(recovered)); Assert.AreEqual(5, state.TakeReward().Entries.Single().Amount);
            Assert.AreEqual(1000, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            var again = Export(); Assert.IsNull(again.Rewards); Assert.IsNull(again.ActionReceipt);
            Assert.IsTrue(state.Apply(again)); Assert.IsNull(state.TakeReward());
            Assert.AreEqual(1, store.Writes); Assert.AreEqual(1, store.Deletes);
        }
    }
}
