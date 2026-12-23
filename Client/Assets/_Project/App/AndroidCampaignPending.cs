#if UNITY_ANDROID && !UNITY_EDITOR && DRAVIO_ANDROID_STAGING
using System;
using System.Security.Cryptography;
using Dravio.Core.Network;
using Dravio.Domain.State;

namespace Dravio.App
{
    // Reuse the native CAS/no-backup store, in a distinct realm from VS1.
    // All calls (including startup recovery) run on the Unity main thread.
    internal sealed class AndroidCampaignPending : ICampaignPendingProtector, ICampaignPendingRecord
    {
        const string Slot = "pending-command-v1";
        readonly AndroidTransportConfiguration _config;
        readonly string _uid, _nativeUid;

        internal AndroidCampaignPending(AndroidTransportConfiguration configuration, string uid)
        {
            _config = configuration;
            _uid = uid;
            _nativeUid = Guid.ParseExact(uid, "N").ToString("D");
            using var vault = OpenVault();
            vault.ProvisionForVerifiedAccount(_nativeUid);
        }

        AndroidKeystorePendingVault OpenVault() => new AndroidKeystorePendingVault(_config);
        void Check(string uid) { if (uid != _uid) throw new CryptographicException("Pending account mismatch"); }

        public byte[] Read(string uid)
        {
            Check(uid);
            using var vault = OpenVault();
            vault.RequireExisting(_nativeUid);
            return vault.Read(_nativeUid, Slot);
        }

        public bool TryCreate(string uid, byte[] ciphertext)
        {
            Check(uid);
            using var vault = OpenVault();
            return vault.TryCreate(_nativeUid, Slot, ciphertext);
        }

        public bool TryDelete(string uid, byte[] ciphertext)
        {
            Check(uid);
            using var vault = OpenVault();
            return vault.TryDelete(_nativeUid, Slot, ciphertext);
        }

        public byte[] Protect(byte[] bytes, byte[] binding)
        {
            using var vault = OpenVault();
            var nonce = new byte[12]; var cipher = new byte[bytes.Length]; var tag = new byte[16];
            vault.Encrypt(_nativeUid, bytes, binding, nonce, cipher, tag);
            var packet = new byte[28 + cipher.Length];
            Buffer.BlockCopy(nonce, 0, packet, 0, 12);
            Buffer.BlockCopy(cipher, 0, packet, 12, cipher.Length);
            Buffer.BlockCopy(tag, 0, packet, 12 + cipher.Length, 16);
            return packet;
        }

        public byte[] Open(byte[] bytes, byte[] binding)
        {
            if (bytes == null || bytes.Length <= 28 || bytes.Length > 65536)
                throw new CryptographicException("Invalid pending packet");
            using var vault = OpenVault();
            var nonce = new byte[12]; var cipher = new byte[bytes.Length - 28]; var tag = new byte[16];
            Buffer.BlockCopy(bytes, 0, nonce, 0, 12);
            Buffer.BlockCopy(bytes, 12, cipher, 0, cipher.Length);
            Buffer.BlockCopy(bytes, 12 + cipher.Length, tag, 0, 16);
            var plain = new byte[cipher.Length];
            vault.Decrypt(_nativeUid, nonce, cipher, tag, binding, plain);
            return plain;
        }
    }
}
#endif
