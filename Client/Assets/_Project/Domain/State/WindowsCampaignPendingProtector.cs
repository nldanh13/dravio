#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || NET8_0
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Dravio.Domain.State
{
    // Windows DPAPI, CurrentUser scope. No app-owned key, plaintext fallback,
    // prompt or machine-wide decryption; optional entropy binds UID and realm.
    public sealed class WindowsCampaignPendingProtector : ICampaignPendingProtector
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Blob
        {
            public int Size;
            public IntPtr Data;
        }

        const uint NoUi = 1;
        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CryptProtectData(ref Blob input, string description, ref Blob entropy,
            IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CryptUnprotectData(ref Blob input, IntPtr description, ref Blob entropy,
            IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr memory);

        static byte[] Transform(byte[] bytes, byte[] binding, bool protect)
        {
            if (bytes == null || bytes.Length == 0 || binding == null || binding.Length != 32)
                throw new CryptographicException("Invalid pending data");
            GCHandle a = default, b = default;
            Blob output = default;
            try
            {
                a = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                b = GCHandle.Alloc(binding, GCHandleType.Pinned);
                var input = new Blob { Size = bytes.Length, Data = a.AddrOfPinnedObject() };
                var entropy = new Blob { Size = binding.Length, Data = b.AddrOfPinnedObject() };
                bool ok = protect
                    ? CryptProtectData(ref input, null, ref entropy, IntPtr.Zero, IntPtr.Zero, NoUi, out output)
                    : CryptUnprotectData(ref input, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, NoUi, out output);
                if (!ok || output.Size <= 0 || output.Size > 65536 || output.Data == IntPtr.Zero)
                    throw new CryptographicException("Pending data unavailable");
                var result = new byte[output.Size];
                Marshal.Copy(output.Data, result, 0, result.Length);
                return result;
            }
            finally
            {
                if (output.Data != IntPtr.Zero)
                {
                    if (output.Size > 0 && output.Size <= 65536)
                        for (int i = 0; i < output.Size; i++) Marshal.WriteByte(output.Data, i, 0);
                    LocalFree(output.Data);
                }
                if (a.IsAllocated) a.Free();
                if (b.IsAllocated) b.Free();
            }
        }

        public byte[] Protect(byte[] bytes, byte[] binding) => Transform(bytes, binding, true);
        public byte[] Open(byte[] bytes, byte[] binding) => Transform(bytes, binding, false);
    }
}
#endif
