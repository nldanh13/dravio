using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Dravio.Domain.State;

namespace Dravio.IslandServer
{
    // One private Colyseus room owns this process. Only the gateway supplies
    // the profile path. IslandSession still owns its lease, clock and commits.
    internal static class RoomWorker
    {
        const byte Reply = 2, Push = 3;
        const int RequestLimit = 24 * 1024, ResponseLimit = 34 * 1024 * 1024;
        // An idle push every 20 s keeps carrier NAT mappings alive without holding
        // the phone radio awake. Watchdogs: host 30 s (worker.mjs), client 35 s.
        const int TickMs = 1000, HeartbeatMs = 20000;

        sealed class InvalidFrame : Exception { }

        internal static int Run(string directory, Stream input, Stream output, bool p1Only = false)
        {
            byte tag = Reply;
            try
            {
                var request = Read(input);
                if (request == null) return 0;
                if (!request.IsRead) throw new InvalidFrame();
                using var session = new IslandSession(directory, () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    expeditions: p1Only ? false : null, survival: p1Only ? false : null,
                    research: p1Only ? false : null, decorations: p1Only ? false : null, genetics: p1Only ? false : null,
                        story: p1Only ? false : null, evolution: p1Only ? false : null, achievements: p1Only ? false : null, events: p1Only ? false : null, forge: p1Only ? false : null, scrolls: p1Only ? false : null, weekly: p1Only ? false : null, festivals: p1Only ? false : null, layouts: p1Only ? false : null, mastery: p1Only ? false : null, statuses: p1Only ? false : null, secondForms: p1Only ? false : null, history: p1Only ? false : null, skillSets: p1Only ? false : null, memories: p1Only ? false : null);
                var projection = p1Only ? null : RealmProjection.ForWorker(directory);
                var tick = new IslandRequest();
                var idle = new Stopwatch();
                while (request != null)
                {
                    var current = session.Handle(request);
                    projection?.Publish(current);
                    Write(output, Reply, current);
                    idle.Restart();
                    // The session reuses its IslandState, so compare scalar values
                    // captured before advancing it, never two live state references.
                    long revision = current.State.Revision, saved = current.SavedAt, now = current.Now;

                    // Console input can block even on an async read. Only this
                    // one-frame reader runs in the background. The owning thread
                    // serializes commands, time settlement and every stdout frame.
                    var pending = Task.Run(() => Read(input));
                    Task[] waits = { pending };
                    tag = Push;
                    while (Task.WaitAny(waits, TickMs) == -1)
                    {
                        var next = session.Handle(tick);
                        bool due = next.State.Jobs.Exists(j => j.Kind == JobKind.Incubate &&
                            j.EndAt > now && j.EndAt <= next.Now);
                        now = next.Now;
                        if (!due && next.State.Revision == revision && next.SavedAt == saved &&
                            idle.ElapsedMilliseconds < HeartbeatMs) continue;

                        projection?.Publish(next);
                        Write(output, Push, next);
                        revision = next.State.Revision;
                        saved = next.SavedAt;
                        idle.Restart();
                    }
                    tag = Reply;
                    request = pending.GetAwaiter().GetResult();
                }
                return 0;
            }
            catch (Exception e)
            {
                string error = e is InvalidFrame ? "INVALID_REQUEST" : Program.ErrorCode(e);
                try { Write(output, tag, new IslandReply { Error = error }); }
                catch (IOException) { }
                return 1;
            }
        }

        static IslandRequest Read(Stream input)
        {
            try
            {
                Span<byte> header = stackalloc byte[4];
                int first = input.Read(header);
                if (first == 0) return null; // EOF between frames closes the lease.
                input.ReadExactly(header[first..]);
                int length = BinaryPrimitives.ReadInt32LittleEndian(header);
                if (length <= 0 || length > RequestLimit) throw new InvalidFrame();
                var bytes = new byte[length];
                input.ReadExactly(bytes);
                using var frame = new MemoryStream(bytes, false);
                var request = IslandRequest.Read(frame);
                if (frame.Position != length) throw new InvalidFrame();
                return request;
            }
            catch (Exception e) when (e is EndOfStreamException or InvalidDataException or DecoderFallbackException)
            {
                throw new InvalidFrame();
            }
        }

        static void Write(Stream output, byte tag, IslandReply reply)
        {
            using var frame = new MemoryStream();
            frame.Position = 5; // little-endian length includes the tag, excludes the length itself
            reply.Write(frame);
            int size = checked((int)frame.Length);
            if (size - 4 >= ResponseLimit) throw new InvalidDataException();
            var bytes = frame.GetBuffer();
            BinaryPrimitives.WriteInt32LittleEndian(bytes, size - 4);
            bytes[4] = tag;
            output.Write(bytes, 0, size);
            output.Flush();
        }
    }
}
