extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dravio.Core.Network;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeState = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    public sealed class LocalGameStateTests
    {
        const string Uid = "00000000-0000-4000-8000-000000000001";
        const string Time0 = "2026-12-11T00:00:00.123Z", Time1 = "2026-12-11T00:00:01.456Z";
        static JsonSerializerOptions Fields => new JsonSerializerOptions { IncludeFields = true };
        static Wire.SliceCodec Codec()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json");
                if (File.Exists(p)) return new Wire.SliceCodec(File.ReadAllBytes(p));
            }
            throw new InvalidOperationException("Generated contract missing");
        }
        static byte[] Raw(object o) => JsonSerializer.SerializeToUtf8Bytes(o);
        static string[] Steps(int n) => Enumerable.Range(1, n).Select(i => "TUT_" + i.ToString("D3")).ToArray();
        static object Wallet(long food) => new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
            .Select(r => new { resource_id = r, amount = r == "food" ? food : 9007199254740000L, reserved = r == "food" ? 20L : 0L }).ToArray();
        static object Building(string id, string def, int x, int y, long buffer, string resource) =>
            new { building_id = id, def_id = def, level = 1, x, y, rotation = 90, buffer_amount = buffer, buffer_resource = resource };
        static object Dragon(int level, int satiety) => new { dragon_id = "server-d", species_id = "DRG_001", level, age = "baby",
            satiety_milli = satiety, energy_milli = 87654, health_milli = 98765, activity = "idle", equipped_skill_ids = new[] { "SKL_001" } };
        static object Tutorial() => new { leader = new { template = "m", name = "Moc Long" }, intro_started_at = Time0,
            starter_egg_id = "server-e", starter_hatch_job_id = "server-j", starter_dragon_id = "server-d", starter_farm_id = "server-f" };

        static Wire.ReadCheckpoint Bootstrap(Wire.SliceCodec codec, long revision = 9, string uid = Uid, long epoch = 1)
        {
            // Schema-valid synthetic fixture for mapping, not a backend run.
            var snapshot = new
            {
                revision, as_of = Time0, hq_level = 1, tutorial_completed = Steps(9), wallet = Wallet(700),
                buildings = new[] { Building("server-hq", "BLD_001", -6, 0, 0, null),
                    Building("server-unknown", "BLD_002", 0, 0, 0, null), Building("server-f", "BLD_004", -6, 6, 200, "food") },
                active_dragons = new[] { Dragon(1, 80234) }, owned_count = 1, preserved_count = 0,
                eggs = new[] { new { egg_id = "server-e", species_id = "DRG_001" } },
                jobs = new[] { new { job_id = "server-j", kind = "hatch", state = "ready", target_id = "server-e", end_at = Time0 } },
                quests = new[] { new { quest_id = "QST_001", period_id = "once", progress = 1, claimable = true, claimed = false } },
                tutorial_state = Tutorial()
            };
            return Wire.ReadCheckpoint.Accept(codec, uid, "session.bootstrap", Raw(new {
                status = "ready", server_time = Time0, session_epoch = epoch, config_version = 1, revision, snapshot
            }), epoch, 1);
        }

        static byte[] Delta(long revision = 10, long from = 9)
        {
            var change = new
            {
                revision, as_of = Time1, hq_level = 1, tutorial_completed = Steps(10), wallet = Wallet(650),
                owned_count = 1, preserved_count = 0,
                buildings_upsert = new[] { Building("server-f", "BLD_004", -6, 6, 0, "food") },
                buildings_removed = new[] { "server-unknown" },
                dragons_upsert = new[] { Dragon(2, 90001) }, dragons_removed = Array.Empty<string>(),
                eggs_upsert = Array.Empty<object>(), eggs_removed = new[] { "server-e" },
                jobs_upsert = Array.Empty<object>(), jobs_removed = new[] { "server-j" },
                quests_upsert = new[] { new { quest_id = "QST_001", period_id = "next", progress = 2, claimable = false, claimed = true } },
                quests_removed = new[] { new { quest_id = "QST_001", period_id = "once" } },
                tutorial_state = Tutorial()
            };
            return Raw(new { status = "delta", server_time = Time1, session_epoch = 1, config_version = 1,
                revision, from_revision = from, changes = new[] { change } });
        }

        static LocalTransportFrame Frame(Wire.ReadCheckpoint checkpoint, bool canStart = true, bool pending = false)
        {
            // Test the exact field-only serialization boundary used by Unity.
            var mapped = Bridge.EditorSnapshotMapper.Map(Wire.TutorialReadView.From(checkpoint));
            string json = Bridge.EditorSnapshotMapper.Serialize(new BridgeState.LocalTransportFrame
            {
                HasSnapshot = true, Snapshot = mapped, CanStart = canStart, Pending = pending, Status = "test"
            });
            return JsonSerializer.Deserialize<LocalTransportFrame>(json, Fields);
        }

        [Test]
        public void Snapshot_preserves_wire_values_without_fake_defaults_or_mutable_aliases()
        {
            var state = new GameState();
            var frame = Frame(Bootstrap(Codec()));
            Assert.IsTrue(state.Apply(frame));
            var s = state.Snapshot;
            Assert.AreEqual(Uid, s.Uid);
            Assert.AreEqual(9, s.Revision);
            Assert.AreEqual(DateTimeOffset.Parse(Time0).ToUnixTimeMilliseconds(), s.AsOfMilliseconds);
            Assert.AreEqual(9007199254740000L, s.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.AreEqual(20, s.Wallet.Single(w => w.Id == "food").Reserved);
            Assert.AreEqual("BLD_002", s.Buildings.Single(b => b.Id == "server-unknown").DefinitionId);
            Assert.AreEqual(-6, s.Buildings.Single(b => b.Id == "server-f").X);
            Assert.AreEqual(6, s.Buildings.Single(b => b.Id == "server-f").Y);
            Assert.AreEqual(90, s.Buildings[0].Rotation);
            Assert.IsNull(s.Buildings[0].BufferResource);
            Assert.AreEqual(80234, s.ActiveDragons[0].SatietyMilli);
            Assert.AreEqual("SKL_001", s.ActiveDragons[0].EquippedSkillIds[0]);
            Assert.IsTrue(s.Jobs[0].HasEndAt);
            Assert.AreEqual("server-f", s.TutorialState.StarterFarmId);
            Assert.AreEqual("Moc Long", s.TutorialState.LeaderName);
            Assert.IsTrue(state.Allows("tutorial.feed"));
            Assert.IsFalse(state.Allows("building.collect"));
            frame.Snapshot.Wallet[0].Amount = 0;
            s.ActiveDragons[0].EquippedSkillIds[0] = "changed";
            Assert.AreEqual(9007199254740000L, state.Snapshot.Wallet[0].Amount);
            Assert.AreEqual("SKL_001", state.Snapshot.ActiveDragons[0].EquippedSkillIds[0]);
        }

        [Test]
        public void Delta_replaces_absolute_checkpoint_and_removals_not_receipt_arithmetic()
        {
            var codec = Codec();
            var before = Bootstrap(codec);
            var state = new GameState();
            Assert.IsTrue(state.Apply(Frame(before)));
            var delta = Wire.ReadCheckpoint.Accept(codec, Uid, "session.delta", Delta(), 1, 1, before);
            var frame = Frame(delta);
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(state.Apply(frame), "same materialized snapshot is idempotent");
            var s = state.Snapshot;
            Assert.AreEqual(650, s.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual(20, s.Wallet.Single(w => w.Id == "food").Reserved);
            Assert.AreEqual(2, s.ActiveDragons[0].Level);
            Assert.AreEqual(90001, s.ActiveDragons[0].SatietyMilli);
            Assert.AreEqual(2, s.Buildings.Length);
            Assert.AreEqual(0, s.Buildings.Single(b => b.Id == "server-f").BufferAmount);
            Assert.IsEmpty(s.Eggs);
            Assert.IsEmpty(s.Jobs);
            Assert.AreEqual("next", s.Quests.Single().PeriodId);
            Assert.IsTrue(s.Quests.Single().Claimed);
            Assert.AreEqual(10, state.StepCount);
            Assert.AreEqual("tutorial.complete", state.NextEndpoint);
            Assert.Throws<FormatException>(() => Wire.ReadCheckpoint.Accept(codec, Uid, "session.delta", Delta(11), 1, 1, before));
            Assert.IsFalse(state.Apply(Frame(before)));
            Assert.IsFalse(state.CanWrite);
            Assert.AreEqual(10, state.Snapshot.Revision);
        }

        [Test]
        public void Missing_or_invalid_frame_keeps_read_only_and_never_grants_writes()
        {
            var state = new GameState();
            var codec = Codec();
            Assert.IsFalse(state.CanWrite);
            Assert.IsFalse(state.Apply(new LocalTransportFrame { CanStart = true }));
            Assert.IsTrue(state.Apply(Frame(Bootstrap(codec))));
            var wrong = Frame(Bootstrap(codec, uid: "00000000-0000-4000-8000-000000000002"));
            Assert.IsFalse(state.Apply(wrong));
            Assert.IsFalse(state.CanWrite);
            Assert.AreEqual(Uid, state.Snapshot.Uid);
            var pending = Frame(Bootstrap(codec), false, true);
            Assert.IsTrue(state.Apply(pending));
            Assert.IsTrue(state.Pending);
            Assert.IsFalse(state.Allows("tutorial.feed"));
            Assert.IsFalse(state.Apply(Frame(Bootstrap(codec), true, true)));
            var challenge = new LocalTransportFrame { TakeoverRequired = true, Status = "takeover_required" };
            Assert.IsTrue(state.Apply(challenge));
            Assert.IsTrue(state.TakeoverRequired);
            Assert.IsFalse(state.CanWrite);
            var invalid = Frame(Bootstrap(codec));
            invalid.Snapshot.Wallet[0].Reserved = long.MaxValue;
            Assert.IsFalse(state.Apply(invalid));
            Assert.AreEqual(700, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
        }

        [Test]
        public void Rebound_checkpoint_fences_old_epoch_and_syncing_or_pending_never_authorizes()
        {
            var codec = Codec();
            var state = new GameState();
            Assert.IsTrue(state.Apply(Frame(Bootstrap(codec))));
            Assert.IsTrue(state.Apply(Frame(Bootstrap(codec, epoch: 2))));
            Assert.AreEqual(2, state.Snapshot.Epoch);
            Assert.IsFalse(state.Apply(Frame(Bootstrap(codec, epoch: 1))));
            Assert.IsFalse(state.CanWrite);
            Assert.AreEqual(2, state.Snapshot.Epoch);
            var syncing = Frame(Bootstrap(codec, epoch: 2));
            syncing.Snapshot.ServerReady = false;
            Assert.IsFalse(state.Apply(syncing));
            syncing.CanStart = false;
            Assert.IsTrue(state.Apply(syncing));
            Assert.IsFalse(state.CanWrite);
            var recovery = Frame(Bootstrap(codec, epoch: 2));
            recovery.CanRecoverTakeover = true;
            Assert.IsFalse(state.Apply(recovery));
            Assert.IsFalse(state.CanWrite);
        }

        [Test]
        public void Typed_connection_failure_preserves_pending_and_checkpoint_without_parsing_status()
        {
            var state = new GameState();
            var checkpoint = Bootstrap(Codec());
            Assert.IsTrue(state.Apply(Frame(checkpoint)));
            var failed = Frame(checkpoint, false, true);
            failed.ConnectionReason = LocalConnectionReason.FixtureDenied;
            failed.Status = "untrusted text: token=secret; expired; session ready";
            Assert.IsTrue(state.Apply(failed));
            Assert.IsFalse(state.CanWrite);
            Assert.IsTrue(state.Pending);
            Assert.AreEqual(700, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
            Assert.AreEqual("ui.local_connection.FixtureDenied",
                Dravio.Domain.Presenters.LocalConnectionPresenter.MessageKey(state, false));
            Assert.IsNull(state.TakeReward());

            // A new typed notice cannot grant permission or clear pending.
            state.BlockWrites("another untrusted message", LocalConnectionReason.Timeout);
            Assert.IsTrue(state.Pending);
            Assert.AreEqual(LocalConnectionReason.Timeout, state.ConnectionReason);
            Assert.IsTrue(state.Apply(Frame(checkpoint)));
            Assert.AreEqual(LocalConnectionReason.None, state.ConnectionReason);
            Assert.IsTrue(state.CanWrite);
        }

        [Test]
        public void Malformed_or_writable_failure_frame_cannot_clear_pending_or_unlock_state()
        {
            var state = new GameState();
            var checkpoint = Bootstrap(Codec());
            Assert.IsTrue(state.Apply(Frame(checkpoint, false, true)));
            var malformed = Frame(checkpoint);
            malformed.ConnectionReason = (LocalConnectionReason)999;
            Assert.IsFalse(state.Apply(malformed));
            Assert.IsTrue(state.Pending);
            Assert.IsFalse(state.CanWrite);
            Assert.AreEqual(LocalConnectionReason.InvalidResponse, state.ConnectionReason);
            malformed.ConnectionReason = LocalConnectionReason.NetworkFailure;
            Assert.IsFalse(state.Apply(malformed));
            Assert.IsTrue(state.Pending);
            Assert.AreEqual(700, state.Snapshot.Wallet.Single(w => w.Id == "food").Amount);
        }

        [Test]
        public void Connection_notice_priority_keeps_storage_and_explicit_takeover_visible()
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame {
                Pending = true, StorageBlocked = true, TakeoverRequired = true,
                ConnectionReason = LocalConnectionReason.Timeout
            }));
            Assert.AreEqual("ui.local_connection.StorageUnavailable",
                Dravio.Domain.Presenters.LocalConnectionPresenter.MessageKey(state, true));
            Assert.IsTrue(state.Apply(new LocalTransportFrame {
                Pending = true, TakeoverRequired = true, ConnectionReason = LocalConnectionReason.Timeout
            }));
            Assert.AreEqual("ui.local_connection.SessionReplaced",
                Dravio.Domain.Presenters.LocalConnectionPresenter.MessageKey(state, false));
            Assert.IsTrue(state.Pending);
            Assert.IsFalse(state.CanWrite);
        }

        [Test]
        public void Fake_server_only_exposes_demo_transport()
        {
            var demo = new Dravio.Domain.Fixtures.FakeServer(
                Dravio.Domain.Fixtures.FakeIsland.CreateNew(0), Dravio.Domain.State.P1Rules.Default);
            Dravio.Domain.Fixtures.ICommandTransport transport = demo;
            Assert.IsInstanceOf<Dravio.Domain.Fixtures.IDemoCommandTransport>(transport);
            Assert.IsFalse(transport is Dravio.Domain.Fixtures.IAuthoritativeCommandTransport);
            transport.Dispose();
        }

        [TestCase(null, null, EditorLaunchMode.Blocked)]
        [TestCase("local", null, EditorLaunchMode.Blocked)]
        [TestCase("demo", null, EditorLaunchMode.Demo)]
        [TestCase("demo", "", EditorLaunchMode.Blocked)]
        [TestCase("demo", "/tmp/editor-connection.json", EditorLaunchMode.Blocked)]
        [TestCase(null, "/tmp/editor-connection.json", EditorLaunchMode.Local)]
        [TestCase("local", "/missing/editor-connection.json", EditorLaunchMode.Local)]
        [TestCase("local", " ", EditorLaunchMode.Blocked)]
        [TestCase("unknown", "/tmp/editor-connection.json", EditorLaunchMode.Blocked)]
        public void Demo_requires_explicit_selection_and_no_descriptor(string mode, string path, EditorLaunchMode expected)
        {
            Assert.AreEqual(expected, EditorLaunchPolicy.Select(mode, path));
        }

        [Test]
        public void Missing_local_descriptor_cannot_select_demo()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "editor-connection.json");
            Assert.AreEqual(EditorLaunchMode.Local, EditorLaunchPolicy.Select("local", path));
            Assert.Catch<IOException>(() => Bridge.EditorConnection.Load(path, TestContext.CurrentContext.TestDirectory));
            Assert.AreEqual(EditorLaunchMode.Local, EditorLaunchPolicy.Select("local", path));
            Assert.IsFalse(new GameState().CanWrite);
        }
    }
}
