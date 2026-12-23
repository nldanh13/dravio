extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeCore = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    public sealed partial class LocalP1BridgeTests
    {
        const string Uid = "00000000-0000-4000-8000-000000000051";
        const string Time0 = "2026-12-11T00:00:00.000Z";
        static byte[] Raw(object value) => JsonSerializer.SerializeToUtf8Bytes(value);
        static Wire.SliceCodec Codec(bool local = true, bool bulk = false, bool hatch = false)
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json");
                if (File.Exists(p)) return new Wire.SliceCodec(File.ReadAllBytes(p), allowLocalP1: local,
                    allowCollectAll: bulk, allowHatch: hatch);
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
            var c = BridgeCore.LocalP1Command.At(Bridge.EditorSnapshotMapper.Map(View()), action,
                action == BridgeCore.LocalP1Action.CollectAll ? null : "actual-farm");
            if (action == BridgeCore.LocalP1Action.CreateBuilding) { c.DefinitionId = "BLD_005"; c.X = -12; c.Y = -8; c.Rotation = 90; }
            if (action == BridgeCore.LocalP1Action.ClaimQuest) { c.TargetId = "QST_021"; c.PeriodId = "once"; }
            if (action == BridgeCore.LocalP1Action.FeedDragon) { c.TargetId = "actual-dragon"; c.FoodQuantity = 17; }
            return c;
        }

        [Test]
        public void Named_actions_build_exact_schema_payloads_from_the_checkpoint()
        {
            var codec = Codec(bulk: true, hatch: true); var view = View();
            foreach (BridgeCore.LocalP1Action action in Enum.GetValues(typeof(BridgeCore.LocalP1Action)))
            {
                var command = Command(action);
                if (command.IsHatch)
                {
                    AssertHatchPlan(codec, action);
                    continue;
                }
                var plan = Bridge.EditorP1Plan.Build(view, command);
                Assert.AreEqual(command.Endpoint, plan.Endpoint);
                codec.ValidatePayload(plan.Endpoint, plan.Payload);
                var payload = Wire.SliceCodec.Raw(plan.Payload);
                if (action == BridgeCore.LocalP1Action.CollectAll)
                {
                    Assert.AreEqual("building.collect_all", plan.Endpoint);
                    Assert.AreEqual("UI_island_harvest_all", command.ActionId);
                    Assert.AreEqual("{}", payload.GetRawText());
                }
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
                if (action == BridgeCore.LocalP1Action.FeedDragon)
                { Assert.AreEqual("actual-dragon", payload.GetProperty("dragon_id").GetString()); Assert.AreEqual(17, payload.GetProperty("food_qty").GetInt64()); }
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
                "building.collect" or "building.collect_all" => new { entries = new[] { new { building_id = "actual-farm", resource_id = "food", collected = 7 } },
                    wallet_delta = new[] { new { resource_id = "food", amount = 7 } } },
                "quest.claim" => new { claim_key = "quest-QST_021-once", grants = new { resources = new[] { new { resource_id = "gold", amount = 5 } },
                    items = Array.Empty<object>(), gear_instance_ids = Array.Empty<string>(), entitlement_ids = Array.Empty<string>() } },
                "dragon.feed" => new { dragon_id = "actual-dragon", consumed_food = 17, satiety_before_milli = 90000, satiety_after_milli = 91000, xp_granted = 17 },
                _ => throw new ArgumentException()
            };
            return Raw(new { request_id = requestId, server_time = Time0, revision = 12, status = "committed", result,
                ledger_ids = endpoint == "building.collect_all" ? new[] { "line-farm" } : Array.Empty<string>() });
        }

        [Test]
        public void Harvest_projection_carries_the_actual_source_across_transport_copies()
        {
            var raw = Wire.SliceCodec.Raw(Receipt("building.collect", Guid.NewGuid().ToString("D")));
            var entries = Bridge.EditorActionReceipt.Collected(raw.GetProperty("result"));
            var reward = new BridgeCore.RewardReceipt { Entries = entries }.Copy();
            entries.Single().BuildingId = "different";
            var frame = new BridgeCore.LocalTransportFrame { Rewards = reward };
            var exported = Bridge.EditorSnapshotMapper.Serialize(frame);
            var imported = JsonSerializer.Deserialize<LocalTransportFrame>(exported, new JsonSerializerOptions { IncludeFields = true });
            var entry = imported.Rewards.Copy().Entries.Single();
            Assert.AreEqual(("actual-farm", "food", 7L), (entry.BuildingId, entry.Id, entry.Amount));
            var empty = Wire.SliceCodec.Raw(Raw(new { entries = Array.Empty<object>() }));
            Assert.IsEmpty(Bridge.EditorActionReceipt.Collected(empty));
        }

        const string Bulk = "building.collect_all";

        [Test]
        public void Bulk_harvest_requires_an_explicit_descriptor_and_exact_empty_request()
        {
            var data = JsonNode.Parse(Raw(new { scope = "disposable_editor_only", api_base = "http://127.0.0.1:35000",
                auth_base = "http://127.0.0.1:54321/auth/v1", auth_public_key = "sb_publishable_fixture",
                email = "tutorial-" + Uid + "@example.invalid", password = "fixture-only", approved_name = "Moc Long",
                protocol_version = 1, config_version = 1 }));
            Assert.IsFalse(Bridge.EditorConnection.Parse(Raw(data)).SupportsCollectAll);
            data["collect_all"] = true;
            Assert.IsTrue(Bridge.EditorConnection.Parse(Raw(data)).SupportsCollectAll);
            data["pve_engine"] = "ENGINE_V1";
            Assert.IsTrue(Bridge.EditorConnection.Parse(Raw(data)).SupportsCollectAll);
            foreach (var value in new[] { "false", "null", "1", "\"true\"" })
            {
                data["collect_all"] = JsonNode.Parse(value);
                Assert.Throws<FormatException>(() => Bridge.EditorConnection.Parse(Raw(data)));
            }
            Assert.IsFalse(Wire.SliceCodec.Enabled(Bulk));
            Assert.Throws<ArgumentException>(() => Codec(false, true));
            Assert.Throws<FormatException>(() => Codec().ValidatePayload(Bulk, Raw(new { })));
            var codec = Codec(bulk: true);
            codec.ValidatePayload(Bulk, Raw(new { }));
            Assert.Throws<FormatException>(() => codec.ValidatePayload(Bulk, Raw(new { building_id = "actual-farm" })));
            Assert.Throws<FormatException>(() => codec.ValidatePayload(Bulk, Raw(new { expected_revision = 11 })));
            Assert.Throws<FormatException>(() => codec.Request(Bulk, Raw(new { request_id = Uid,
                session_epoch = 1, config_version = 1, payload = new { } })));
            var command = Command(BridgeCore.LocalP1Action.CollectAll);
            command.TargetId = "actual-farm";
            Assert.Throws<InvalidOperationException>(() => Bridge.EditorP1Plan.Build(View(), command));
        }

        [Test]
        public void Old_fixture_cannot_send_or_restore_bulk_pending_and_tutorial_cannot_start_it()
        {
            var codec = Codec(bulk: true);
            var store = new Store(codec);
            var client = new Wire.TutorialClientSession(codec, store);
            client.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(client.AcceptRead(client.BeginRead("test", true), Bootstrap(steps: 10)));
            Assert.IsFalse(client.TryStart(Bulk, Raw(new { })));
            Assert.IsTrue(client.AcceptRead(client.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(client.TryStart(Bulk, Raw(new { })));
            var old = new Wire.TutorialClientSession(Codec(), store);
            old.InstallVerifiedBinding(Uid, 2, 1);
            Assert.IsTrue(old.AcceptRead(old.BeginRead("test", true), Bootstrap(12, 2)));
            Assert.IsTrue(old.StorageBlocked);
            Assert.IsFalse(old.TryDispatch(out _));
            Assert.IsFalse(old.TryStart(Bulk, Raw(new { })));
            Assert.AreEqual(12, store.Saved.ExpectedRevision);
            Assert.AreEqual(0, store.Deletes);
        }

        [Test]
        public void Bulk_receipts_group_wallet_resources_but_keep_distinct_building_rewards()
        {
            var codec = Codec(bulk: true);
            var store = new Store(codec);
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            byte[] TwoFarms(long revision)
            {
                var read = JsonNode.Parse(Bootstrap(revision));
                var buildings = read["snapshot"]["buildings"].AsArray();
                var second = buildings[1].DeepClone();
                second["building_id"] = "second-farm";
                second["x"] = 6;
                buildings.Add(second);
                return Raw(read);
            }
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), TwoFarms(11)));
            Assert.IsTrue(session.TryStart(Bulk, Raw(new { })));
            Assert.IsTrue(session.TryDispatch(out var ticket));
            var id = ticket.Command.RequestId;
            var raw = Raw(new { request_id = id, server_time = Time0, revision = 12, status = "committed",
                result = new { entries = new[] {
                    new { building_id = "actual-farm", resource_id = "food", collected = 17 },
                    new { building_id = "second-farm", resource_id = "food", collected = 8 } },
                    wallet_delta = new[] { new { resource_id = "food", amount = 25 } } },
                ledger_ids = new[] { "line-1", "line-2" } });
            var receipt = codec.Response(Bulk, raw);
            Assert.IsTrue(session.AcceptTerminal(ticket, raw));
            var action = Bridge.EditorActionReceipt.Project(session.View, Bulk, receipt, ticket.Command.CopyPayload());
            var grants = Bridge.EditorActionReceipt.Collected(receipt.GetProperty("result"));
            var outbox = new Bridge.EditorReceiptOutbox();
            outbox.RecordAction(action);
            outbox.RecordReward(new BridgeCore.RewardReceipt { RequestId = id, Endpoint = Bulk, Revision = 12, Entries = grants }, action);
            LocalTransportFrame Export() => JsonSerializer.Deserialize<LocalTransportFrame>(outbox.Export(new BridgeCore.LocalTransportFrame {
                CanStart = session.CanStart, SupportsCollectAll = true, HasSnapshot = true, Pending = session.HasPending,
                Snapshot = Bridge.EditorSnapshotMapper.Map(session.View)
            }), new JsonSerializerOptions { IncludeFields = true });
            Assert.IsNull(Export().Rewards);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), TwoFarms(12)));
            var frame = Export();
            Assert.AreEqual(id, frame.ActionReceipt.RequestId);
            Assert.AreEqual(id, frame.Rewards.RequestId);
            var game = new GameState();
            Assert.IsTrue(game.Apply(frame));
            var rewards = game.TakeReward();
            CollectionAssert.AreEqual(new[] { "actual-farm", "second-farm" }, rewards.Entries.Select(e => e.BuildingId));
            CollectionAssert.AreEqual(new long[] { 17, 8 }, rewards.Entries.Select(e => e.Amount));
            Assert.AreEqual(1000, game.Snapshot.Wallet.Single(w => w.Id == "food").Amount,
                "Only the read supplies the wallet, the reward grid must never credit it locally");
            Assert.IsNull(Export().Rewards);
            Assert.IsTrue(game.Apply(frame));
            Assert.IsNull(game.TakeReward());
        }

        [Test]
        public void Invalid_bulk_receipts_do_not_clear_pending_or_skip_recovery()
        {
            var codec = Codec(bulk: true);
            var store = new Store(codec);
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap()));
            Assert.IsTrue(session.TryStart(Bulk, Raw(new { })));
            Assert.IsTrue(session.TryDispatch(out var ticket));
            var good = Receipt(Bulk, ticket.Command.RequestId);
            foreach (var corrupt in new Action<JsonNode>[] {
                j => j["result"]["entries"][0]["building_id"] = "unknown",
                j => j["result"]["entries"][0]["building_id"] = "actual-hq",
                j => j["result"]["entries"][0]["collected"] = 0,
                j => j["result"]["wallet_delta"][0]["amount"] = 8,
                j => j["result"]["wallet_delta"][0]["resource_id"] = "gold",
                j => j["result"]["wallet_delta"].AsArray().Clear(),
                j => j["result"]["wallet_delta"].AsArray().Add(j["result"]["wallet_delta"][0].DeepClone()),
                j => j["ledger_ids"].AsArray().Clear(),
                j => j["revision"] = 11,
                j => {
                    j["result"]["entries"].AsArray().Add(j["result"]["entries"][0].DeepClone());
                    j["result"]["wallet_delta"][0]["amount"] = 14;
                    j["ledger_ids"].AsArray().Add("line-two");
                }
            })
            {
                var bad = JsonNode.Parse(good);
                corrupt(bad);
                Assert.Throws<FormatException>(() => session.AcceptTerminal(ticket, Raw(bad)));
                Assert.IsTrue(session.HasPending);
                Assert.IsFalse(session.CanStart);
            }
            Assert.IsTrue(session.TransportUnknown(ticket));
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(session.TryDispatch(out var retry));
            Assert.IsTrue(session.AcceptTerminal(retry, Raw(new { request_id = retry.Command.RequestId,
                server_time = Time0, revision = 12, status = "rejected", error_code = "VERSION_MISMATCH", error_params = new { } })));
            Assert.IsTrue(session.HasPending);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(session.CanStart);
            Assert.AreEqual(1, store.Deletes);
        }

        [TestCase(BridgeCore.LocalP1Action.CreateBuilding, "new-server-building", "BLD_005")]
        [TestCase(BridgeCore.LocalP1Action.UpgradeBuilding, "actual-farm", "")]
        public void Build_event_uses_receipt_times_and_checked_selection(BridgeCore.LocalP1Action kind, string id, string definition)
        {
            var view = View();
            var plan = Bridge.EditorP1Plan.Build(view, Command(kind));
            var doc = JsonNode.Parse(Receipt(plan.Endpoint, Guid.NewGuid().ToString("D")));
            doc["result"]["job"]["ready_at"] = "2026-12-11T00:01:00.000Z";
            BridgeCore.LocalActionReceipt Project() => Bridge.EditorActionReceipt.Project(view, plan.Endpoint,
                Wire.SliceCodec.Raw(Raw(doc)), plan.Payload, 1);
            var projected = Project();
            var copy = projected.Copy();
            projected.Build.JobId = "changed";
            Assert.AreEqual(("job-51", id, definition), (copy.Build.JobId, copy.Build.BuildingId, copy.Build.CreatedDefinition));
            Assert.AreEqual(60000L, copy.Build.DueAt - copy.Build.ConfirmedAt);
            doc["result"]["job"]["config_version"] = 2;
            Assert.IsNull(Project().Build);
            doc["result"]["job"]["config_version"] = 1;
            doc["result"]["job"]["ready_at"] = Time0;
            Assert.IsNull(Project().Build);
        }

        [TestCase(BridgeCore.LocalP1Action.CollectAll)]
        [TestCase(BridgeCore.LocalP1Action.CollectBuilding)]
        [TestCase(BridgeCore.LocalP1Action.CreateBuilding)]
        [TestCase(BridgeCore.LocalP1Action.UpgradeBuilding)]
        [TestCase(BridgeCore.LocalP1Action.ClaimQuest)]
        [TestCase(BridgeCore.LocalP1Action.FeedDragon)]
        public void Lost_receipt_restart_and_explicit_takeover_retry_preserve_one_command(BridgeCore.LocalP1Action action)
        {
            var codec = Codec(bulk: action == BridgeCore.LocalP1Action.CollectAll); var store = new Store(codec);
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

        [TestCase(BridgeCore.LocalP1Action.CreateBuilding)]
        [TestCase(BridgeCore.LocalP1Action.FeedDragon)]
        public void Default_and_battle_scopes_reject_local_P1_even_when_pending_exists(BridgeCore.LocalP1Action action)
        {
            var codec = Codec(); var normal = Codec(false);
            foreach (var endpoint in new[] { "building.create", "building.upgrade", "quest.claim", "dragon.feed" })
            {
                Assert.IsFalse(Wire.SliceCodec.Enabled(endpoint));
                Assert.Throws<FormatException>(() => normal.ValidatePayload(endpoint, Raw(new { })));
            }
            Assert.Throws<FormatException>(() => codec.ValidatePayload("battle.resolve", Raw(new { })));
            var store = new Store(codec);
            var gate = new BridgeCore.SessionBarrier(store, allowLocalP1: true);
            var binding = gate.InstallVerifiedBinding(Uid, 1);
            Assert.IsTrue(gate.AcceptRead(binding, 1, 11, true));
            var plan = Bridge.EditorP1Plan.Build(View(), Command(action));
            Assert.IsTrue(gate.TryStart(plan.Endpoint, plan.Payload));
            foreach (bool battle in new[] { false, true })
            {
                var other = new BridgeCore.SessionBarrier(store, allowBattle: battle);
                var stamp = other.InstallVerifiedBinding(Uid, 1);
                Assert.IsTrue(other.StorageBlocked);
                Assert.IsTrue(other.AcceptRead(stamp, 1, 11, true));
                Assert.IsFalse(other.TryDispatch(out _)); Assert.IsFalse(other.TryStart(plan.Endpoint, plan.Payload));
            }
            // Editor bridge decision 2026-12-15: battle and P1 share ONE gate.
            // The sealed P1 command is recovered and still blocks any new battle.
            var shared = new BridgeCore.SessionBarrier(store, allowBattle: true, allowLocalP1: true);
            var sharedStamp = shared.InstallVerifiedBinding(Uid, 1);
            Assert.IsFalse(shared.StorageBlocked);
            Assert.IsTrue(shared.HasPending); Assert.IsFalse(shared.HasBattlePending);
            Assert.IsTrue(shared.AcceptRead(sharedStamp, 1, 11, true));
            Assert.IsFalse(shared.CanStart);
            Assert.IsFalse(shared.TryStart("battle.resolve", Raw(new { stage_id = "PVE_001" })));
            Assert.IsFalse(shared.CanDispatchBattle);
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
            Assert.IsTrue(LocalBuildingQuote.TryGet(s, upgrade, out _), "Level 13 is a published release row");
            s.Buildings.Single(b => b.Id == "actual-farm").Level = 25;
            upgrade = LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, "actual-farm");
            Assert.IsFalse(LocalBuildingQuote.TryGet(s, upgrade, out _), "No extrapolation beyond level 25");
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
                ActionReceipt = new LocalActionReceipt { Uid = Uid, Epoch = 1, ConfigVersion = 1, RequestId = id, Endpoint = "quest.claim", Revision = s.Revision, Committed = true },
                Rewards = new RewardReceipt { RequestId = id, Endpoint = "quest.claim", Revision = s.Revision,
                    Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 25 } } } };
            Assert.IsTrue(state.Apply(frame)); Assert.IsNull(state.LastAction); Assert.IsNull(state.TakeReward());
            frame.Pending = false; frame.CanStart = true;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.LastAction.Committed); Assert.AreEqual(25, state.TakeReward().Entries.Single().Amount);
            Assert.AreEqual(1000, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsTrue(state.Apply(frame)); Assert.IsNull(state.TakeReward());
            frame.Rewards = null;
            frame.ActionReceipt = new LocalActionReceipt { Uid = Uid, Epoch = 1, ConfigVersion = 1, RequestId = "30000000-0000-4000-8000-000000000052",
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
            var action = new BridgeCore.LocalActionReceipt { Uid = Uid, Epoch = 1, ConfigVersion = 1, RequestId = dispatch.Command.RequestId,
                Endpoint = plan.Endpoint, Revision = 12, Committed = true };
            outbox.RecordAction(action);
            outbox.RecordReward(new BridgeCore.RewardReceipt { RequestId = dispatch.Command.RequestId,
                Endpoint = plan.Endpoint, Revision = 12, Entries = new[] {
                    new BridgeCore.RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 5 } } }, action);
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

        [Test]
        public void Feed_guards_use_verified_selection_and_available_food_without_a_full_satiety_block()
        {
            var s = Snapshot();
            var command = LocalP1Command.At(s, LocalP1Action.FeedDragon, "actual-dragon");
            command.FoodQuantity = 17;
            Assert.AreEqual(LocalP1Block.None, command.Check(s, true));
            s.ActiveDragons[0].SatietyMilli = 100000;
            Assert.AreEqual(LocalP1Block.None, command.Check(s, true), "manual feeding can grant XP when already full");
            foreach (Action<LocalP1Command> change in new Action<LocalP1Command>[] {
                c => c.Uid = "other", c => c.Epoch++, c => c.ConfigVersion++, c => c.Revision++, c => c.AsOfMilliseconds++ })
            {
                var stale = command.Copy(); change(stale);
                Assert.AreEqual(LocalP1Block.StaleCheckpoint, stale.Check(s, true));
            }
            var missing = command.Copy(); missing.TargetId = "not-owned";
            Assert.AreEqual(LocalP1Block.MissingTarget, missing.Check(s, true));
            foreach (long amount in new[] { 0L, -1L, SessionBarrier.MaxWireInteger + 1 })
            {
                var invalid = command.Copy(); invalid.FoodQuantity = amount;
                Assert.AreEqual(LocalP1Block.InvalidFoodQuantity, invalid.Check(s, true));
            }
            var food = s.Wallet.Single(w => w.Id == "food");
            food.Amount = 20; food.Reserved = 4;
            Assert.AreEqual(LocalP1Block.InsufficientFood, command.Check(s, true));
            food.Reserved = 3;
            Assert.AreEqual(LocalP1Block.None, command.Check(s, true));
            food.Reserved = 21;
            Assert.AreEqual(LocalP1Block.FoodUnavailable, command.Check(s, true));
            food.Reserved = 0; s.ActiveDragons[0].Activity = "work";
            Assert.AreEqual(LocalP1Block.DragonBusy, command.Check(s, true));
            Assert.AreEqual(LocalP1Block.NotReady, command.Check(s, false));
        }

        [TestCase("dragon_id", "other")]
        [TestCase("consumed_food", "0")]
        [TestCase("consumed_food", "18")]
        [TestCase("xp_granted", "34")]
        [TestCase("satiety_after_milli", "89999")]
        public void Invalid_feed_result_keeps_the_original_pending_command(string field, string value)
        {
            var codec = Codec(); var store = new Store(codec);
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap()));
            var plan = Bridge.EditorP1Plan.Build(session.View, Command(BridgeCore.LocalP1Action.FeedDragon));
            Assert.IsTrue(session.TryStart(plan.Endpoint, plan.Payload));
            Assert.IsTrue(session.TryDispatch(out var dispatch));
            var bad = JsonNode.Parse(Receipt(plan.Endpoint, dispatch.Command.RequestId));
            if (field == "dragon_id") bad["result"][field] = value;
            else bad["result"][field] = long.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
            var raw = System.Text.Encoding.UTF8.GetBytes(bad.ToJsonString());
            Assert.Throws<FormatException>(() => session.AcceptTerminal(dispatch, raw));
            Assert.IsTrue(session.TransportUnknown(dispatch));
            Assert.IsTrue(session.HasPending); Assert.IsFalse(session.CanStart);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(session.HasPending, "a newer read alone cannot resolve a corrupted receipt");
            Assert.AreEqual(dispatch.Command.RequestId, store.Saved.RequestId);
            CollectionAssert.AreEqual(plan.Payload, store.Saved.CopyPayload());
            Assert.AreEqual(0, store.Deletes);
        }

        [Test]
        public void Feed_receipt_survives_failed_delete_and_is_owned_copied_and_presented_once()
        {
            var codec = Codec(); var store = new Store(codec) { FailNextDelete = true };
            var session = new Wire.TutorialClientSession(codec, store);
            session.InstallVerifiedBinding(Uid, 1, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap()));
            var plan = Bridge.EditorP1Plan.Build(session.View, Command(BridgeCore.LocalP1Action.FeedDragon));
            Assert.IsTrue(session.TryStart(plan.Endpoint, plan.Payload)); Assert.IsTrue(session.TryDispatch(out var dispatch));
            var raw = Receipt(plan.Endpoint, dispatch.Command.RequestId);
            Assert.IsTrue(session.AcceptTerminal(dispatch, raw));
            var action = Bridge.EditorActionReceipt.Project(session.View, plan.Endpoint, Wire.SliceCodec.Raw(raw), plan.Payload);
            var outbox = new Bridge.EditorReceiptOutbox(); outbox.RecordAction(action);
            action.Feed.XpGranted = 999; // Producer alias cannot change the queued event.
            LocalTransportFrame Export(BridgeCore.SliceSnapshot snapshot, bool ready = true, bool storage = false) =>
                JsonSerializer.Deserialize<LocalTransportFrame>(outbox.Export(new BridgeCore.LocalTransportFrame {
                    HasSnapshot = true, Snapshot = snapshot, CanStart = ready, StorageBlocked = storage }),
                    new JsonSerializerOptions { IncludeFields = true });
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12)));
            Assert.IsTrue(session.StorageBlocked); Assert.IsFalse(session.CanStart);
            Assert.IsNull(Export(Bridge.EditorSnapshotMapper.Map(session.View), false, true).ActionReceipt);
            var wrongUid = Bridge.EditorSnapshotMapper.Map(session.View); wrongUid.Uid = "00000000-0000-4000-8000-000000000052";
            Assert.IsNull(Export(wrongUid).ActionReceipt);
            var wrongConfig = Bridge.EditorSnapshotMapper.Map(session.View); wrongConfig.ConfigVersion = 2;
            Assert.IsNull(Export(wrongConfig).ActionReceipt);
            session.InstallVerifiedBinding(Uid, 2, 1);
            Assert.IsTrue(session.AcceptRead(session.BeginRead("test", true), Bootstrap(12, 2)));
            Assert.IsTrue(session.CanStart); Assert.IsFalse(session.HasPending);
            var frame = Export(Bridge.EditorSnapshotMapper.Map(session.View));
            Assert.AreEqual(17, frame.ActionReceipt.Feed.ConsumedFood);
            Assert.AreEqual(17, frame.ActionReceipt.Feed.XpGranted);
            var state = new GameState(); Assert.IsTrue(state.Apply(frame));
            frame.ActionReceipt.Feed.XpGranted = 123;
            Assert.AreEqual(17, state.LastAction.Feed.XpGranted);
            var displayed = state.LastAction; displayed.Feed.XpGranted = 456;
            Assert.AreEqual(17, state.LastAction.Feed.XpGranted);
            Assert.AreEqual(1000, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(90000, state.Snapshot.ActiveDragons.Single().SatietyMilli);
            Assert.AreEqual(2, state.Snapshot.ActiveDragons.Single().Level, "event XP is never applied as current state");
            Assert.IsNull(Export(Bridge.EditorSnapshotMapper.Map(session.View)).ActionReceipt);
            outbox.RecordAction(Bridge.EditorActionReceipt.Project(session.View, plan.Endpoint, Wire.SliceCodec.Raw(raw), plan.Payload));
            Assert.IsNull(Export(Bridge.EditorSnapshotMapper.Map(session.View)).ActionReceipt, "replayed receipt is not another feeding event");
            Assert.AreEqual(1, store.Writes); Assert.AreEqual(1, store.Deletes);
        }

        [Test]
        public void Feed_receipt_frame_from_a_different_binding_is_not_presented()
        {
            var s = Snapshot(); var state = new GameState();
            var action = new LocalActionReceipt { Uid = Uid, Epoch = 1, ConfigVersion = 1,
                RequestId = "30000000-0000-4000-8000-000000000051", Endpoint = "dragon.feed", Revision = s.Revision, Committed = true,
                Feed = new LocalFeedResult { DragonId = "actual-dragon", ConsumedFood = 17, XpGranted = 17,
                    SatietyBeforeMilli = 90000, SatietyAfterMilli = 91000 } };
            foreach (Action<LocalActionReceipt> change in new Action<LocalActionReceipt>[] {
                a => a.Uid = "other", a => a.ConfigVersion++, a => a.Epoch++, a => a.Revision++,
                a => a.Feed = null, a => a.Feed.SatietyAfterMilli = 100001 })
            {
                var invalid = action.Copy(); change(invalid);
                Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true, ActionReceipt = invalid }));
                Assert.IsNull(state.LastAction);
            }
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true, ActionReceipt = action }));
            Assert.AreEqual(17, state.LastAction.Feed.XpGranted);
        }

        [Test]
        public void Feed_fault_probe_drops_only_one_committed_feed_and_clear_cancels_an_unconsumed_probe()
        {
            var probe = new Bridge.EditorFeedReceiptProbe();
            Assert.IsFalse(probe.Consume("dragon.feed", "committed"));
            foreach (var endpoint in new[] { "tutorial.feed", "dragon.feed" })
            {
                probe.Arm();
                Assert.IsFalse(probe.Consume("building.collect", "committed"));
                Assert.IsFalse(probe.Consume(endpoint, "rejected"));
                Assert.IsFalse(probe.Consume(endpoint, "pending"));
                Assert.IsTrue(probe.Armed);
                Assert.IsTrue(probe.Consume(endpoint, "committed"));
                Assert.IsFalse(probe.Armed);
                Assert.IsFalse(probe.Consume(endpoint, "committed"), "Exact retry must receive its terminal receipt.");
            }
            probe.Arm(); probe.Clear();
            Assert.IsFalse(probe.Consume("dragon.feed", "committed"), "A new binding cannot inherit a diagnostic probe.");
        }
    }
}
