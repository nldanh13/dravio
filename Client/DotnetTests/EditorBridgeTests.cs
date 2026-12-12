extern alias editorbridge;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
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
        public void Local_http_failure_reasons_require_known_status_code_pairs_and_redact_everything_else()
        {
            foreach (var test in new[] {
                (403, "FIXTURE_DENIED", BridgeCore.LocalConnectionReason.FixtureDenied),
                (409, "SESSION_REPLACED", BridgeCore.LocalConnectionReason.SessionReplaced),
                (409, "VERSION_MISMATCH", BridgeCore.LocalConnectionReason.VersionMismatch),
                (409, "REQUEST_CONFLICT", BridgeCore.LocalConnectionReason.RequestConflict),
                (503, "FIXTURE_BLOCKED", BridgeCore.LocalConnectionReason.FixtureBlocked),
                (503, "FIXTURE_BUSY", BridgeCore.LocalConnectionReason.FixtureBlocked),
                (503, "FIXTURE_TIMEOUT", BridgeCore.LocalConnectionReason.Timeout),
                (500, "FIXTURE_DB_ERROR", BridgeCore.LocalConnectionReason.BackendFailure)
            })
            {
                var error = Bridge.LocalFailure.Http((HttpStatusCode)test.Item1, Bytes("{\"error\":\"" + test.Item2 + "\"}"));
                Assert.AreEqual(test.Item3, Bridge.LocalFailure.Classify(error));
                Assert.AreEqual("Local fixture HTTP status", error.Message);
            }
            const string secret = "private-token-password-SQL";
            foreach (var raw in new[] { "<html>" + secret, "{\"error\":\"" + secret + "\"}",
                "{\"error\":\"FIXTURE_DENIED\",\"detail\":\"" + secret + "\"}",
                "{\"error\":\"FIXTURE_DENIED\",\"error\":\"FIXTURE_DENIED\"}", new string('x', 4097) })
            {
                var error = Bridge.LocalFailure.Http(HttpStatusCode.Forbidden, Bytes(raw));
                Assert.AreEqual(BridgeCore.LocalConnectionReason.HttpFailure, Bridge.LocalFailure.Classify(error));
                Assert.IsFalse(error.ToString().Contains(secret));
            }
            Assert.AreEqual(BridgeCore.LocalConnectionReason.HttpFailure, Bridge.LocalFailure.Classify(
                Bridge.LocalFailure.Http(HttpStatusCode.InternalServerError, Bytes("{\"error\":\"SESSION_REPLACED\"}"))));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.AuthenticationFailed, Bridge.LocalFailure.Classify(
                Bridge.LocalFailure.Http(HttpStatusCode.BadRequest, Bytes("{\"error\":\"private-auth-details\"}"), authentication: true)));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.AuthenticationFailed,
                Bridge.LocalFailure.Classify(Bridge.LocalFailure.Http(HttpStatusCode.Unauthorized)));
        }

        [Test]
        public void Network_refusal_timeout_cancellation_and_bad_response_have_separate_reasons()
        {
            Assert.AreEqual(BridgeCore.LocalConnectionReason.BackendUnavailable, Bridge.LocalFailure.Classify(
                new HttpRequestException("private URL", new SocketException((int)SocketError.ConnectionRefused))));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.NetworkFailure, Bridge.LocalFailure.Classify(new HttpRequestException("private URL")));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.Timeout, Bridge.LocalFailure.Classify(new TaskCanceledException("private URL")));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.Cancelled, Bridge.LocalFailure.Classify(new TaskCanceledException("private URL"), cancelled: true));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.InvalidResponse, Bridge.LocalFailure.Classify(new FormatException("private JSON")));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.StorageUnavailable, Bridge.LocalFailure.Classify(new PlatformNotSupportedException("private path")));
            Assert.AreEqual(BridgeCore.LocalConnectionReason.UnknownFailure, Bridge.LocalFailure.Classify(new Exception("private detail")));
        }

        [Test]
        public async Task Editor_http_reads_only_bounded_fixture_errors_over_real_loopback_socket()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var serve = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync(deadline.Token);
                using var stream = client.GetStream();
                var request = new byte[4096];
                await stream.ReadAsync(request.AsMemory(), deadline.Token);
                var response = Bytes("HTTP/1.1 403 Forbidden\r\nContent-Type: application/json\r\nContent-Length: 26\r\nConnection: close\r\n\r\n{\"error\":\"FIXTURE_DENIED\"}");
                await stream.WriteAsync(response.AsMemory(), deadline.Token);
            });
            try
            {
                using var http = new Wire.LocalSliceHttp(new Uri("http://127.0.0.1:" + port + "/"), Codec());
                var error = Assert.ThrowsAsync<Wire.LocalStatusException>(async () => await http.Send("session.bootstrap",
                    Bytes("{\"protocol_version\":1,\"app_version\":\"fixture-test\"}"), "a.b.c", deadline.Token));
                Assert.AreEqual(BridgeCore.LocalConnectionReason.FixtureDenied, Bridge.LocalFailure.Classify(error));
                Assert.AreEqual("Local fixture HTTP status", error.Message);
                await serve;
            }
            finally { listener.Stop(); }
        }

        [Test]
        public async Task Bridge_exports_typed_auth_failure_without_raw_status_text_or_writable_state()
        {
            const string secret = "private-auth-error-and-credential";
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            string directory = Path.Combine(Path.GetTempPath(), "dravio-bridge-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "editor-connection.json");
            File.WriteAllText(path, Descriptor.Replace("54321/auth/v1", port + "/auth/v1"));
            var serve = Task.Run(async () =>
            {
                using var client = await listener.AcceptTcpClientAsync(deadline.Token);
                using var stream = client.GetStream();
                var request = new byte[4096];
                await stream.ReadAsync(request.AsMemory(), deadline.Token);
                byte[] body = Bytes("{\"error_description\":\"" + secret + "\"}");
                byte[] headers = Bytes("HTTP/1.1 400 Bad Request\r\nContent-Type: application/json\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(headers.AsMemory(), deadline.Token);
                await stream.WriteAsync(body.AsMemory(), deadline.Token);
            });
            try
            {
                using var bridge = new Bridge.EditorBridgeController(path, Repo());
                string audit = await bridge.Connect();
                string raw = bridge.ExportFrame();
                using var frame = JsonDocument.Parse(raw);
                Assert.AreEqual((int)BridgeCore.LocalConnectionReason.AuthenticationFailed, frame.RootElement.GetProperty("ConnectionReason").GetInt32());
                Assert.IsFalse(frame.RootElement.GetProperty("CanStart").GetBoolean());
                Assert.IsFalse(frame.RootElement.GetProperty("HasSnapshot").GetBoolean());
                Assert.IsFalse(frame.RootElement.GetProperty("Pending").GetBoolean());
                Assert.IsFalse((raw + audit).Contains(secret));
                Assert.IsFalse((raw + audit).Contains(path));
                await serve;
            }
            finally { listener.Stop(); Directory.Delete(directory, true); }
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
