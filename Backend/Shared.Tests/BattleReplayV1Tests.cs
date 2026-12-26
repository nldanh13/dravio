using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Core.Network;
using NUnit.Framework;

namespace WingsToLight.Tests.Dotnet
{
    // replay_v1 C# decoder parity with Backend/vs2/lib/battle-replay.mjs. The
    // golden bytes were produced by simulateBattle (ENGINE_V1, fixed seed) and
    // the expectations by the JS decoder.
    public sealed class BattleReplayV1Tests
    {
        sealed class Golden
        {
            public readonly string Stage, Base64;
            public readonly bool Win;
            public readonly int Ticks, Entities, Events;
            public readonly int[] Kinds, Defeated;
            public readonly long[] Taken;
            public Golden(string stage, bool win, int ticks, int entities, int events, int[] kinds, int[] defeated, long[] taken, string b64)
            { Stage = stage; Win = win; Ticks = ticks; Entities = entities; Events = events; Kinds = kinds; Defeated = defeated; Taken = taken; Base64 = b64; }
            public override string ToString() => Stage;
        }

        static readonly Golden[] Goldens =
        {
            new Golden("PVE_001", true, 215, 2, 50, new[] { 7, 18, 18, 0, 5, 0, 1, 1 }, new[] { 1 }, new long[] { 96, 368 },
                "RFJWMQlFTkdJTkVfVjERcmVsZWFzZV9jYW5kaWRhdGUkMTExMTExMTEtMjIyMi00MzMzLTg0NDQtNTU1NTU1NTU1NTUxB1BWRV8wMDHXAQECAAACRDDQD9AP8NQdAQAHRU5NXzAwMahG0A+g4BQyAQkA7BjQDwEAAexA0A8BCgCIItAPAQABsDvQDwEKAKQr0A8CAAEAAAEAAbo20A8CAQAAAQEAAKQr0A8DAwEADAAABQAAAQMBAwEAASMAAAIQAAABBQQAAQMAAgABAAADAAABIwAAAwQBAAwAAAIMAAABAwQAASMAAAIFAQAAAwQBAAwAAAIHAAABAwQAASMAAAIKAQAAAwQBAAwAAAICAAABAwQAASMAAAIPAQAAAgEAAAEDAwEADAAABQAAAQMBAwEAASMAAAIQAAABBQQAAQMAAgABAAADAAABNQIAAwQBAAwAAAIMAAABAwQAASMAAAUAAQECAQILAQAAAwQBAAwAAAIBAAABAwQAASMAAAIQAAABAgABAAADBAABIwAAAwABAAwAAAcAAQgBAQ=="),
            new Golden("PVE_002", true, 77, 3, 31, new[] { 9, 10, 9, 0, 1, 0, 1, 1 }, new[] { 2 }, new long[] { 44, 26, 228 },
                "RFJWMQlFTkdJTkVfVjERcmVsZWFzZV9jYW5kaWRhdGUkMTExMTExMTEtMjIyMi00MzMzLTg0NDQtNTU1NTU1NTU1NTUyB1BWRV8wMDJNAQMAAAJEMNAP0A+Q7h8AAQJEMdAPoB+Y5h4BAAdFTk1fMDAyqEbQD/DrDR8BCQDGGdAPAQABrBvHGwEAArA70A8CBwIKAQEAAug00A8BAwC8I9APAQABiCeiGAMCAgEaAAoFAAEBAgEBAQG0KeYWAgcAAAIBAADhJswTAgACAAABAALEMbsQAgMBAAIDAQACJwAAAwACABYAAAMDAQIlAAACDQAAAgICAgAAAgEBAAIDAQACJwAAAwICABYAAAMBAQIlAAACDQAAAgIDAQACAgECAAADAAACJwAAAwMBAiUAAAcAAggBAQ=="),
            new Golden("PVE_004", true, 208, 4, 108, new[] { 20, 41, 40, 1, 4, 0, 1, 1 }, new[] { 3 }, new long[] { 144, 36, 46, 1037 },
                "RFJWMQlFTkdJTkVfVjERcmVsZWFzZV9jYW5kaWRhdGUkMTExMTExMTEtMjIyMi00MzMzLTg0NDQtNTU1NTU1NTU1NTUzB1BWRV8wMDTQAQEEAAACRDDQD9APgJQjAAECRDHQD6AfgP4hAAICRDLQD/AugIQgAQAHRU5NXzAyMahG0A+ArjVsAQkAyBrQDwEAAcwcqhsBAALQGecoAQADrj/QDwEKAMAl0A8BAAHIKbUXAQAC0CO5IQEAA7Q40A8CAwEAAwEAAZQsgxYCAQMRAAEAA6k24A8DAwEDJQAABQADAQIBBQADAAABAgECAAMBAALQKv0aAQIAyCb0EgMCAgMiAAABCADeJowVAgMBAAMCAQAAAwEAAOYm6BECAAMAAAEAA5My4hADAwEDJQAAAgECAAMDAAADJgAAAwADABIAAAMEAgMiAAACCwEAAwIBAAADAgIDAAADAQEDJQAAAgECAAMDAAADJgAAAwIDABIAAAIBAxEAAwECAyIAAAUAAwEHAQEDAeAuyRMDAQMBEgARAwADAhwCEQEGAIYurgwBAAKJMuQTAQADojmTCQEBAIYurgwCAAEAAwIBAAADAwMBAyUAAAIBAgADAgADGQMDAAADOQIAAgADhAcDAwQCAyIAAAILAQADAgEAAAMEAAMDgwEBAgEDAAADAgEDJQQAAgECAAMDAAADJgQAAwEDABIAAAMDAgMiBAACCwEAAwIBAAADAgMDAAADAAEDJQQAAgECAAMDAAADJgAAAwMDABIAAAMBAgMiAAACCwEAAwIBAAADAwMBAyUAAAIBAgADAwAAAyYAAAIBAwAAAwMCAyIAAAMBAwASAAACCAMRAAICAQADAgEAAAMDAgMAEgARAwADARIAEQMAAwISABEDAQEDJQAAAgECAAMDAAADJgAAAgMDAAADAQIDIgAAAwMDABIAAAIIAQADAgEAAAMDAwEDJQAAAgECAAMDAAADJgAAAwQCAyIAAAIBAwAAAwQDABIAAAUAAAEDAQIGAQADAgEAAAMDAwEDJQAAAgECAAMDAAADJgAABwADCAEB"),
            new Golden("PVE_008", false, 95, 3, 46, new[] { 9, 13, 15, 2, 5, 0, 1, 1 }, new[] { 0 }, new long[] { 466, 69, 0 },
                "RFJWMQlFTkdJTkVfVjERcmVsZWFzZV9jYW5kaWRhdGUkMTExMTExMTEtMjIyMi00MzMzLTg0NDQtNTU1NTU1NTU1NTUxB1BWRV8wMDhfAAMAAAJEMNAP0A/QuxsBAAdFTk1fMDIyqEbQD4DoawEBB0VOTV8wMDmoRqAfgLUYLgIAARsBBAUBAbABAQQAAQIoAQEEAJwY0A8BAAKoN8QaAgkCAAABAAKoK8wVAQEA6CDQDwEAAeg+0A8DAwIAMAAABQAAAQEBAQcA+SaaEgEAAag36g8DAwAACRAAAgQCAAACAQAAAQEAAPUmiBMCAAEAAAEAAYgy1RADAwIAMAAAAwEAARcEAAMAAQAjAAAFAAABAwEDAQAACRAAAwoAAAkQAAUBAAEBAAIBAgAAAgMAAAEDAQIAMAAAAgEBAAADAgABFwQABQEAAQMAAwEBACMAAAIJAgAAAwQCADAAAAIBAAABAgACCQACBAEAAAMAAAEXAAADAQIATQAJAwMBADQCAAIFAgAAAwQCADAAAAUAAAEBAQcAAAgBAA=="),
        };

