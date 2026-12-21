using System.Buffers.Binary;
using System.Text.Json;
using Dravio.Domain.State;

namespace Dravio.IslandServer.Tests;

// Kill switch file written by Backend/Realm/worker.mjs and the host-only
// economy totals read by Backend/Realm/economy.mjs.
internal static class FeaturePauseTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static byte[] Frame(IslandRequest request)
    {
        using var buffer = new MemoryStream();
        buffer.Position = 4;
        request.Write(buffer);
        var frame = buffer.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(frame, frame.Length - 4);
        return frame;
    }

    static IslandReply[] Exchange(string directory, params byte[][] frames)
    {
        using var input = new MemoryStream(frames.SelectMany(f => f).ToArray(), false);
        using var output = new MemoryStream();
        Require(RoomWorker.Run(directory, input, output) == 0, "Room worker exit status");
        output.Position = 0;
        using var reader = new BinaryReader(output);
        var replies = new List<IslandReply>();
        while (output.Position < output.Length)
        {
            reader.ReadInt32();
            reader.ReadByte();
            replies.Add(IslandReply.Read(output));
        }
        return replies.ToArray();
    }

    internal static void Run(string root)
    {
        var directory = Path.Combine(root, "paused");
        byte[] read = Frame(new IslandRequest());
        var first = Exchange(directory, read).Single();
        IslandRequest Intro(long seq) => new IslandRequest
        {
            Sequence = seq, Id = Guid.NewGuid().ToString("N"), Uid = first.State.Account.Uid,
            Endpoint = "intro.complete_or_skip", Payload = "mode=skip"
        };
        File.WriteAllText(Path.Combine(directory, "paused.json"), "{\"prefixes\":[\"intro.\"]}");
        var blocked = Intro(first.Sequence + 1);
        var paused = Exchange(directory, read, Frame(blocked));
        Require(paused[1].Receipt?.Accepted == false && paused[1].Receipt.ErrorCode == "FEATURE_LOCKED" &&
            paused[1].Sequence == blocked.Sequence && !paused[1].State.Account.TutorialFlags.Contains("intro_seen"),
            "Paused endpoint was applied");
        // A changed list applies from the next command, without a restart.
        File.WriteAllText(Path.Combine(directory, "paused.json"), "{\"prefixes\":[\"other.\"]}");
        var reopened = Intro(blocked.Sequence + 1);
        var open = Exchange(directory, read, Frame(reopened));
        Require(open[1].Receipt?.Accepted == true, "Resumed endpoint still refused");
        File.Delete(Path.Combine(directory, "paused.json"));

        using var doc = JsonDocument.Parse(RealmProjection.Encode(open[1].State, open[1].Now));
        var economy = doc.RootElement.GetProperty("economy");
        Require(economy.GetProperty("balances").ValueKind == JsonValueKind.Object &&
            economy.GetProperty("eggs").ValueKind == JsonValueKind.Object &&
            economy.GetProperty("dragons").GetInt64() == open[1].State.OwnedCount, "Economy projection");
        foreach (var kv in open[1].State.Balances)
            if (kv.Value != 0) Require(economy.GetProperty("balances").GetProperty(kv.Key).GetInt64() == kv.Value, "Balance " + kv.Key);
        Console.WriteLine("PASS kill switch file refuses only paused endpoints; host economy totals");
    }
}
