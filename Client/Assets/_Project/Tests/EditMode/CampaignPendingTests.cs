using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class CampaignPendingTests
    {
        // Test double only. Production Windows uses DPAPI. Verify integrity
        // and binding failures without requiring a Windows OS or native key.
        sealed class TestProtector : ICampaignPendingProtector
        {
            public byte[] Protect(byte[] plain, byte[] binding)
            {
                using var hmac = new HMACSHA256(binding);
                var cipher = plain.Select((b, i) => (byte)(b ^ binding[i % 32])).ToArray();
                return hmac.ComputeHash(cipher).Concat(cipher).ToArray();
            }

            public byte[] Open(byte[] blob, byte[] binding)
            {
                using var hmac = new HMACSHA256(binding);
                var cipher = blob.Skip(32).ToArray();
                if (blob.Length <= 32 || !hmac.ComputeHash(cipher).SequenceEqual(blob.Take(32)))
                    throw new CryptographicException();
                return cipher.Select((b, i) => (byte)(b ^ binding[i % 32])).ToArray();
            }
        }

        string _root;
        const string Uid = "abc123";
        const string Scope = "local:test";
        CampaignPending Store(string scope = Scope) => new CampaignPending(_root, scope, new TestProtector());

        [SetUp] public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "dravio-pending-" + Guid.NewGuid());
        [TearDown] public void TearDown() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        static IslandRequest Command(long seq = 3, string endpoint = "UI_pve_resolve") =>
            new IslandRequest { Uid = Uid, Id = Guid.NewGuid().ToString("N"), Sequence = seq,
                Endpoint = endpoint, Target = null, Payload = "stage_id=PVE_001&team=DRG_001" };
        static IslandReply View(long sequence, string uid = Uid, FakeReceipt receipt = null) =>
            new IslandReply { State = FakeIsland.CreateCampaign(1000, uid), Sequence = sequence, Now = 1000,
                SavedAt = 1000, Receipt = receipt };
        static FakeReceipt Result(IslandRequest q, string error = null) =>
            new FakeReceipt { RequestId = q.Id, Accepted = error == null, ErrorCode = error };
        static byte[] Wire(IslandRequest q)
        {
            using var s = new MemoryStream();
            q.Write(s);
            return s.ToArray();
        }

        [Test]
        public void ExactEnvelopeSurvivesNewStoreAndIsAccountAndRealmScoped()
        {
            var q = Command();
            Store().Save(q);
            CollectionAssert.AreEqual(Wire(q), Wire(Store().Load(Uid)));
            Assert.IsNull(Store().Load("another-uid"));
            Assert.Throws<CryptographicException>(() => Store("realm:other").Load(Uid));
            Assert.Throws<InvalidOperationException>(() => Store().Save(Command()));
            Assert.Throws<InvalidOperationException>(() => Store().Clear(Command()));
            Assert.Throws<InvalidDataException>(() => Store().Save(new IslandRequest()));
            var file = Directory.GetFiles(_root, "*.pending").Single();
            var bytes = File.ReadAllBytes(file);
            bytes[bytes.Length - 1] ^= 1;
            File.WriteAllBytes(file, bytes);
            Assert.Throws<CryptographicException>(() => Store().Load(Uid));
            Assert.IsTrue(File.Exists(file));
        }

        [TestCase("session.takeover")]
        [TestCase("UI_account_view_link")]
        [TestCase("UI_settings_report_bug")]
        [TestCase("arbitrary.endpoint")]
        public void NonGameplayOperationsNeverPersist(string endpoint)
        {
            Assert.Throws<InvalidDataException>(() => Store().Save(Command(endpoint: endpoint)));
            Assert.IsEmpty(Directory.GetFiles(_root, "*.pending"));
        }

        [TestCase(2L)]
        [TestCase(3L)]
        public async Task ReopenAfterUnsentOrLostReceiptReplaysExactBytes(long seq)
        {
            var q = Command();
            Store().Save(q);
            var first = View(seq);
            var output = await Store().Recover(first, sent =>
            {
                CollectionAssert.AreEqual(Wire(q), Wire(sent));
                return Task.FromResult(View(3, receipt: Result(q)));
            });
            Assert.IsNull(output.Error);
            Assert.IsNull(output.Receipt);
            Assert.AreEqual(3, output.Sequence);
            Assert.IsNull(Store().Load(Uid));
        }

        [Test]
        public async Task LostReplyAndWrongReceiptNeverClearOrGenerateNewRequest()
        {
            var q = Command();
            Store().Save(q);
            var output = await Store().Recover(View(2), _ => Task.FromResult(new IslandReply { Error = "DISCONNECTED" }));
            Assert.AreEqual("DISCONNECTED", output.Error);
            output = await Store().Recover(View(3), _ => Task.FromResult(View(3, receipt: Result(Command()))));
            Assert.AreEqual("SYNC_BLOCKED", output.Error);
            CollectionAssert.AreEqual(Wire(q), Wire(Store().Load(Uid)));
            output = await Store().Recover(View(3), _ => Task.FromResult(View(3, receipt: Result(q, "INSUFFICIENT"))));
            Assert.IsNull(output.Error);
            Assert.IsNull(Store().Load(Uid));
        }

        [Test]
        public async Task SupersededNeedsExactAcknowledgementAndNeverSendsNewCommand()
        {
            var q = Command();
            Store().Save(q);
            var recovery = Store();
            Task<IslandReply> NoSend(IslandRequest _) => throw new AssertionException("Must not dispatch");
            var output = await recovery.Recover(View(4), NoSend);
            Assert.AreEqual("PENDING_SUPERSEDED", output.Error);
            var ack = recovery.Superseded;
            Assert.AreEqual(q.Id, ack.Id);
            output = await Store().Recover(View(4), NoSend, Command());
            Assert.AreEqual("PENDING_SUPERSEDED", output.Error);
            output = await Store().Recover(View(2), NoSend, ack);
            Assert.AreEqual("SYNC_BLOCKED", output.Error);
            output = await Store().Recover(View(4), NoSend, ack);
            Assert.AreEqual(4, output.Sequence);
            Assert.IsNull(Store().Load(Uid));
        }

        [Test]
        public async Task ConflictAtSameSequenceRequiresExplicitReconciliation()
        {
            var q = Command();
            Store().Save(q);
            var recovery = Store();
            Task<IslandReply> Conflict(IslandRequest sent)
            {
                CollectionAssert.AreEqual(Wire(q), Wire(sent));
                return Task.FromResult(View(3, receipt: Result(q, "REQUEST_CONFLICT")));
            }
            var output = await recovery.Recover(View(3), Conflict);
            Assert.AreEqual("PENDING_SUPERSEDED", output.Error);
            Assert.IsNotNull(Store().Load(Uid));
            output = await Store().Recover(View(3), Conflict, recovery.Superseded);
            Assert.IsNull(output.Error);
            Assert.IsNull(Store().Load(Uid));
        }

        [Test]
        public async Task RolledBackSnapshotAndUnreadableStoreFailClosed()
        {
            var q = Command();
            Store().Save(q);
            Task<IslandReply> NoSend(IslandRequest _) => throw new AssertionException("Must not dispatch");
            Assert.AreEqual("SYNC_BLOCKED", (await Store().Recover(View(1), NoSend)).Error);
            Assert.AreEqual("PENDING_STORAGE", (await Store("realm:other").Recover(View(2), NoSend)).Error);
            CollectionAssert.AreEqual(Wire(q), Wire(Store().Load(Uid)));
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || NET8_0
        [Test]
        public void WindowsDpapiRoundTripAndWrongBinding()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) Assert.Ignore("Windows DPAPI only");
            var q = Command();
            var vault = new WindowsCampaignPendingProtector();
            new CampaignPending(_root, Scope, vault).Save(q);
            CollectionAssert.AreEqual(Wire(q), Wire(new CampaignPending(_root, Scope, new WindowsCampaignPendingProtector()).Load(Uid)));
            Assert.Throws<CryptographicException>(() => new CampaignPending(_root, "realm:other", vault).Load(Uid));
            var raw = File.ReadAllBytes(Directory.GetFiles(_root, "*.pending").Single());
            CollectionAssert.AreNotEqual(Wire(q), raw);
            new CampaignPending(_root, Scope, vault).Clear(q);
            Assert.IsNull(new CampaignPending(_root, Scope, vault).Load(Uid));
        }
#endif
    }
}
