using System;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Dravio.Core.Network
{
    /// <summary>Existing account-bound AES-256-GCM key capability.
    /// Android Keystore implementations keep the key non-exportable.
    /// Never create a replacement during Load/Decrypt. Encryption must use
    /// a fresh unpredictable 96-bit nonce per invocation under this key.
    /// A missing/invalidated key or unauthenticated decrypt MUST throw.</summary>
    public interface IAccountPendingKey
    {
        void RequireExisting(string uid);
        void Encrypt(string uid, byte[] plaintext, byte[] aad, byte[] nonce, byte[] ciphertext, byte[] tag);
        void Decrypt(string uid, byte[] nonce, byte[] ciphertext, byte[] tag, byte[] aad, byte[] plaintext);
    }

    /// <summary>Account-scoped durable compare-and-create/delete. Read returns
    /// null only for true absence; independent byte copies, cross-process
    /// serialization, durable completion or exception. No plain JSON fallback.</summary>
    public interface IAtomicPendingBlobStore
    {
        byte[] Read(string uid, string slot);
        bool TryCreate(string uid, string slot, byte[] ciphertext);
        bool TryDelete(string uid, string slot, byte[] expectedCiphertext);
    }

    /// <summary>Explicit platform vault; provisioning is a separate operation
    /// after verified account binding, never part of Load or retry.</summary>
    public interface IAndroidPendingVault : IAccountPendingKey, IAtomicPendingBlobStore, IDisposable
    {
        void ProvisionForVerifiedAccount(string uid);
    }

    public interface IPendingPayloadValidator
    {
        void Validate(string endpoint, byte[] exactPayload);
    }

    /// <summary>DPC1 binary framing compatible with the reviewed Integration
    /// candidate. Platform crypto is injected rather than relying on IL2CPP's
    /// AesGcm implementation or exporting an Android Keystore key. No dynamic
    /// code generation, reflection or serialization of secret keys/tokens.
    /// Only authenticated plaintext can become a PendingCommand.</summary>
    public sealed class EncryptedPendingStore : IPendingCommandStore
    {
        public const string Slot = "pending-command-v1";
        const int Header = 58, Nonce = 12, Tag = 16, Prefix = 4, MaxPayload = 1000000;
        const int MaxBlob = Prefix + Nonce + Tag + Header + 128 + MaxPayload;
        static readonly byte[] Magic = { 0x44, 0x50, 0x43, 0x31 };
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        readonly IAccountPendingKey _keys;
        readonly IAtomicPendingBlobStore _blobs;
        readonly IPendingPayloadValidator _validator;

        public EncryptedPendingStore(IAccountPendingKey keys, IAtomicPendingBlobStore blobs, IPendingPayloadValidator validator)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _blobs = blobs ?? throw new ArgumentNullException(nameof(blobs));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        }

        static void CheckUid(string uid)
        {
            if (!Guid.TryParseExact(uid, "D", out var id) || id == Guid.Empty || id.ToString("D") != uid)
                throw new ArgumentException("Verified canonical UID required");
        }

        static byte[] Aad(string uid) => Utf8.GetBytes("dravio:local-pending:DPC1:" + uid);
        static void Wipe(byte[] bytes)
        {
            if (bytes != null) CryptographicOperations.ZeroMemory(bytes);
        }

        void Validate(string endpoint, byte[] payload)
        {
            var copy = (byte[])payload.Clone();
            try { _validator.Validate(endpoint, copy); }
            finally { Wipe(copy); }
        }

        byte[] Seal(PendingCommand command)
        {
            CheckUid(command.Uid);
            byte[] payload = command.CopyPayload(), plain = null;
            try
            {
                _keys.RequireExisting(command.Uid);
                Validate(command.Endpoint, payload);
                var endpoint = Utf8.GetBytes(command.Endpoint);
                if (endpoint.Length == 0 || endpoint.Length > 128 || payload.Length == 0 || payload.Length > MaxPayload)
                    throw new FormatException("Pending bounds");
                plain = new byte[checked(Header + endpoint.Length + payload.Length)];
                Utf8.GetBytes(command.RequestId).CopyTo(plain, 0);
                BinaryPrimitives.WriteInt64LittleEndian(plain.AsSpan(36, 8), command.ConfigVersion);
                BinaryPrimitives.WriteInt64LittleEndian(plain.AsSpan(44, 8), command.ExpectedRevision);
                BinaryPrimitives.WriteUInt16LittleEndian(plain.AsSpan(52, 2), (ushort)endpoint.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(plain.AsSpan(54, 4), (uint)payload.Length);
                endpoint.CopyTo(plain, Header);
                payload.CopyTo(plain, Header + endpoint.Length);
                var nonce = new byte[Nonce];
                var tag = new byte[Tag];
                var ciphertext = new byte[plain.Length];
                _keys.Encrypt(command.Uid, plain, Aad(command.Uid), nonce, ciphertext, tag);
                var blob = new byte[Prefix + Nonce + Tag + ciphertext.Length];
                Magic.CopyTo(blob, 0);
                nonce.CopyTo(blob, Prefix);
                tag.CopyTo(blob, Prefix + Nonce);
                ciphertext.CopyTo(blob, Prefix + Nonce + Tag);
                return blob;
            }
            finally { Wipe(payload); Wipe(plain); }
        }

        PendingCommand Open(string uid, byte[] blob)
        {
            CheckUid(uid);
            if (blob == null || blob.Length < Prefix + Nonce + Tag + Header + 2 ||
                blob.Length > MaxBlob || !blob.AsSpan(0, Prefix).SequenceEqual(Magic))
                throw new CryptographicException("Invalid pending blob");
            byte[] payload = null;
            var plain = new byte[blob.Length - Prefix - Nonce - Tag];
            try
            {
                _keys.RequireExisting(uid);
                _keys.Decrypt(uid, blob.AsSpan(Prefix, Nonce).ToArray(),
                    blob.AsSpan(Prefix + Nonce + Tag).ToArray(), blob.AsSpan(Prefix + Nonce, Tag).ToArray(), Aad(uid), plain);
                var endpointLength = BinaryPrimitives.ReadUInt16LittleEndian(plain.AsSpan(52, 2));
                var payloadLength = BinaryPrimitives.ReadUInt32LittleEndian(plain.AsSpan(54, 4));
                if (endpointLength == 0 || endpointLength > 128 || payloadLength == 0 || payloadLength > MaxPayload ||
                    (long)Header + endpointLength + payloadLength != plain.Length)
                    throw new FormatException("Invalid pending framing");
                var request = Utf8.GetString(plain, 0, 36);
                long config = BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(36, 8));
                long revision = BinaryPrimitives.ReadInt64LittleEndian(plain.AsSpan(44, 8));
                var endpoint = Utf8.GetString(plain, Header, endpointLength);
                payload = plain.AsSpan(Header + endpointLength, (int)payloadLength).ToArray();
                Validate(endpoint, payload);
                return new PendingCommand(uid, request, endpoint, config, revision, payload);
            }
            finally { Wipe(payload); Wipe(plain); }
        }

        public PendingCommand Load(string uid)
        {
            CheckUid(uid);
            // Even an empty slot is not permission to generate/replace a key.
            _keys.RequireExisting(uid);
            var blob = _blobs.Read(uid, Slot);
            return blob == null ? null : Open(uid, blob);
        }

        public void Save(PendingCommand command)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            var blob = Seal(command);
            if (!_blobs.TryCreate(command.Uid, Slot, blob))
                throw new InvalidOperationException("Pending write not confirmed");
        }

        public void Delete(string uid, string requestId)
        {
            CheckUid(uid);
            var blob = _blobs.Read(uid, Slot) ?? throw new InvalidOperationException("Pending command absent");
            var command = Open(uid, blob);
            if (command.RequestId != requestId) throw new InvalidOperationException("Pending identity mismatch");
            if (!_blobs.TryDelete(uid, Slot, blob))
                throw new InvalidOperationException("Pending deletion not confirmed");
        }
    }
}
