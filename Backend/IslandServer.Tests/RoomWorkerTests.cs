using System.Buffers.Binary;
using Dravio.Domain.State;

namespace Dravio.IslandServer.Tests;

internal static class RoomWorkerTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static byte[] Frame(IslandRequest request, bool trailing = false)
    {
        using var buffer = new MemoryStream();
        buffer.Position = 4;
        request.Write(buffer);
        if (trailing) buffer.WriteByte(0);
        var frame = buffer.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(frame, frame.Length - 4);
        return frame;
    }

    static IslandReply[] Exchange(string directory, int exit, params byte[][] frames)
    {
        return ExchangeProfile(directory, exit, false, frames);
    }

    static IslandReply[] ExchangeProfile(string directory, int exit, bool p1Only, params byte[][] frames)
    {
        using var input = new MemoryStream(frames.SelectMany(f => f).ToArray(), false);
        using var output = new MemoryStream();
        Require(RoomWorker.Run(directory, input, output, p1Only) == exit, "Room worker exit status");
        output.Position = 0;
        using var reader = new BinaryReader(output);
        var replies = new List<IslandReply>();
        while (output.Position < output.Length)
        {
            int length = reader.ReadInt32();
            long end = output.Position + length;
            Require(length > 1 && length < 34 * 1024 * 1024 && reader.ReadByte() == 2, "Reply header");
            replies.Add(IslandReply.Read(output));
            Require(output.Position == end, "Reply length");
        }
        return replies.ToArray();
    }

    internal static void Run(string root)
    {
        var directory = Path.Combine(root, "room");
        byte[] read = Frame(new IslandRequest());
        Require(Exchange(directory, 0).Length == 0, "No data before handshake");
        var tooLarge = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(tooLarge, 24 * 1024 + 1);
        foreach (var bad in new[] { read[..2], read[..^1], new byte[4], tooLarge,
            Frame(new IslandRequest(), true), Frame(new IslandRequest { Sequence = 1 }) })
            Require(Exchange(directory, 1, bad).Single().Error == "INVALID_REQUEST", "Accepted invalid opening");
        Require(!Directory.Exists(directory), "Invalid opening acquired a profile");

        var first = Exchange(directory, 0, read).Single();
        using (var lease = new IslandSession(directory, () => first.Now))
            Require(Exchange(directory, 1, read).Single().Error == "SAVE_UNAVAILABLE", "Room takeover");

        var intro = new IslandRequest
        {
            Sequence = first.Sequence + 1, Id = Guid.NewGuid().ToString("N"), Uid = first.State.Account.Uid,
            Endpoint = "intro.complete_or_skip", Payload = "mode=skip"
        };
        var malformed = Exchange(directory, 1, read, Frame(intro, true));
        Require(malformed.Length == 2 && malformed[1].Error == "INVALID_REQUEST", "Trailing command bytes");
        var recovered = Exchange(directory, 0, read, Frame(intro), Frame(intro));
        Require(recovered.Length == 3 && recovered[0].Sequence == first.Sequence &&
            recovered.Skip(1).All(r => r.Sequence == intro.Sequence && r.Receipt?.Accepted == true &&
                r.Receipt.RequestId == intro.Id), "Uncommitted command or duplicate on retry");
        var resumed = Exchange(directory, 0, read).Single();
        Require(resumed.Sequence == intro.Sequence && resumed.State.Account.Uid == intro.Uid,
            "EOF did not release the original island");
        var oldFlights = Environment.GetEnvironmentVariable("DRAVIO_EXPEDITIONS");
        var oldCore = Environment.GetEnvironmentVariable("DRAVIO_SURVIVAL");
        try
        {
            Environment.SetEnvironmentVariable("DRAVIO_EXPEDITIONS", "1");
            Environment.SetEnvironmentVariable("DRAVIO_SURVIVAL", "1");
            var p1 = ExchangeProfile(Path.Combine(root, "room-p1"), 0, true, read).Single();
            Require(!p1.State.Core.Enabled && !p1.State.World.Enabled, "P1 room inherited trial features");
        }
        finally
        {
            Environment.SetEnvironmentVariable("DRAVIO_EXPEDITIONS", oldFlights);
            Environment.SetEnvironmentVariable("DRAVIO_SURVIVAL", oldCore);
        }
        Console.WriteLine("PASS room framing, mandatory read, lease, atomic rejection, retry and EOF");
    }
}
