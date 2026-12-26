using System.IO;
using System.Linq;
using System.Security.Cryptography;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;
using Codec = WingsToLight.Domain.State.IslandSnapshotCodec;

namespace WingsToLight.Tests
{
    public sealed class BattleHistoryCodecTests
    {
        const long Now = 1800000000;
        const string Dragon = "DRG_A4";

        static BattleRecord Fight(IslandState s, long sequence = 42)
        {
            var rules = P1Rules.Default;
            using var server = new FakeServer(s, rules, () => Now);
            var team = new[] { null, null, null, Dragon, null };
            string payload = PvePresenter.Payload("PVE_001", team, "strongest", rules);
            var r = server.Resolve("fight-" + sequence, PvePresenter.ResolveEndpoint, "PVE_001", payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            return new BattleRecord
            {
                Sequence = sequence, PlayedAt = r.SettledAt, Tactics = r.Tactics, Outcome = r.Battle,
            };
        }

        [Test]
        public void Version_one_keeps_island_and_receipt_while_history_starts_empty()
        {
            var s = FakeIsland.CreateGrowth(Now);
            s.Account.LeaderName = "Đảo Lửa";
            s.Pve.FirstWins.Add("PVE_001");
            var fresh = Codec.Encode(s);
            // The v1 schema ends after tactics. Remove v2's zero record count and seal that prefix.
            byte[] body = fresh.Take(fresh.Length - 32 - sizeof(int)).ToArray();
            body[4] = 1;
            using var sha = SHA256.Create();
            var restored = Codec.Decode(body.Concat(sha.ComputeHash(body)).ToArray());
            Assert.IsEmpty(restored.Pve.History);
            CollectionAssert.AreEqual(fresh, Codec.Encode(restored));
            var receipt = Codec.EncodeReceipt(new FakeReceipt { Accepted = true, Battle = Fight(s).Outcome });
            Assert.AreEqual(1, receipt[4]);
            CollectionAssert.AreEqual(receipt, Codec.EncodeReceipt(Codec.DecodeReceipt(receipt)));
        }

        [Test]
        public void Full_sync_replaces_records_and_poll_preserves_only_the_same_profile()
        {
            var server = FakeIsland.CreateGrowth(Now);
            server.Account.Uid = "one";
            var newest = Fight(server);
            server.Pve.History.Add(newest);
            server.Pve.History.Add(Fight(server, 37));
            var saved = Codec.Encode(server);
            var restored = Codec.Decode(saved);
            CollectionAssert.AreEqual(saved, Codec.Encode(restored));
            var client = FakeIsland.CreateNew(Now);
            Codec.CopyInto(client, Codec.DecodeView(Codec.EncodeView(restored)));
            var records = client.Pve.History;
            CollectionAssert.AreEqual(new long[] { 42, 37 }, records.Select(x => x.Sequence));
            Assert.AreEqual("strongest", records[0].Tactics);
            Assert.AreEqual(Now, records[0].PlayedAt);
            var outcome = records[0].Outcome;
            Assert.AreEqual(3, outcome.Portraits.Get(Dragon).Slot);
            Assert.AreEqual(newest.Outcome.Progress[Dragon], outcome.Progress[Dragon]);
            Assert.AreEqual(newest.Outcome.Log.Count, outcome.Log.Count);
            Assert.IsNotNull(DemoReplay.Playback(outcome, P1Rules.Default));
            var poll = Codec.EncodeView(restored, false);
            Assert.Less(poll.Length, Codec.EncodeView(restored).Length);
            var partial = Codec.DecodeView(poll);
            Assert.Throws<InvalidDataException>(() => Codec.Encode(partial));
            Codec.CopyInto(client, partial);
            Assert.AreSame(outcome, records[0].Outcome);
            // CopyInto adopts the decoded Account. Decode a second reply so
            // the previous client's UID is still "one" when it arrives.
            var other = Codec.DecodeView(poll);
            other.Account.Uid = "two";
            Codec.CopyInto(client, other);
            Assert.IsEmpty(records);
            Codec.CopyInto(client, Codec.DecodeView(Codec.EncodeView(restored)));
            Assert.AreEqual(2, records.Count);
            restored.Pve.History.Clear();
            Codec.CopyInto(client, Codec.DecodeView(Codec.EncodeView(restored)));
            Assert.IsEmpty(records);
        }

        [Test]
        public void Five_dragon_recordings_on_all_twenty_stages_can_seek_without_changing_the_result()
        {
            var s = FakeIsland.CreateGrowth(Now);
            s.Account.HqLevel = 25;
            s.Dragon(FakeIsland.GrowthChildId).Age = AgeStage.Juvenile;
            var team = new[] { "DRG_A1", "DRG_A2", FakeIsland.GrowthChildId, Dragon, "DRG_A6" };
            var rules = P1Rules.Default;
            bool won = false, lost = false;
            using var server = new FakeServer(s, rules, () => Now);
            foreach (var stage in rules.Pve.Stages)
            {
                string body = PvePresenter.Payload(stage.Id, team, "nearest", rules);
                var receipt = server.Resolve("seek-" + stage.Id, PvePresenter.ResolveEndpoint, stage.Id, body);
                Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
                s.Pve.History.Clear();
                s.Pve.History.Add(new BattleRecord
                {
                    PlayedAt = Now, Sequence = stage.Number, Tactics = receipt.Tactics, Outcome = receipt.Battle,
                });
                var saved = Codec.Decode(Codec.Encode(s));
                var copy = Codec.DecodeView(Codec.EncodeView(saved)).Pve.History.Single().Outcome;
                Assert.AreEqual(receipt.Battle.Log.Count, copy.Log.Count, stage.Id);
                Assert.AreEqual(receipt.Battle.Win, copy.Win);
                won |= copy.Win;
                lost |= !copy.Win;
                var replay = DemoReplay.Playback(copy, rules);
                Assert.IsNotNull(replay, stage.Id);
                int end = ReplayPresenter.EndTick(copy);
                replay.AdvanceTo(end);
                var final = replay.Units.Select(u => (u.Hp, u.Defeated)).ToArray();
                replay.AdvanceTo(0);
                Assert.IsFalse(replay.Finished);
                Assert.IsTrue(replay.Units.All(u => !u.Defeated && u.Hp == u.MaxHp));
                replay.AdvanceTo(5 * ReplayPresenter.TicksPerSecond);
                replay.AdvanceTo(end);
                Assert.IsTrue(replay.Finished);
                CollectionAssert.AreEqual(final, replay.Units.Select(u => (u.Hp, u.Defeated)).ToArray());
                s.Pve.FirstWins.Add(stage.Id);
            }
            Assert.IsTrue(won && lost, "Cover victory and defeat.");
        }

        [Test]
        public void Exact_64_KiB_plays_one_more_byte_keeps_result_without_mutating_receipt()
        {
            var s = FakeIsland.CreateGrowth(Now);
            var fight = Fight(s);
            int empty = Codec.Encode(s).Length;
            s.Pve.History.Add(fight);
            var hit = fight.Outcome.Log[0];
            hit.SkillId = "";
            int budget = empty + 65536 - Codec.Encode(s).Length;
            hit.SkillId = new string('s', budget);
            byte[] full = Codec.Encode(s);
            Assert.AreEqual(65536, full.Length - empty);
            Assert.AreEqual(budget, Codec.Decode(full).Pve.History.Single().Outcome.Log[0].SkillId.Length);
            hit.SkillId += "s";
            var summary = Codec.Decode(Codec.Encode(s)).Pve.History.Single().Outcome;
            Assert.IsEmpty(summary.Log);
            Assert.IsEmpty(Codec.DecodeView(Codec.EncodeView(s)).Pve.History.Single().Outcome.Log);
            Assert.AreEqual(fight.Outcome.Win, summary.Win);
            Assert.AreEqual(fight.Outcome.Progress[Dragon], summary.Progress[Dragon]);
            Assert.AreEqual(3, summary.Portraits.Get(Dragon).Slot);
            Assert.AreSame(hit, fight.Outcome.Log[0]);
        }

        [Test]
        public void Invalid_order_duplicate_sequence_and_excess_records_are_rejected()
        {
            var s = FakeIsland.CreateGrowth(Now);
            var first = Fight(s);
            s.Pve.History.Add(first);
            var second = Fight(s, first.Sequence);
            s.Pve.History.Add(second);
            Assert.Throws<InvalidDataException>(() => Codec.Encode(s));
            second.Sequence--;
            second.PlayedAt++;
            Assert.Throws<InvalidDataException>(() => Codec.Encode(s));
            second.PlayedAt--;
            while (s.Pve.History.Count <= BattleRecord.Limit)
                s.Pve.History.Add(new BattleRecord
                {
                    Sequence = first.Sequence - s.Pve.History.Count, PlayedAt = Now,
                    Tactics = first.Tactics, Outcome = first.Outcome,
                });
            Assert.Throws<InvalidDataException>(() => Codec.Encode(s));
        }
    }
}
