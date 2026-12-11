#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Security.Cryptography;
using System.Threading;
using Dravio.Core.Network;
using UnityEngine;

namespace Dravio.App
{
    /// <summary>IL2CPP candidate using Android's JCA AES/GCM via JNI, not
    /// System.Security.Cryptography.AesGcm on Unity. No raw key crosses JNI.
    /// All operations are on the owning main thread, like SessionBarrier.</summary>
    public sealed class AndroidKeystorePendingVault : IAndroidPendingVault
    {
        readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        readonly AndroidJavaObject _native;
        bool _disposed;

        public AndroidKeystorePendingVault(AndroidTransportConfiguration configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _native = new AndroidJavaObject("com.dravio.pending.DravioPendingVault", activity, configuration.VaultRealm);
            }
            catch (Exception) { throw new CryptographicException("Android pending vault unavailable"); }
        }

        void Check()
        {
            if (_disposed || Thread.CurrentThread.ManagedThreadId != _thread)
                throw new InvalidOperationException("Pending vault not on owning thread");
        }

        static sbyte[] Signed(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            var signed = new sbyte[bytes.Length];
            Buffer.BlockCopy(bytes, 0, signed, 0, bytes.Length);
            return signed;
        }

        static byte[] Unsigned(sbyte[] signed)
        {
            if (signed == null) throw new CryptographicException("Invalid JNI result");
            var bytes = new byte[signed.Length];
            Buffer.BlockCopy(signed, 0, bytes, 0, signed.Length);
            return bytes;
        }

        static void Wipe(sbyte[] bytes) { if (bytes != null) Array.Clear(bytes, 0, bytes.Length); }

        void Call(string method, string uid)
        {
            Check();
            try { _native.Call(method, uid); }
            catch (Exception) { throw new CryptographicException("Android pending vault operation failed"); }
        }

        public void ProvisionForVerifiedAccount(string uid) => Call("provisionForVerifiedAccount", uid);
        public void RequireExisting(string uid) => Call("requireExisting", uid);

        public void Encrypt(string uid, byte[] plaintext, byte[] aad, byte[] nonce, byte[] ciphertext, byte[] tag)
        {
            Check();
            if (nonce.Length != 12 || tag.Length != 16 || ciphertext.Length != plaintext.Length)
                throw new CryptographicException("Invalid GCM buffers");
            sbyte[] plain = Signed(plaintext), associated = Signed(aad), packet = null;
            try
            {
                packet = _native.Call<sbyte[]>("encrypt", uid, plain, associated);
                if (packet == null || packet.Length != 12 + ciphertext.Length + 16)
                    throw new CryptographicException("Invalid GCM packet");
                Buffer.BlockCopy(packet, 0, nonce, 0, 12);
                Buffer.BlockCopy(packet, 12, ciphertext, 0, ciphertext.Length);
                Buffer.BlockCopy(packet, 12 + ciphertext.Length, tag, 0, 16);
            }
            catch (Exception) { throw new CryptographicException("Android GCM seal failed"); }
            finally { Wipe(plain); Wipe(associated); Wipe(packet); }
        }

        public void Decrypt(string uid, byte[] nonce, byte[] ciphertext, byte[] tag, byte[] aad, byte[] plaintext)
        {
            Check();
            if (nonce.Length != 12 || tag.Length != 16 || ciphertext.Length != plaintext.Length)
                throw new CryptographicException("Invalid GCM buffers");
            sbyte[] plain = null;
            try
            {
                plain = _native.Call<sbyte[]>("decrypt", uid, Signed(nonce), Signed(ciphertext), Signed(tag), Signed(aad));
                if (plain == null || plain.Length != plaintext.Length) throw new CryptographicException("Invalid plaintext result");
                Buffer.BlockCopy(plain, 0, plaintext, 0, plain.Length);
            }
            catch (Exception) { throw new CryptographicException("Android GCM authentication failed"); }
            finally { Wipe(plain); }
        }

        public byte[] Read(string uid, string slot)
        {
            Check();
            try
            {
                var value = Unsigned(_native.Call<sbyte[]>("read", uid, slot));
                return value.Length == 0 ? null : value;
            }
            catch (Exception) { throw new CryptographicException("Android pending read failed"); }
        }

        public bool TryCreate(string uid, string slot, byte[] ciphertext)
        {
            Check();
            try { return _native.Call<bool>("tryCreate", uid, slot, Signed(ciphertext)); }
            catch (Exception) { throw new CryptographicException("Android pending publication failed"); }
        }

        public bool TryDelete(string uid, string slot, byte[] expectedCiphertext)
        {
            Check();
            try { return _native.Call<bool>("tryDelete", uid, slot, Signed(expectedCiphertext)); }
            catch (Exception) { throw new CryptographicException("Android pending deletion failed"); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            Check();
            _disposed = true;
            _native.Dispose();
        }
    }
}
#endif