        [Test]
        public void Rewind_reuses_units_without_carrying_any_damage_or_shield()
        {
            var replay = BattleReplayV1.FromBase64(Goldens[0].Base64);
            var playback = new BattleReplayPlayback(replay);
            var buffer = new List<BattleReplayV1.Event>(replay.Events.Count);
            var first = playback.Units[0];
            playback.AdvanceTo(replay.Ticks, buffer);
            first.Shield = 12;
            first.Defeated = true;
            playback.Reset();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; ++i)
            {
                buffer.Clear();
                playback.AdvanceTo(replay.Ticks, buffer);
                playback.Reset();
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(0, bytes);
            Assert.AreSame(first, playback.Units[0]);
            Assert.AreEqual(first.MaxHp, first.Hp);
            Assert.AreEqual(0, first.Shield);
            Assert.IsFalse(first.Defeated);
        }

        static IEnumerable<object> Cases() => Goldens;

        [TestCaseSource(nameof(Cases))]
        public void Decodes_engine_replay_like_the_js_decoder(object raw)
        {
            var g = (Golden)raw;
            var r = BattleReplayV1.FromBase64(g.Base64);
            Assert.AreEqual("ENGINE_V1", r.EngineVersion);
            Assert.AreEqual(g.Stage, r.StageId);
            Assert.AreEqual(g.Win, r.Win);
            Assert.AreEqual(g.Ticks, r.Ticks);
            Assert.AreEqual(g.Entities, r.Entities.Count);
            Assert.AreEqual(g.Events, r.Events.Count);
            for (int k = 1; k <= 8; k++)
                Assert.AreEqual(g.Kinds[k - 1], r.Events.Count(e => (int)e.Kind == k), "kind " + (BattleReplayV1.Kind)k);
            CollectionAssert.AreEqual(g.Defeated, r.Events.Where(e => e.Kind == BattleReplayV1.Kind.Defeat).Select(e => e.Entity).ToArray());
            for (int i = 0; i < r.Entities.Count; i++)
                Assert.AreEqual(g.Taken[i], r.Events.Where(e => e.Kind == BattleReplayV1.Kind.Hit && e.Entity == i &&
                    (e.Flags & BattleReplayV1.HitMiss) == 0).Sum(e => e.Amount), "damage taken by " + i);
            Assert.IsTrue(r.Events.Zip(r.Events.Skip(1), (a, b) => a.Tick <= b.Tick).All(x => x));
        }

