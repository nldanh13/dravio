using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class BattleTransportWireTests
    {
        // Real AES-GCM, synthetic durable-CAS model. New Vault object on restart.
        // This is NOT a device or filesystem/Android Keystore test.
        sealed class Vault : IAndroidPendingVault
        {
            readonly Dictionary<string, byte[]> _rows;
            readonly byte[] _key;
            public bool Available = true;
            public Vault(Dictionary<string, byte[]> rows, byte[] key) { _rows = rows; _key = key; }
            public void ProvisionForVerifiedAccount(string uid) => throw new InvalidOperationException("Test vault already enrolled");
            public void RequireExisting(string uid) { if (!Available) throw new CryptographicException(); }
            public void Encrypt(string uid, byte[] plain, byte[] aad, byte[] nonce, byte[] cipher, byte[] tag)
            {
                RequireExisting(uid); RandomNumberGenerator.Fill(nonce);
                using var aes = new AesGcm(_key, 16); aes.Encrypt(nonce, plain, cipher, tag, aad);
            }
            public void Decrypt(string uid, byte[] nonce, byte[] cipher, byte[] tag, byte[] aad, byte[] plain)
            {
                RequireExisting(uid); using var aes = new AesGcm(_key, 16); aes.Decrypt(nonce, cipher, tag, plain, aad);
            }
            public byte[] Read(string uid, string slot) => _rows.TryGetValue(uid + slot, out var bytes) ? (byte[])bytes.Clone() : null;
            public bool TryCreate(string uid, string slot, byte[] bytes)
            {
                if (_rows.ContainsKey(uid + slot)) return false;
                _rows.Add(uid + slot, (byte[])bytes.Clone()); return true;
            }
            public bool TryDelete(string uid, string slot, byte[] expected)
            {
                if (!_rows.TryGetValue(uid + slot, out var bytes) || !bytes.SequenceEqual(expected)) return false;
                return _rows.Remove(uid + slot);
            }
            public void Dispose() { }
        }

        sealed class Script : IApprovedBattleWire
        {
            readonly BattleWireReviewCodec _codec;
            public readonly Queue<VerifiedBattleRead> Reads = new Queue<VerifiedBattleRead>();
            public readonly Queue<Func<string, object>> Replies = new Queue<Func<string, object>>();
            public readonly List<JsonElement> Requests = new List<JsonElement>();
            public Script()
            {
                for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                {
                    string path = Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json");
                    if (File.Exists(path)) { _codec = new BattleWireReviewCodec(File.ReadAllBytes(path)); return; }
                }
                throw new InvalidOperationException("Contract missing");
            }
            public void Validate(string endpoint, byte[] payload) => _codec.ValidatePayload(endpoint, payload);
            public Task<VerifiedBattleRead> Read(LocalOperation operation, BindingStamp stamp, CancellationToken ct)
                => Task.FromResult(Reads.Dequeue());
            public Task<VerifiedBattleReply> Send(string endpoint, byte[] exactRequest, BindingStamp stamp, CancellationToken ct)
            {
                Assert.AreEqual("battle.resolve", endpoint);
                var q = _codec.Request(endpoint, exactRequest);
                Requests.Add(q.Clone());
                Assert.AreEqual(stamp.Epoch, q.GetProperty("session_epoch").GetInt64());
                var id = q.GetProperty("request_id").GetString();
                var raw = JsonSerializer.SerializeToUtf8Bytes(Replies.Dequeue()(id));
                var r = _codec.Response(endpoint, raw);
                string status = r.GetProperty("status").GetString();
                var result = new VerifiedBattleReply { RequestId = r.GetProperty("request_id").GetString(), Status = status };
                if (status == "pending")
                {
                    result.BattleId = r.GetProperty("battle_id").GetString();
                    result.RetryAfterMs = r.GetProperty("retry_after_ms").GetInt64();
                }
                else
                {
                    result.Revision = r.GetProperty("revision").GetInt64();
                    if (status == "rejected") result.ErrorCode = r.GetProperty("error_code").GetString();
                    else
                    {
                        result.BattleId = r.GetProperty("result").GetProperty("battle_id").GetString();
                        result.Outcome = r.GetProperty("result").GetProperty("outcome").GetString();
                        var grants = r.GetProperty("result").GetProperty("grants");
                        result.Grants = grants.GetProperty("resources").EnumerateArray().Select(e => new RewardReceipt.Entry
                            { Kind = "resource", Id = e.GetProperty("resource_id").GetString(), Amount = e.GetProperty("amount").GetInt64() })
                            .Concat(grants.GetProperty("items").EnumerateArray().Select(e => new RewardReceipt.Entry
                            { Kind = "item", Id = e.GetProperty("item_id").GetString(), Amount = e.GetProperty("quantity").GetInt64() }))
                            .Concat(grants.GetProperty("gear_instance_ids").EnumerateArray().Select(e => new RewardReceipt.Entry
                            { Kind = "gear", Id = e.GetString(), Amount = 1 }))
                            .Concat(grants.GetProperty("entitlement_ids").EnumerateArray().Select(e => new RewardReceipt.Entry
                            { Kind = "entitlement", Id = e.GetString(), Amount = 1 })).ToArray();
                    }
                    // Scripted server fixture knows its durable terminal receipts.
                    result.DurableTerminal = status == "committed" || result.ErrorCode == "BATTLE_ABORTED";
                }
                return Task.FromResult(result);
            }
            public void Dispose() { }
        }

        static VerifiedBattleRead Read(long rev, long epoch, bool ready = true, bool binding = false, long gold = 100) =>
            new VerifiedBattleRead { Snapshot = BattleTestData.Snapshot(rev, epoch, ready, gold), VerifiedNewBinding = binding };
        static object Pending(string id) => new { request_id = id, status = "pending", battle_id = "battle-31", retry_after_ms = 400 };
        static object Rejected(string id, string code, long rev) => new { request_id = id, status = "rejected",
            server_time = "2026-12-11T00:00:00Z", revision = rev, error_code = code, error_params = new { } };
        static object Win(string id) => new { request_id = id, status = "committed", server_time = "2026-12-11T00:00:00Z", revision = 12,
            result = new { battle_id = "battle-31", outcome = "win", summary = new { ticks = 100, reason = "objective_complete" },
                replay = (object)null, grants = new { resources = new[] { new { resource_id = "gold", amount = 999L } },
                    items = Array.Empty<object>(), gear_instance_ids = Array.Empty<string>(), entitlement_ids = Array.Empty<string>() },
                contributions = new { state = "unavailable", reason = "engine_not_supported" } },
            ledger_ids = Array.Empty<string>() };

        static void Same(JsonElement first, JsonElement retry, long epoch)
        {
            foreach (string field in new[] { "request_id", "config_version", "expected_revision", "payload" })
                Assert.AreEqual(first.GetProperty(field).GetRawText(), retry.GetProperty(field).GetRawText(), field);
            Assert.AreEqual(epoch, retry.GetProperty("session_epoch").GetInt64());
        }

        [Test]
        public void Battle_review_codec_is_scoped_and_rejects_extra_or_missing_fields()
        {
            var script = new Script();
            script.Validate("battle.resolve", BattleTestData.Selection().BuildPayload(BattleTestData.Snapshot()));
            Assert.Throws<FormatException>(() => script.Validate("tutorial.feed", System.Text.Encoding.UTF8.GetBytes("{}")));
            Assert.Throws<FormatException>(() => script.Validate("battle.resolve", System.Text.Encoding.UTF8.GetBytes("{\"stage_id\":\"PVE_005\",\"lineup\":[],\"tactics\":[]}")));
            var payload = System.Text.Encoding.UTF8.GetString(BattleTestData.Selection().BuildPayload(BattleTestData.Snapshot()));
            Assert.Throws<FormatException>(() => script.Validate("battle.resolve", System.Text.Encoding.UTF8.GetBytes(payload.Substring(0, payload.Length - 1) + ",\"seed\":123}")));
        }

        [Test]
        public async Task Encrypted_restart_pending_retry_busy_abort_and_ready_reconciliation()
        {
            var rows = new Dictionary<string, byte[]>(); var key = RandomNumberGenerator.GetBytes(32);
            long now = 100;
            var first = new Script();
            first.Reads.Enqueue(Read(10, 1, binding: true));
            first.Replies.Enqueue(Pending);
            JsonElement original;
            using (var transport = new AuthoritativeBattleTransport(first, new Vault(rows, key), () => now))
            {
                Assert.IsTrue((await transport.Operate(LocalOperation.Connect)).CanStart);
                var waiting = await transport.SubmitBattle(BattleTestData.Selection());
                Assert.IsTrue(waiting.Pending); Assert.IsFalse(waiting.CanStart);
                Assert.AreEqual("battle-31", transport.BattleId); Assert.AreEqual(400, transport.RetryRemainingMs);
                Assert.AreEqual(1, rows.Count);
                Assert.AreEqual(1, first.Requests.Count);
                original = first.Requests[0];
                Assert.IsTrue((await transport.RetryBattle()).Pending);
                Assert.AreEqual(1, first.Requests.Count, "no send before delay");
            }
            var second = new Script();
            // New process needs an explicit takeover challenge; no read or
            // dispatch allowed until provider verifies new binding.
            second.Reads.Enqueue(new VerifiedBattleRead { TakeoverRequired = true });
            second.Reads.Enqueue(Read(10, 2, binding: true));
            second.Reads.Enqueue(Read(10, 2));
            second.Replies.Enqueue(id => Rejected(id, "BATTLE_BUSY", 10));
            second.Reads.Enqueue(Read(11, 2));
            second.Replies.Enqueue(id => Rejected(id, "BATTLE_ABORTED", 12));
            second.Reads.Enqueue(Read(12, 2, ready: false));
            second.Reads.Enqueue(Read(12, 2));
            using var resumed = new AuthoritativeBattleTransport(second, new Vault(rows, key), () => now);
            var challenge = await resumed.Operate(LocalOperation.Connect);
            Assert.IsTrue(challenge.TakeoverRequired); Assert.IsFalse(challenge.CanStart);
            Assert.AreEqual(0, second.Requests.Count);
            var bound = await resumed.Operate(LocalOperation.ConfirmTakeover);
            Assert.IsTrue(bound.Pending); Assert.IsFalse(bound.CanStart);
            Assert.IsNull(resumed.BattleId, "resume metadata is not invented");
            var busy = await resumed.RetryBattle();
            Assert.IsTrue(busy.Pending); Assert.AreEqual(BattlePhase.Busy, resumed.Phase);
            Same(original, second.Requests[0], 2);
            Assert.AreEqual(1000, resumed.RetryRemainingMs);
            now += 999;
            await resumed.RetryBattle();
            Assert.AreEqual(1, second.Requests.Count);
            now++;
            var aborted = await resumed.RetryBattle();
            Assert.AreEqual(BattlePhase.Aborted, resumed.Phase);
            Assert.IsNull(resumed.Outcome);
            Assert.IsTrue(aborted.Pending); Assert.IsFalse(aborted.CanStart);
            Assert.AreEqual(1, rows.Count);
            Same(original, second.Requests[1], 2);
            var ready = await resumed.Operate(LocalOperation.Refresh);
            Assert.IsFalse(ready.Pending); Assert.IsTrue(ready.CanStart); Assert.IsEmpty(rows);
        }

        [Test]
        public void Reward_receipt_public_copy_preserves_grants_without_aliasing()
        {
            var source = new RewardReceipt
            {
                RequestId = "request", Endpoint = "battle.resolve", Revision = 12,
                Entries = new[] { new RewardReceipt.Entry { Kind = "resource", Id = "gold", Amount = 999 } }
            };
            var copy = source.Copy();
            Assert.AreEqual(source.RequestId, copy.RequestId);
            Assert.AreEqual(source.Endpoint, copy.Endpoint);
            Assert.AreEqual(source.Revision, copy.Revision);
            Assert.AreNotSame(source, copy);
            Assert.AreNotSame(source.Entries, copy.Entries);
            Assert.AreNotSame(source.Entries[0], copy.Entries[0]);
            source.Entries[0].Amount = 1;
            Assert.AreEqual(999, copy.Entries[0].Amount);
        }

        [Test]
        public async Task Committed_receipt_grants_never_change_wallet_before_absolute_ready_read()
        {
            var rows = new Dictionary<string, byte[]>(); var key = RandomNumberGenerator.GetBytes(32);
            var wire = new Script(); long now = 0;
            wire.Reads.Enqueue(Read(10, 1, binding: true));
            wire.Replies.Enqueue(Pending);
            wire.Reads.Enqueue(Read(11, 1));
            wire.Replies.Enqueue(Win);
            wire.Reads.Enqueue(Read(11, 1, ready: false, gold: 100));
            wire.Reads.Enqueue(Read(12, 1, gold: 137));
            using var transport = new AuthoritativeBattleTransport(wire, new Vault(rows, key), () => now);
            await transport.Operate(LocalOperation.Connect);
            await transport.SubmitBattle(BattleTestData.Selection("PVE_004"));
            now = 400;
            var terminal = await transport.RetryBattle();
            Assert.AreEqual(BattlePhase.Committed, transport.Phase);
            Assert.AreEqual("win", transport.Outcome);
            Assert.IsTrue(terminal.Pending);
            Assert.IsNull(terminal.Rewards, "Do not show grants before reconciliation");
            Assert.AreEqual(100, terminal.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.AreEqual(1, rows.Count);
            Same(wire.Requests[0], wire.Requests[1], 1);
            var synced = await transport.Operate(LocalOperation.Refresh);
            Assert.AreEqual(137, synced.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsFalse(synced.Pending); Assert.IsEmpty(rows);
            Assert.AreEqual("battle.resolve", synced.Rewards.Endpoint);
            Assert.AreEqual(999, synced.Rewards.Entries.Single(e => e.Kind == "resource" && e.Id == "gold").Amount);
            var displayState = new GameState();
            Assert.IsTrue(displayState.Apply(synced));
            Assert.AreEqual(999, displayState.TakeReward().Entries.Single(e => e.Kind == "resource" && e.Id == "gold").Amount);
            Assert.AreEqual(137, displayState.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.IsTrue(displayState.Apply(synced));
            Assert.IsNull(displayState.TakeReward());
        }

        [Test]
        public async Task Lost_key_or_tampered_ciphertext_blocks_after_restart()
        {
            var rows = new Dictionary<string, byte[]>(); var key = RandomNumberGenerator.GetBytes(32);
            var wire = new Script();
            wire.Reads.Enqueue(Read(10, 1, binding: true));
            wire.Replies.Enqueue(Pending);
            using (var transport = new AuthoritativeBattleTransport(wire, new Vault(rows, key), () => 0))
            {
                await transport.Operate(LocalOperation.Connect);
                await transport.SubmitBattle(BattleTestData.Selection());
            }
            var lost = new Script(); lost.Reads.Enqueue(Read(10, 2, binding: true));
            using (var transport = new AuthoritativeBattleTransport(lost, new Vault(rows, key) { Available = false }, () => 0))
            {
                var frame = await transport.Operate(LocalOperation.Connect);
                Assert.IsTrue(frame.StorageBlocked); Assert.IsFalse(frame.CanStart); Assert.IsEmpty(lost.Requests);
            }
            rows.Values.Single()[16] ^= 1;
            var corrupt = new Script(); corrupt.Reads.Enqueue(Read(10, 2, binding: true));
            using var blocked = new AuthoritativeBattleTransport(corrupt, new Vault(rows, key), () => 0);
            var result = await blocked.Operate(LocalOperation.Connect);
            Assert.IsTrue(result.StorageBlocked); Assert.IsFalse(result.CanStart); Assert.IsEmpty(corrupt.Requests);
            Assert.AreEqual(1, rows.Count);
        }
    }
}
