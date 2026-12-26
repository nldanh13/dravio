using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace WingsToLight.IslandServer
{
    // The server owns the directory for the whole session. Keep the lock on a
    // separate file because replacing the snapshot changes its file identity.
    internal sealed class IslandStore : IDisposable
    {
        const int Limit = 32 * 1024 * 1024;
        const int Header = 8 + SHA256.HashSizeInBytes;
        const uint Magic = 0x31495344; // DSI1 (little endian), storage format v1
        readonly string _save, _backup, _staging;
        readonly FileStream _lease;
        readonly object _gate = new object();

        internal IslandStore(string directory)
        {
            string root = Path.GetFullPath(directory);
            _save = Path.Combine(root, "island.sav");
            _backup = Path.Combine(root, "island.bak");
            _staging = Path.Combine(root, "island.tmp");
            try
            {
                Directory.CreateDirectory(root);
                _lease = new FileStream(Path.Combine(root, "island.lock"), FileMode.OpenOrCreate,
                    FileAccess.ReadWrite, FileShare.None);
            }
            catch (UnauthorizedAccessException ex) { throw new IOException("Island directory unavailable.", ex); }
        }

        internal byte[] Load()
        {
            lock (_gate)
            {
                try { return ReadSnapshot(); }
                catch (UnauthorizedAccessException ex) { throw new IOException("Cannot read the island.", ex); }
            }
        }

        byte[] ReadSnapshot()
        {
            ObjectDisposedException.ThrowIf(!_lease.CanRead, this);
            FileStream input;
            try { input = File.OpenRead(_save); }
            catch (FileNotFoundException)
            {
                // A missing primary is not a new player if there has ever
                // been a commit. An older backup requires explicit recovery.
                if (_lease.Length == 0)
                {
                    try { File.GetAttributes(_backup); }
                    catch (FileNotFoundException) { return null; }
                }
                throw new InvalidDataException("Island save is missing. Preserve the backup for recovery.");
            }
            using (input)
            {
                Span<byte> header = stackalloc byte[Header];
                input.ReadExactly(header);
                int count = BinaryPrimitives.ReadInt32LittleEndian(header[4..]);
                if (BinaryPrimitives.ReadUInt32LittleEndian(header) != Magic ||
                    count <= 0 || count > Limit || input.Length != Header + count)
                    throw new InvalidDataException("Unsupported or damaged island save.");
                var payload = new byte[count];
                input.ReadExactly(payload);
                if (!header[8..].SequenceEqual(SHA256.HashData(payload)))
                    throw new InvalidDataException("Damaged island save.");
                MarkInitialized();
                return payload;
            }
        }

        void MarkInitialized()
        {
            if (_lease.Length != 0) return;
            _lease.WriteByte(1);
            _lease.Flush(true);
        }

        internal void Commit(byte[] payload)
        {
            if (payload == null || payload.Length == 0 || payload.Length > Limit)
                throw new InvalidDataException("Island payload is outside the allowed size.");
            lock (_gate)
            {
                try
                {
                    // Check again before replacing: never rotate a damaged
                    // primary over the last known good recovery copy.
                    byte[] previous = ReadSnapshot();
                    if (previous != null && OperatingSystem.IsWindows())
                    {
                        // ReplaceFile with a backup can move the old primary out of
                        // the way before installing the new one. Publish a separate
                        // verified backup first, then perform one same-volume rename.
                        // An interrupted write leaves only an uncommitted island.tmp.
                        Stage(previous);
                        File.Move(_staging, _backup, overwrite: true);
                    }
                    Stage(payload);
                    if (previous == null) File.Move(_staging, _save);
                    else if (OperatingSystem.IsWindows()) File.Move(_staging, _save, overwrite: true);
                    else File.Replace(_staging, _save, _backup);
                    MarkInitialized();
                }
                catch (UnauthorizedAccessException ex) { throw new IOException("Cannot write the island.", ex); }
            }
        }

        void Stage(byte[] payload)
        {
            Span<byte> header = stackalloc byte[Header];
            BinaryPrimitives.WriteUInt32LittleEndian(header, Magic);
            BinaryPrimitives.WriteInt32LittleEndian(header[4..], payload.Length);
            SHA256.HashData(payload, header[8..]);

            // A staging file left by a killed process was never committed.
            File.Delete(_staging);
            using (var output = new FileStream(_staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(header);
                output.Write(payload);
                output.Flush(true);
            }
        }

        public void Dispose()
        {
            lock (_gate) _lease.Dispose();
        }
    }
}
