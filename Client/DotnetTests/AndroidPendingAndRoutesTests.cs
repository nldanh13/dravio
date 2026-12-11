extern alias editorbridge;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.Domain.Fixtures;
using NUnit.Framework;
using Wire = editorbridge::Dravio.Integration.SliceWire;

namespace Dravio.Tests
{
    public sealed class AndroidPendingAndRoutesTests
    {
        const string Uid = "00000000-0000-4000-8000-000000000001";
        const string Other = "00000000-0000-4000-8000-000000000002";
        const string Request = "30000000-0000-4000-8000-000000000001";
        static byte[] Payload => Encoding.UTF8.GetBytes("{\"dragon_id\":\"server-dragon\"}");
        static PendingCommand Command(string uid = Uid) => new PendingCommand(uid, Request, "tutorial.feed", 1, 9, Payload);

        // Test provider only: real BCL AES-GCM, volatile deterministic test
        // key. Never compiled into Assets or claimed to be Android Keystore.
        sealed class TestAes : IAccountPendingKey
        {
            internal readonly byte[] Key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
            internal bool Available = true;
            internal byte[] LastPlain;
            public void RequireExisting(string uid)
            {
                if (!Available) throw new CryptographicException("No existing key");
            }
            public void Encrypt(string uid, byte[] plaintext, byte[] aad, byte[] nonce, byte[] ciphertext, byte[] tag)
            {
                RequireExisting(uid);
                LastPlain = plaintext;
                RandomNumberGenerator.Fill(nonce);
                using var aes = new AesGcm(Key, 16);
                aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);
            }
            public void Decrypt(string uid, byte[] nonce, byte[] ciphertext, byte[] tag, byte[] aad, byte[] plaintext)
            {
                RequireExisting(uid);
                LastPlain = plaintext;
                using var aes = new AesGcm(Key, 16);
                aes.Decrypt(nonce, ciphertext, tag, plaintext, aad);
            }
        }
        // Synthetic CAS model, not a filesystem/durability implementation.
        sealed class TestBlobs : IAtomicPendingBlobStore
        {
            internal readonly Dictionary<string, byte[]> Rows = new Dictionary<string, byte[]>();
            internal bool RejectCreate, RejectDelete;
            public byte[] Read(string uid, string slot) => Rows.TryGetValue(uid + slot, out var b) ? (byte[])b.Clone() : null;
            public bool TryCreate(string uid, string slot, byte[] ciphertext)
            {
                if (RejectCreate || Rows.ContainsKey(uid + slot)) return false;
                Rows.Add(uid + slot, (byte[])ciphertext.Clone()); return true;
            }
            public bool TryDelete(string uid, string slot, byte[] expectedCiphertext)
            {
                if (RejectDelete || !Rows.TryGetValue(uid + slot, out var b) || !b.SequenceEqual(expectedCiphertext)) return false;
                return Rows.Remove(uid + slot);
            }
        }
        sealed class Validator : IPendingPayloadValidator
        {
            readonly Wire.SliceCodec _codec;
            public Validator()
            {
                for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                {
                    var p = Path.Combine(d.FullName, "GameData", "contracts", "vertical-slice-v1", "schema.json");
                    if (File.Exists(p)) { _codec = new Wire.SliceCodec(File.ReadAllBytes(p)); return; }
                }
                throw new InvalidOperationException("Generated contract missing");
            }
            public void Validate(string endpoint, byte[] exactPayload) => _codec.ValidatePayload(endpoint, exactPayload);
        }
        static EncryptedPendingStore Store(TestAes key, TestBlobs blobs) => new EncryptedPendingStore(key, blobs, new Validator());