        [TestCaseSource(nameof(Cases))]
        public void Playback_ends_on_the_settled_defeats_and_seeks_back(object raw)
        {
            var g = (Golden)raw;
            var p = new BattleReplayPlayback(BattleReplayV1.FromBase64(g.Base64));
            Assert.IsTrue(p.Units.All(u => u.Hp == u.MaxHp && !u.Defeated));
            var half = p.AdvanceTo(g.Ticks / 2);
            Assert.IsTrue(half.All(e => e.Tick <= g.Ticks / 2));
            var rest = p.AdvanceTo(g.Ticks);
            Assert.AreEqual(g.Events, half.Count + rest.Count);
            Assert.IsTrue(p.Finished);
            CollectionAssert.AreEquivalent(g.Defeated, Enumerable.Range(0, p.Units.Count).Where(i => p.Units[i].Defeated).ToArray());
            Assert.IsTrue(p.Units.Where(u => !u.Defeated).All(u => u.Hp >= 1 && u.Hp <= u.MaxHp));
            // The losing side of a decided battle is entirely defeated.
            Assert.IsTrue(p.Units.Where(u => u.Enemy == g.Win).All(u => u.Defeated) || p.Replay.Ticks == BattleReplayV1.MaxTicks);
            p.AdvanceTo(0);
            Assert.IsTrue(p.Units.All(u => u.Hp == u.MaxHp && !u.Defeated));
        }

        static byte[] Bytes() => Convert.FromBase64String(Goldens[0].Base64);

        [Test]
        public void Rejects_malformed_or_tampered_bytes()
        {
            var ok = Bytes();
            Assert.DoesNotThrow(() => BattleReplayV1.Decode(ok));
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(null));
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(ok.Take(ok.Length - 1).ToArray()), "truncated");
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(ok.Concat(new byte[] { 0 }).ToArray()), "trailing");
            var magic = (byte[])ok.Clone(); magic[3] = (byte)'2';
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(magic), "magic");
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(new byte[BattleReplayV1.MaxBytes + 1]), "oversize");
            Assert.Throws<FormatException>(() => BattleReplayV1.FromBase64("not base64!"), "base64");
            // Flip every single byte after the magic in turn: each change must
            // either still decode to a self-consistent replay or be rejected,
            // never throw anything but FormatException.
            for (int i = 4; i < ok.Length; i++)
            {
                var t = (byte[])ok.Clone(); t[i] ^= 0x5a;
                try { BattleReplayV1.Decode(t); }
                catch (FormatException) { }
            }
        }

        [Test]
        public void Rejects_non_minimal_varints()
        {
            var ok = Bytes();
            // Header "engine" string length 9 encoded as 0x89 0x00 instead of 0x09.
            var bad = new byte[ok.Length + 1];
            Array.Copy(ok, 0, bad, 0, 4); bad[4] = 0x89; bad[5] = 0x00;
            Array.Copy(ok, 5, bad, 6, ok.Length - 5);
            Assert.Throws<FormatException>(() => BattleReplayV1.Decode(bad));
        }
    }
}
