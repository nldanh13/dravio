using System;
using System.IO;
using System.Security.Cryptography;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer
{
    // Immutable input of one PvE battle: the island exactly as the engine saw
    // it (already settled to the battle time), the request, time and server seed. The
    // rules are compiled into
    // this build, so these inputs replay every tick. Backend/Realm keeps
    // the file 72 hours (battle-inputs.mjs). Never sent to a client.
    internal static class BattleCapture
    {
        internal const string FileName = "battle-input.bin";
        // The island route and the future BATTLE_TX_V1 route. Keep in sync with
        // CAPTURED_ENDPOINTS in Backend/Realm/battle-inputs.mjs.
        internal static bool Captures(string endpoint) =>
            endpoint == WingsToLight.Domain.Presenters.PvePresenter.ResolveEndpoint || endpoint == "battle.resolve";
        const int Magic = 0x01494244, Format = 2;

        internal static bool Enabled => Environment.GetEnvironmentVariable("WINGS_BATTLE_CAPTURE") == "1";

        internal static byte[] Hash(FakeReceipt receipt) =>
            SHA256.HashData(IslandSnapshotCodec.EncodeReceipt(receipt));

        internal static byte[] Encode(long now, byte[] island, byte[] request, byte[] receiptHash, uint seed)
        {
            using var buffer = new MemoryStream();
            using var w = IslandPipe.Writer(buffer);
            w.Write(Magic);
            w.Write(Format);
            w.Write(seed);
            w.Write(now);
            IslandPipe.PutBytes(w, island);
            IslandPipe.PutBytes(w, request);
            IslandPipe.PutBytes(w, receiptHash);
            w.Flush();
            return buffer.ToArray();
        }

        // Atomic, so Realm never reads half a capture.
        internal static void Write(string directory, byte[] capture)
        {
            string file = Path.Combine(directory, FileName), next = file + ".next";
            File.WriteAllBytes(next, capture);
            File.Move(next, file, true);
        }

        internal sealed class Input
        {
            public uint? Seed;
            public long Now;
            public byte[] Island, Request, ReceiptHash;
        }

        internal static Input Decode(byte[] capture)
        {
            using var data = new MemoryStream(capture, false);
            using var r = IslandPipe.Reader(data);
            if (r.ReadInt32() != Magic) throw new InvalidDataException();
            int format = r.ReadInt32();
            if (format != 1 && format != Format) throw new InvalidDataException();
            var input = new Input
            {
                Seed = format == 1 ? null : r.ReadUInt32(),
                Now = r.ReadInt64(),
                Island = IslandPipe.Bytes(r) ?? throw new InvalidDataException(),
                Request = IslandPipe.Bytes(r) ?? throw new InvalidDataException(),
                ReceiptHash = IslandPipe.Bytes(r, 32) ?? throw new InvalidDataException(),
            };
            if (input.Now <= 0 || data.Position != data.Length) throw new InvalidDataException();
            return input;
        }

        // Runs the same engine call as IslandSession on a fresh copy of the
        // captured island. True when the receipt is byte-identical.
        internal static bool Replay(byte[] capture, out FakeReceipt receipt)
        {
            var input = Decode(capture);
            IslandRequest request;
            using (var stream = new MemoryStream(input.Request, false)) request = IslandRequest.Read(stream);
            if (!Captures(request.Endpoint)) throw new InvalidDataException();
            var island = IslandSnapshotCodec.Decode(input.Island);
            using var engine = new FakeServer(island, P1Rules.Default, () => input.Now,
                breedDraw: _ => throw new InvalidOperationException("A battle never draws breeding randomness"));
            // Only offline captures created before format 2 used legacy FNV.
            if (!input.Seed.HasValue)
            {
                uint legacy = 2166136261;
                foreach (char ch in request.Id) legacy = unchecked((legacy ^ ch) * 16777619);
                input.Seed = legacy;
            }
            engine.ReplaySeed = input.Seed;
            receipt = engine.Resolve(request.Id, request.Endpoint, request.Target, request.Payload);
            return CryptographicOperations.FixedTimeEquals(Hash(receipt), input.ReceiptHash);
        }

        // dotnet WingsToLight.IslandServer.dll --replay-battle /abs/battle-input.bin
        // Exit 0 = identical result, 3 = different result (engine or data changed).
        internal static int RunReplay(string file, TextWriter output)
        {
            bool same = Replay(File.ReadAllBytes(file), out var receipt);
            var battle = receipt.Battle;
            output.WriteLine(same ? "MATCH" : "MISMATCH");
            if (battle != null)
                output.WriteLine("stage={0} win={1} timeout={2} seconds={3} events={4}",
                    battle.StageId, battle.Win, battle.Timeout, battle.Seconds, battle.Log.Count);
            else output.WriteLine("error={0}", receipt.ErrorCode);
            return same ? 0 : 3;
        }
    }
}
