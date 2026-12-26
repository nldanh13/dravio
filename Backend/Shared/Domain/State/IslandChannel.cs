using System;
using System.IO;
using System.Text;
using WingsToLight.Domain.Fixtures;

namespace WingsToLight.Domain.State
{
    // Private parent/child pipes for one desktop profile. No socket, listener,
    // credentials, network routing, client clock or client-supplied save image.
    public sealed class IslandRequest
    {
        public long Sequence;
        public string Id, Endpoint, Target, Payload, Uid;
        public bool IsRead => Id == null && Endpoint == null && Sequence == 0 &&
            Target == null && Payload == null && Uid == null;

        public void Write(Stream output)
        {
            using var w = IslandPipe.Writer(output);
            w.Write(IslandPipe.Request);
            w.Write(Sequence);
            IslandPipe.Put(w, Id, 64);
            IslandPipe.Put(w, Uid, 128);
            IslandPipe.Put(w, Endpoint, 128);
            IslandPipe.Put(w, Target, 512);
            IslandPipe.Put(w, Payload, 16384);
            w.Flush();
        }

        public static IslandRequest Read(Stream input)
        {
            using var r = IslandPipe.Reader(input);
            if (r.ReadInt32() != IslandPipe.Request) throw new InvalidDataException();
            return new IslandRequest
            {
                Sequence = r.ReadInt64(), Id = IslandPipe.Get(r, 64), Uid = IslandPipe.Get(r, 128),
                Endpoint = IslandPipe.Get(r, 128), Target = IslandPipe.Get(r, 512), Payload = IslandPipe.Get(r, 16384),
            };
        }
    }

    public sealed class IslandReply
    {
        public IslandState State;
        public FakeReceipt Receipt;
        public long Now, SavedAt, LastVisitAt, Sequence;
        public int FinishedWhileAway, GrownWhileAway;
        public string Error;
        // The first reply on every pipe (including reconnects) and battle
        // receipts carry the archive. Routine one-second polls reuse it.
        internal bool OmitBattleHistory { get; set; }

        public void Write(Stream output)
        {
            // Encode before writing any bytes. A broken pipe never changes a committed result.
            var state = Error == null ? IslandSnapshotCodec.EncodeView(State, !OmitBattleHistory) : null;
            var receipt = Receipt == null ? null : IslandSnapshotCodec.EncodeViewReceipt(Receipt);
            using var w = IslandPipe.Writer(output);
            w.Write(IslandPipe.Response);
            IslandPipe.Put(w, Error, 128);
            if (Error != null) return;
            w.Write(Now);
            w.Write(SavedAt);
            w.Write(LastVisitAt);
            w.Write(Sequence);
            w.Write(FinishedWhileAway);
            w.Write(GrownWhileAway);
            IslandPipe.PutBytes(w, state);
            IslandPipe.PutBytes(w, receipt);
            w.Flush();
        }

        public static IslandReply Read(Stream input)
        {
            using var r = IslandPipe.Reader(input);
            if (r.ReadInt32() != IslandPipe.Response) throw new InvalidDataException();
            var reply = new IslandReply { Error = IslandPipe.Get(r, 128) };
            if (reply.Error != null) return reply;
            reply.Now = r.ReadInt64();
            reply.SavedAt = r.ReadInt64();
            reply.LastVisitAt = r.ReadInt64();
            reply.Sequence = r.ReadInt64();
            reply.FinishedWhileAway = r.ReadInt32();
            reply.GrownWhileAway = r.ReadInt32();
            if (reply.FinishedWhileAway < 0 || reply.GrownWhileAway < 0) throw new InvalidDataException();
            if (reply.Now < 1 || reply.SavedAt > reply.Now || reply.SavedAt < 1 ||
                reply.LastVisitAt < 0 || reply.LastVisitAt > reply.Now || reply.Sequence < 0)
                throw new InvalidDataException();
            reply.State = IslandSnapshotCodec.DecodeView(IslandPipe.Bytes(r) ?? throw new InvalidDataException());
            var result = IslandPipe.Bytes(r);
            if (result != null) reply.Receipt = IslandSnapshotCodec.DecodeViewReceipt(result);
            return reply;
        }
    }

    internal static class IslandPipe
    {
        internal const int Request = 0x01435244, Response = 0x01535244;
        const int BlobLimit = 16 * 1024 * 1024;
        static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        internal static BinaryWriter Writer(Stream s) => new BinaryWriter(s, Utf8, true);
        internal static BinaryReader Reader(Stream s) => new BinaryReader(s, Utf8, true);
        internal static void Put(BinaryWriter w, string value, int max)
        {
            if (value != null && Utf8.GetByteCount(value) > max) throw new InvalidDataException();
            PutBytes(w, value == null ? null : Utf8.GetBytes(value));
        }
        internal static string Get(BinaryReader r, int max)
        {
            var bytes = Bytes(r, max);
            return bytes == null ? null : Utf8.GetString(bytes);
        }
        internal static void PutBytes(BinaryWriter w, byte[] bytes)
        {
            if (bytes == null) { w.Write(-1); return; }
            if (bytes.Length > BlobLimit) throw new InvalidDataException();
            w.Write(bytes.Length);
            w.Write(bytes);
        }
        internal static byte[] Bytes(BinaryReader r, int max = BlobLimit)
        {
            int length = r.ReadInt32();
            if (length == -1) return null;
            if (length < 0 || length > max) throw new InvalidDataException();
            var bytes = r.ReadBytes(length);
            if (bytes.Length != length) throw new EndOfStreamException();
            return bytes;
        }
    }
}