        [Test]
        public void Dpc1_roundtrip_and_independent_aes_gcm_decryption_preserve_identity()
        {
            var key = new TestAes();
            var blobs = new TestBlobs();
            var store = Store(key, blobs);
            Assert.IsNull(store.Load(Uid));
            store.Save(Command());
            Assert.IsTrue(key.LastPlain.All(b => b == 0), "plaintext wiped after seal");
            var encrypted = blobs.Read(Uid, EncryptedPendingStore.Slot);
            Assert.AreEqual("DPC1", Encoding.ASCII.GetString(encrypted, 0, 4));
            Assert.IsFalse(Encoding.UTF8.GetString(encrypted).Contains("server-dragon"));
            var plain = new byte[encrypted.Length - 32];
            using (var aes = new AesGcm(key.Key, 16))
                aes.Decrypt(encrypted.AsSpan(4, 12), encrypted.AsSpan(32), encrypted.AsSpan(16, 16),
                    plain, Encoding.UTF8.GetBytes("dravio:local-pending:DPC1:" + Uid));
            Assert.AreEqual(Request, Encoding.ASCII.GetString(plain, 0, 36));
            Assert.AreEqual(1, System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(36, 8)));
            Assert.AreEqual(9, System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(44, 8)));
            Assert.AreEqual(Payload, plain.Skip(58 + "tutorial.feed".Length).ToArray());
            var loaded = Store(key, blobs).Load(Uid);
            Assert.AreEqual(Request, loaded.RequestId);
            Assert.AreEqual(Payload, loaded.CopyPayload());
            Assert.AreEqual(9, loaded.ExpectedRevision);
            Assert.IsTrue(key.LastPlain.All(b => b == 0), "plaintext wiped after open");
            Assert.Throws<InvalidOperationException>(() => store.Save(Command()));
            Assert.Throws<InvalidOperationException>(() => store.Delete(Uid, Guid.NewGuid().ToString("D")));
            store.Delete(Uid, Request);
            Assert.IsNull(store.Load(Uid));
            store.Save(Command());
            Assert.IsFalse(encrypted.AsSpan(4, 12).SequenceEqual(blobs.Read(Uid, EncryptedPendingStore.Slot).AsSpan(4, 12)));
        }

        [TestCase(0)]
        [TestCase(4)]
        [TestCase(16)]
        [TestCase(32)]
        public void Modified_ciphertext_nonce_tag_or_magic_fails_closed(int offset)
        {
            var key = new TestAes(); var blobs = new TestBlobs(); var store = Store(key, blobs);
            store.Save(Command());
            blobs.Rows[Uid + EncryptedPendingStore.Slot][offset] ^= 1;
            Assert.Catch<CryptographicException>(() => store.Load(Uid));
            var barrier = new SessionBarrier(store);
            var stamp = barrier.InstallVerifiedBinding(Uid, 1);
            Assert.IsTrue(barrier.StorageBlocked);
            Assert.IsTrue(barrier.AcceptRead(stamp, 1, 9, true));
            Assert.IsFalse(barrier.CanStart);
            Assert.IsFalse(barrier.TryDispatch(out _));
            Assert.AreEqual(1, blobs.Rows.Count, "never delete a corrupt pending record");
        }

        [Test]
        public void Key_loss_even_when_empty_and_uid_swap_block_without_reprovision()
        {
            var key = new TestAes(); var blobs = new TestBlobs(); var store = Store(key, blobs);
            key.Available = false;
            Assert.Catch<CryptographicException>(() => store.Load(Uid));
            var gate = new SessionBarrier(store);
            var stamp = gate.InstallVerifiedBinding(Uid, 1);
            gate.AcceptRead(stamp, 1, 0, true);
            Assert.IsFalse(gate.CanStart);
            key.Available = true;
            store.Save(Command());
            blobs.Rows[Other + EncryptedPendingStore.Slot] = blobs.Read(Uid, EncryptedPendingStore.Slot);
            Assert.Catch<CryptographicException>(() => store.Load(Other), "AAD binds verified UID even if keys coincide");
            key.Available = false;
            Assert.Catch<CryptographicException>(() => store.Load(Uid));
            Assert.AreEqual(2, blobs.Rows.Count);
        }

        [Test]
        public void Barrier_reopens_after_restart_only_with_exact_pending_and_verified_read()
        {
            var key = new TestAes(); var blobs = new TestBlobs();
            var first = new SessionBarrier(Store(key, blobs));
            var s1 = first.InstallVerifiedBinding(Uid, 1);
            first.AcceptRead(s1, 1, 9, true);
            Assert.IsTrue(first.TryStart("tutorial.feed", Payload));
            Assert.IsTrue(first.TryDispatch(out var lost));
            Assert.IsTrue(first.TransportUnknown(lost));
            var second = new SessionBarrier(Store(key, blobs));
            var s2 = second.InstallVerifiedBinding(Uid, 2);
            Assert.IsFalse(second.TryDispatch(out _));
            Assert.IsFalse(second.AcceptRead(s2, 1, 8, true), "persisted revision floor");
            Assert.IsTrue(second.AcceptRead(s2, 1, 10, true));
            Assert.IsTrue(second.TryDispatch(out var retry));
            Assert.AreEqual(lost.Command.RequestId, retry.Command.RequestId);
            Assert.AreEqual(lost.Command.ConfigVersion, retry.Command.ConfigVersion);
            Assert.AreEqual(lost.Command.ExpectedRevision, retry.Command.ExpectedRevision);
            Assert.AreEqual(lost.Command.CopyPayload(), retry.Command.CopyPayload());
            Assert.AreEqual(2, retry.Binding.Epoch);
            Assert.IsFalse(second.AcceptTerminal(lost, lost.Command.RequestId, 10));
            Assert.IsTrue(second.AcceptTerminal(retry, retry.Command.RequestId, 10));
            Assert.IsFalse(second.CanStart);
            Assert.IsNotNull(Store(key, blobs).Load(Uid));
            Assert.IsTrue(second.AcceptRead(second.Stamp, 1, 10, true));
            Assert.IsTrue(second.CanStart);
            Assert.IsNull(Store(key, blobs).Load(Uid));
        }

        [Test]
        public void Unconfirmed_storage_create_and_delete_keep_writes_blocked()
        {
            var key = new TestAes(); var blobs = new TestBlobs { RejectCreate = true };
            var gate = new SessionBarrier(Store(key, blobs));
            gate.AcceptRead(gate.InstallVerifiedBinding(Uid, 1), 1, 9, true);
            Assert.IsFalse(gate.TryStart("tutorial.feed", Payload));
            Assert.IsTrue(gate.StorageBlocked);
            Assert.IsFalse(gate.TryDispatch(out _));
            blobs.RejectCreate = false;
            gate.AcceptRead(gate.InstallVerifiedBinding(Uid, 1), 1, 9, true);
            Assert.IsTrue(gate.TryStart("tutorial.feed", Payload));
            Assert.IsTrue(gate.TryDispatch(out var t));
            Assert.IsTrue(gate.AcceptTerminal(t, t.Command.RequestId, 10));
            blobs.RejectDelete = true;
            gate.AcceptRead(gate.Stamp, 1, 10, true);
            Assert.IsTrue(gate.StorageBlocked);
            Assert.IsFalse(gate.CanStart);
            Assert.IsNotNull(Store(key, blobs).Load(Uid));
        }

        [Test]
        public void Strict_payload_validator_prevents_sealing_wrong_fields()
        {
            var key = new TestAes(); var blobs = new TestBlobs(); var store = Store(key, blobs);
            var cmd = new PendingCommand(Uid, Request, "tutorial.feed", 1, 9, Encoding.UTF8.GetBytes("{\"food_qty\":1}"));
            Assert.Throws<FormatException>(() => store.Save(cmd));
            Assert.IsEmpty(blobs.Rows);
        }

        static GameState State(int steps, bool ready = true)
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame
            {
                HasSnapshot = true, CanStart = ready, Snapshot = new SliceSnapshot
                {
                    Uid = Uid, Epoch = 1, ConfigVersion = 1, Revision = steps, ServerReady = true, HqLevel = 1,
                    CompletedSteps = Enumerable.Range(1, steps).Select(i => "TUT_" + i.ToString("D3")).ToArray(),
                    Wallet = new[] { "gold", "food", "wood", "stone", "crystal", "diamond" }.Select(id => new SliceSnapshot.WalletRow { Id = id }).ToArray(),
                    Buildings = new[] { new SliceSnapshot.BuildingRow { Id = "server-farm", DefinitionId = "BLD_004", Level = 1 } },
                    ActiveDragons = Array.Empty<SliceSnapshot.DragonRow>(), Eggs = Array.Empty<SliceSnapshot.EggRow>(),
                    Jobs = Array.Empty<SliceSnapshot.JobRow>(), Quests = Array.Empty<SliceSnapshot.QuestRow>(),
                    TutorialState = new SliceSnapshot.TutorialRow { StarterFarmId = "server-farm" }
                }
            }));
            return state;
        }

        [Test]
        public void Catalog_projection_and_local_route_are_not_backend_permission()
        {
            Assert.AreEqual(158, P1ActionRouter.All.Count);
            Assert.AreEqual(66, P1ActionRouter.All.Count(r => r.Feature == "P1"));
            Assert.AreEqual(13, P1ActionRouter.All.Count(r => r.Feature == "P1" && r.HasWireContract));
            var state = State(8);
            foreach (var route in P1ActionRouter.All)
            {
                var reason = P1ActionRouter.Check(route.Id, state, true, "server-farm");
                Assert.AreEqual(route.Id == "UI_building_collect", reason == P1ActionBlock.None, route.Id);
                if (reason != P1ActionBlock.None) Assert.IsNotEmpty(P1ActionRouter.Reason(reason), route.Id);
            }
            Assert.AreEqual(P1ActionBlock.MissingWireContract, P1ActionRouter.Check("UI_skills_learn", state, true));
            Assert.AreEqual(P1ActionBlock.RuntimeUnavailable, P1ActionRouter.Check("UI_dragon_profile_feed", state, true));
            Assert.AreEqual(P1ActionBlock.RuntimeUnavailable, P1ActionRouter.Check("UI_pve_resolve", state, true));
            Assert.AreEqual(P1ActionBlock.UnknownAction, P1ActionRouter.Check("skill.template_save", state, true));
            Assert.AreEqual(P1ActionBlock.TargetMissing, P1ActionRouter.Check("UI_building_collect", state, true, "B_TFARM"));
            Assert.AreEqual(P1ActionBlock.NeedTutorialCollect, P1ActionRouter.Check("UI_building_collect", State(11), true, "server-farm"));
            Assert.AreEqual(P1ActionBlock.NotReady, P1ActionRouter.Check("UI_building_collect", State(8, false), true, "server-farm"));
            Assert.AreEqual(P1ActionBlock.RuntimeUnavailable, P1ActionRouter.Check("UI_building_collect", state, false, "server-farm"));
        }

        [TestCase("http://api.example.com/")]
        [TestCase("https://127.0.0.1/")]
        [TestCase("https://[::1]/")]
        [TestCase("https://api.localhost/")]
        [TestCase("https://fixture.example.com/")]
        [TestCase("https://api.example.com:8443/")]
        [TestCase("https://user:password@api.example.com/")]
        [TestCase("https://api.example.com/?token=secret")]
        [TestCase("https://api.example.com/editor-connection.json")]
        public void Android_configuration_rejects_local_or_credential_bearing_origin(string origin)
        {
            Assert.Throws<ArgumentException>(() => AndroidTransportConfiguration.FromApprovedOrigins(origin, "https://auth.example.com/"));
        }

        sealed class LocalFixtureStub : ILocalTutorialCommandTransport
        {
            public bool Disposed;
            public Task<LocalTransportFrame> Operate(LocalOperation operation) => throw new InvalidOperationException();
            public Task<LocalTransportFrame> Submit(string endpoint) => throw new InvalidOperationException();
            public void Dispose() => Disposed = true;
        }
        sealed class Factory : IAndroidAuthoritativeTransportFactory
        {
            public int Calls;
            public LocalFixtureStub Fixture = new LocalFixtureStub();
            public IAuthoritativeCommandTransport Create(AndroidTransportConfiguration configuration, IAndroidPendingVault vault)
            { Calls++; Assert.IsNotNull(vault); return Fixture; }
        }
        sealed class VaultStub : IAndroidPendingVault
        {
            public bool Disposed;
            public void ProvisionForVerifiedAccount(string uid) => throw new InvalidOperationException();
            public void RequireExisting(string uid) => throw new InvalidOperationException();
            public void Encrypt(string uid, byte[] plaintext, byte[] aad, byte[] nonce, byte[] ciphertext, byte[] tag) => throw new InvalidOperationException();
            public void Decrypt(string uid, byte[] nonce, byte[] ciphertext, byte[] tag, byte[] aad, byte[] plaintext) => throw new InvalidOperationException();
            public byte[] Read(string uid, string slot) => throw new InvalidOperationException();
            public bool TryCreate(string uid, string slot, byte[] ciphertext) => throw new InvalidOperationException();
            public bool TryDelete(string uid, string slot, byte[] expectedCiphertext) => throw new InvalidOperationException();
            public void Dispose() => Disposed = true;
        }

        [Test]
        public void Android_selection_never_reads_editor_configuration_or_accepts_fixture_provider()
        {
            var config = AndroidTransportConfiguration.FromApprovedOrigins("https://api.example.com/", "https://auth.example.com/");
            var factory = new Factory();
            int vaultCalls = 0;
            var vault = new VaultStub();
            Func<AndroidTransportConfiguration, IAndroidPendingVault> create = c => { vaultCalls++; return vault; };
            Assert.Throws<InvalidOperationException>(() => AndroidTransportSelection.Create(null, factory, create));
            Assert.Throws<InvalidOperationException>(() => AndroidTransportSelection.Create(config, null, create));
            Assert.Throws<InvalidOperationException>(() => AndroidTransportSelection.Create(config, factory, null));
            Assert.AreEqual(0, vaultCalls);
            Assert.AreEqual(0, factory.Calls);
            Assert.Throws<InvalidOperationException>(() => AndroidTransportSelection.Create(config, factory, c => null));
            Assert.AreEqual(0, factory.Calls);
            Assert.Throws<InvalidOperationException>(() => AndroidTransportSelection.Create(config, factory, create));
            Assert.AreEqual(1, vaultCalls);
            Assert.AreEqual(1, factory.Calls);
            Assert.IsTrue(factory.Fixture.Disposed);
            Assert.IsTrue(vault.Disposed);
            Assert.AreEqual(64, config.VaultRealm.Length);
            Assert.AreNotEqual(config.VaultRealm, AndroidTransportConfiguration.FromApprovedOrigins(
                "https://api.other-example.com/", "https://auth.example.com/").VaultRealm);
        }
    }
}
