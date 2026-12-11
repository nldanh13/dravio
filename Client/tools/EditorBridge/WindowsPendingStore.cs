using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Windows Editor candidate: current-user DPAPI and account-bound entropy.
    // No PlayerPrefs, plaintext, or ephemeral fallback on unsupported platforms.
    // Lock held for the whole session; atomically publish the sealed record.
    public sealed class WindowsPendingStore : IPendingCommandStore, IDisposable
    {
        readonly string uid, path;
        readonly FileStream lease;
        readonly SliceCodec codec;
        bool disposed;
        public WindowsPendingStore(string uid, SliceCodec codec)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException("Editor pending store requires Windows DPAPI");
            if (!Guid.TryParseExact(uid, "D", out var id) || id == Guid.Empty || id.ToString("D") != uid)
                throw new ArgumentException("Canonical verified UID required");
            this.uid = uid; this.codec = codec;
            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(baseDir)) throw new IOException("Pending directory unavailable");
            string dir = Path.Combine(baseDir, "Dravio", "EditorPending");
            Directory.CreateDirectory(dir);
            for (string? p = dir; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p))
                if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0) throw new IOException("Unsafe pending directory");
            path = Path.Combine(dir, uid + ".sealed");
            var lockPath = Path.Combine(dir, uid + ".lock");
            CheckFile(lockPath);
            lease = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        static void CheckFile(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unsafe pending path");
            }
            catch (FileNotFoundException) { }
        }
        void Check(string account)
        {
            if (disposed || account != uid) throw new InvalidOperationException("Pending binding unavailable");
            CheckFile(path);
        }
        public PendingCommand Load(string account)
        {
            Check(account);
            byte[] sealedBytes;
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (file.Length < 1 || file.Length > 1500000) throw new FormatException("Invalid sealed length");
                sealedBytes = new byte[(int)file.Length];
                int offset = 0;
                while (offset < sealedBytes.Length)
                {
                    int n = file.Read(sealedBytes, offset, sealedBytes.Length - offset);
                    if (n == 0) throw new IOException("Truncated sealed record");
                    offset += n;
                }
            }
            catch (FileNotFoundException) { return null!; }
            byte[] raw = Protect(sealedBytes, false);
            try
            {
                var j = SliceCodec.Raw(raw);
                var endpoint = j.GetProperty("endpoint").GetString()!;
                byte[] payload = Convert.FromBase64String(j.GetProperty("payload").GetString()!);
                try
                {
                    codec.ValidatePayload(endpoint, payload);
                    return new PendingCommand(uid, j.GetProperty("id").GetString()!, endpoint,
                        j.GetProperty("config").GetInt64(), j.GetProperty("revision").GetInt64(), payload);
                }
                finally { Array.Clear(payload, 0, payload.Length); }
            }
            finally { Array.Clear(raw, 0, raw.Length); }
        }
        public void Save(PendingCommand command)
        {
            Check(command.Uid);
            var payload = command.CopyPayload();
            byte[]? raw = null;
            try
            {
                codec.ValidatePayload(command.Endpoint, payload);
                raw = JsonSerializer.SerializeToUtf8Bytes(new { id = command.RequestId,
                    endpoint = command.Endpoint, config = command.ConfigVersion,
                    revision = command.ExpectedRevision, payload = Convert.ToBase64String(payload) });
                var sealedBytes = Protect(raw, true);
                string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                        4096, FileOptions.WriteThrough))
                    { f.Write(sealedBytes, 0, sealedBytes.Length); f.Flush(true); }
                    // No overwrite. WRITE_THROUGH waits for the move; a crash
                    // before publication leaves no admitted command.
                    if (!MoveFileEx(temp, path, 8)) throw new IOException("Pending publication failed");
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
            finally
            {
                Array.Clear(payload, 0, payload.Length);
                if (raw != null) Array.Clear(raw, 0, raw.Length);
            }
        }
        public void Delete(string account, string requestId)
        {
            Check(account);
            var cmd = Load(account);
            if (cmd == null || cmd.RequestId != requestId) throw new InvalidOperationException("Pending identity mismatch");
            File.Delete(path);
            // Read must prove absence; inaccessible/corrupt is not absence.
            if (Load(account) != null) throw new IOException("Pending deletion not confirmed");
        }
        public void Dispose() { if (!disposed) { disposed = true; lease.Dispose(); } }

        [StructLayout(LayoutKind.Sequential)]
        struct Blob { public int Length; public IntPtr Data; }
        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CryptProtectData(ref Blob input, string? description, ref Blob entropy,
            IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CryptUnprotectData(ref Blob input, IntPtr description, ref Blob entropy,
            IntPtr reserved, IntPtr prompt, int flags, out Blob output);
        [DllImport("kernel32.dll")]
        static extern IntPtr LocalFree(IntPtr ptr);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool MoveFileEx(string existing, string destination, int flags);
        static Blob Allocate(byte[] bytes)
        {
            var b = new Blob { Length = bytes.Length, Data = Marshal.AllocHGlobal(bytes.Length) };
            Marshal.Copy(bytes, 0, b.Data, bytes.Length);
            return b;
        }
        static void Wipe(Blob b)
        { if (b.Data != IntPtr.Zero) for (int i = 0; i < b.Length; i++) Marshal.WriteByte(b.Data, i, 0); }
        byte[] Protect(byte[] bytes, bool encrypt)
        {
            var input = Allocate(bytes);
            var entropy = Allocate(Encoding.UTF8.GetBytes("Dravio:disposable-editor:pending-v1:" + uid));
            Blob output = default;
            try
            {
                bool ok = encrypt
                    ? CryptProtectData(ref input, null, ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output)
                    : CryptUnprotectData(ref input, IntPtr.Zero, ref entropy, IntPtr.Zero, IntPtr.Zero, 1, out output);
                if (!ok || output.Length <= 0 || output.Length > 1500000)
                    throw new IOException("Protected pending storage unavailable");
                var result = new byte[output.Length];
                Marshal.Copy(output.Data, result, 0, result.Length);
                return result;
            }
            finally
            {
                Wipe(input); Marshal.FreeHGlobal(input.Data);
                Wipe(entropy); Marshal.FreeHGlobal(entropy.Data);
                if (output.Data != IntPtr.Zero) { Wipe(output); LocalFree(output.Data); }
            }
        }
    }
}
