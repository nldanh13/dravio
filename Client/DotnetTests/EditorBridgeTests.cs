extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using NUnit.Framework;
using Bridge = editorbridge::Dravio.LocalEditorBridge;
using Wire = editorbridge::Dravio.Integration.SliceWire;
using BridgeCore = editorbridge::Dravio.Core.Network;

namespace Dravio.Tests
{
    public class EditorBridgeTests
    {
        const string Descriptor = @"{""scope"":""disposable_editor_only"",""api_base"":""http://127.0.0.1:35000"",
""auth_base"":""http://127.0.0.1:54321/auth/v1"",""auth_public_key"":""sb_publishable_fixture"",
""email"":""tutorial-00000000-0000-4000-8000-000000000001@example.invalid"",
""password"":""synthetic-test-only"",""approved_name"":""Moc Long"",""protocol_version"":1,""config_version"":1}";
        static byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s);
        static string Repo()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                if (File.Exists(Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json")))
                    return d.FullName;
            throw new InvalidOperationException("Repository required");
        }
        static Wire.SliceCodec Codec() => new Wire.SliceCodec(File.ReadAllBytes(Path.Combine(Repo(),
            "GameData", "contracts", "vertical-slice-v1", "schema.json")));

        [Test]
        public void Descriptor_is_local_exact_and_public_key_only()
        {
            var d = Bridge.EditorConnection.Parse(Bytes(Descriptor));
            Assert.AreEqual("127.0.0.1", d.Api.Host);
            Assert.AreEqual("/auth/v1", d.Auth.AbsolutePath);
            Assert.AreEqual(1, d.Config);
            foreach (string bad in new[] {
                Descriptor.Replace("127.0.0.1:35000", "example.com:35000"),
                Descriptor.Replace("http://127.0.0.1:35000", "http://user@127.0.0.1:35000"),
                Descriptor.Replace("35000", "35000/path"),
                Descriptor.Replace("sb_publishable_fixture", "sb_secret_fixture"),
                Descriptor.Replace("disposable_editor_only", "production"),
                Descriptor.Replace("example.invalid", "example.com"),
                Descriptor.Replace("\"protocol_version\":1", "\"protocol_version\":2"),
                Descriptor.Replace("\"config_version\":1", "\"config_version\":1,\"config_version\":1"),
                Descriptor.Replace("\"config_version\":1", "\"config_version\":1,\"extra\":true")
            })
                Assert.Throws<FormatException>(() => Bridge.EditorConnection.Parse(Bytes(bad)));
        }

        [Test]
        public void Descriptor_in_repository_is_rejected_before_read()
        {
            string root = Repo();
            Assert.Throws<FormatException>(() => Bridge.EditorConnection.Load(
                Path.Combine(root, "Client", "Assets", "editor-connection.json"), root));
        }

        [Test]
        public void Linked_raw_codec_matches_existing_conformance_vectors()
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(Repo(), "Client", "Integration", "Conformance", "wire-vectors.json")));
            foreach (var v in doc.RootElement.GetProperty("raw").EnumerateArray())
            {
                var raw = v.TryGetProperty("raw", out var text) ? Bytes(text.GetString()) :
                    Convert.FromHexString(v.GetProperty("hex").GetString());
                string id = v.GetProperty("id").GetString();
                if (v.GetProperty("accept").GetBoolean())
                {
                    var result = Wire.SliceCodec.Raw(raw);
                    if (v.TryGetProperty("number", out var n)) Assert.AreEqual(n.GetInt64(), result.GetProperty("n").GetInt64(), id);
                }
                else Assert.Throws<FormatException>(() => Wire.SliceCodec.Raw(raw), id);
            }
        }

        [Test]
        public void Every_tutorial_step_uses_the_generated_schema_and_server_ids()
        {
            var codec = Codec();
            const string timestamp = "2026-12-11T00:00:00Z";
            string[] endpoints = { "region.profile_confirm", "intro.complete_or_skip", "leader.create",
                "tutorial.find_egg", "tutorial.place_egg", "tutorial.hatch_complete", "tutorial.dragon_seen",
                "tutorial.build_farm", "building.collect", "tutorial.feed", "tutorial.complete" };
            for (int count = 0; count <= 11; count++)
            {
                // Synthetic read-model fixture only. IDs deliberately differ
                // from FakeIsland's B_HQ/B_NEST/B_TFARM to catch accidental use.
                var buildings = new[] {
                    new { building_id = "server-nest", def_id = "BLD_003", level = 1, x = 6, y = 0, rotation = 0, buffer_amount = 0, buffer_resource = (string)null },
                    new { building_id = "server-farm", def_id = "BLD_004", level = 1, x = -6, y = 6, rotation = 0, buffer_amount = 200, buffer_resource = "food" }
                };
                var snapshot = new
                {
                    revision = count, as_of = timestamp,
                    tutorial_completed = Enumerable.Range(1, count).Select(n => "TUT_" + n.ToString("D3")).ToArray(),
                    hq_level = 1,
                    wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                        .Select(id => new { resource_id = id, amount = 1000, reserved = 0 }).ToArray(),
                    buildings,
                    active_dragons = new[] { new { dragon_id = "server-dragon", species_id = "DRG_001",
                        level = 2, age = "baby", satiety_milli = 90000, energy_milli = 100000,
                        health_milli = 100000, activity = "idle", equipped_skill_ids = Array.Empty<string>() } },
                    owned_count = 1, preserved_count = 0,
                    eggs = new[] { new { egg_id = "server-egg", species_id = "DRG_001" } },
                    jobs = new[] { new { job_id = "server-job", kind = "hatch", state = "ready", target_id = "server-egg", end_at = timestamp } },
                    quests = Array.Empty<object>(),
                    tutorial_state = new { leader = new { template = "m", name = "Moc Long" }, intro_started_at = timestamp,
                        starter_egg_id = "server-egg", starter_hatch_job_id = "server-job", starter_dragon_id = "server-dragon", starter_farm_id = "server-farm" }
                };
                var raw = JsonSerializer.SerializeToUtf8Bytes(new { status = "ready", server_time = timestamp,
                    session_epoch = 1, config_version = 1, revision = count, snapshot });
                var view = Wire.TutorialReadView.From(Wire.ReadCheckpoint.Accept(codec, "verified-test-uid",
                    "session.bootstrap", raw, 1, 1));
                if (count == 11)
                {
                    Assert.Throws<InvalidOperationException>(() => Bridge.EditorTutorialPlan.Next(view, "Moc Long"));
                    continue;
                }
                var next = Bridge.EditorTutorialPlan.Next(view, "Moc Long");
                Assert.AreEqual(endpoints[count], next.Endpoint);
                codec.ValidatePayload(next.Endpoint, next.Payload);
                var body = Wire.SliceCodec.Raw(next.Payload);
                if (count == 4) Assert.AreEqual("server-nest", body.GetProperty("nest_id").GetString());
                if (count == 5) Assert.AreEqual("server-job", body.GetProperty("job_id").GetString());
                if (count == 6 || count == 9) Assert.AreEqual("server-dragon", body.GetProperty("dragon_id").GetString());
                if (count == 8) Assert.AreEqual("server-farm", body.GetProperty("building_id").GetString());
            }
        }

        [Test]
        public void Read_clock_samples_only_new_accepted_reads_and_never_snapshot_time()
        {
            var codec = Codec();
            const string at = "2026-12-11T00:00:00.000Z", server = "2026-12-11T00:00:01.000Z";
            var empty = Array.Empty<object>();
            var snapshot = new { revision = 0, as_of = at, tutorial_completed = Array.Empty<string>(), hq_level = 1,
                wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }
                    .Select(resource_id => new { resource_id, amount = 100, reserved = 0 }).ToArray(),
                buildings = empty, active_dragons = empty, owned_count = 0, preserved_count = 0,
                eggs = empty, jobs = empty, quests = empty,
                tutorial_state = new { leader = (object)null, intro_started_at = (string)null,
                    starter_egg_id = (string)null, starter_hatch_job_id = (string)null,
                    starter_dragon_id = (string)null, starter_farm_id = (string)null } };
            var raw = JsonSerializer.SerializeToUtf8Bytes(new { status = "ready", server_time = server,
                session_epoch = 1, config_version = 1, revision = 0, snapshot });
            var checkpoint = Wire.ReadCheckpoint.Accept(codec, "verified-clock-test", "session.bootstrap", raw, 1, 1);
            var clock = new Bridge.EditorReadClock();
            var frame = new BridgeCore.LocalTransportFrame();
            clock.Attach(frame, checkpoint, true);
            Assert.IsTrue(frame.HasServerTime);
            Assert.AreEqual(DateTimeOffset.Parse(server).ToUnixTimeMilliseconds(), frame.ServerTimeMilliseconds);
            long first = frame.ServerTimeSample;
            Assert.Greater(first, 0);
            clock.Attach(frame, checkpoint, true);
            Assert.AreEqual(first, frame.ServerTimeSample, "exporting the same frame must not reanchor the clock");
            var delta = JsonSerializer.SerializeToUtf8Bytes(new { status = "delta", server_time = "2026-12-11T00:00:02.000Z",
                session_epoch = 1, config_version = 1, revision = 0, from_revision = 0, changes = empty });
            var next = Wire.ReadCheckpoint.Accept(codec, "verified-clock-test", "session.delta", delta, 1, 1, checkpoint);
            clock.Attach(frame, next, true);
            Assert.Greater(frame.ServerTimeSample, first);
            Assert.AreEqual(checkpoint.ServerTimeMilliseconds + 1000, frame.ServerTimeMilliseconds);
            Assert.AreEqual(at, next.Snapshot.GetProperty("as_of").GetString());
            long second = frame.ServerTimeSample;
            clock.Attach(frame, next, false);
            Assert.IsFalse(frame.HasServerTime);
            Assert.AreEqual(0, frame.ServerTimeSample);
            clock.Attach(frame, next, true);
            Assert.AreEqual(second, frame.ServerTimeSample, "repeated checkpoint is still the same sample");
        }

        [Test]
        public void Non_windows_pending_store_fails_closed()
        {
            if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Windows))
                Assert.Ignore("DPAPI must be verified on a disposable Windows Editor machine");
            Assert.Throws<PlatformNotSupportedException>(() => new Bridge.WindowsPendingStore(
                "00000000-0000-4000-8000-000000000001", Codec()));
        }
    }
}
