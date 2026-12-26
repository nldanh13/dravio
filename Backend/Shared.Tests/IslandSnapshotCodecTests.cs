using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;
using Codec = WingsToLight.Domain.State.IslandSnapshotCodec;

namespace WingsToLight.Tests
{
    public sealed class IslandSnapshotCodecTests
    {
        const long Now = 1800000000;
        const string Child = FakeIsland.GrowthChildId;
        static readonly P1Rules Rules = P1Rules.Default;

        static IslandState Restore(IslandState state)
        {
            var bytes = Codec.Encode(state);
            var restored = Codec.Decode(bytes);
            CollectionAssert.AreEqual(bytes, Codec.Encode(restored), "Save bytes drifted on restart");
            return restored;
        }

        [Test]
        public void New_and_established_islands_restore_tutorial_jobs_roster_quests_gear_and_unicode()
        {
            var fresh = FakeIsland.CreateNew(Now);
            var resumed = Restore(fresh);
            Assert.AreEqual(fresh.TutorialBush, resumed.TutorialBush);
            Assert.IsTrue(resumed.Account.TutorialFlags.Contains("region_ok"));
            Assert.AreEqual(fresh.Buildings[0].Id, resumed.Buildings[0].Id);
            var s = FakeIsland.Create(Now);
            s.Account.LeaderName = "Cù Lao • Rồng";
            s.Quests.Claimed["quest-1"] = Now;
            s.Dragon("DRG_A4").Stats = new CombatStats { Hp = 502, Crit = 0.125 };
            s.Dragon("DRG_A4").Skills.Add(new DragonSkill { Id = "SKL_001", Level = 3, Slot = 2 });
            s.Balances["gold"] = 9007199254740993L;
            s.NotifyChanged();
            var t = Restore(s);
            Assert.AreEqual(s.Account.LeaderName, t.Account.LeaderName);
            Assert.AreEqual(s.Revision, t.Revision);
            Assert.AreEqual(s.Quests.Claimed["quest-1"], t.Quests.Claimed["quest-1"]);
            Assert.AreEqual(s.Balance("gold"), t.Balance("gold"));
            Assert.AreEqual(s.Dragon("DRG_A4").GearPresets[1][0], t.Dragon("DRG_A4").GearPresets[1][0]);
            Assert.AreEqual(3, t.Dragon("DRG_A4").Skills.Last().Level);
            Assert.AreEqual(0.125, t.Dragon("DRG_A4").Stats.Crit);
            Assert.AreEqual(s.PreservedCount, t.PreservedCount);
            Assert.AreEqual(s.Jobs.Count, t.Jobs.Count);
            Assert.AreEqual(s.Mail.Count, t.Mail.Count);
            CollectionAssert.AreEqual(s.Pve.LastLineup, t.Pve.LastLineup);
        }

        [Test]
        public void Save_and_client_snapshot_keep_identifiers_opaque_beyond_js_integer_precision()
        {
            var island = FakeIsland.Create(Now);
            const string first = "9007199254740992";
            const string second = "9007199254740993";
            island.Account.Uid = "00" + second;
            island.Dragons[0].Id = first;
            island.Dragons[1].Id = second;

            foreach (var state in new[] { Restore(island), Codec.DecodeView(Codec.EncodeView(island)) })
            {
                Assert.AreEqual("00" + second, state.Account.Uid);
                Assert.AreEqual(first, state.Dragon(first).Id);
                Assert.AreEqual(second, state.Dragon(second).Id);
                Assert.AreNotSame(state.Dragon(first), state.Dragon(second));
            }
        }

        [Test]
        public void Replacing_a_live_view_keeps_listeners_pending_requests_and_transport_state()
        {
            var previous = FakeIsland.CreateNew(Now);
            previous.SeenItems.Add("local");
            previous.Mail.Add(new MailState { Id = "letter", ReadAt = Now });
            previous.Online = false;
            previous.Syncing = true;
            previous.Pending.Add("hold");
            int notified = 0;
            previous.Changed += () => notified++;
            var s = FakeIsland.CreateGrowth(Now);
            s.NotifyChanged();
            s.Pending.Add("remote");
            s.Mail.Add(new MailState { Id = "letter" });
            var view = Codec.DecodeView(Codec.EncodeView(s));
            Assert.IsEmpty(view.Pending);
            Codec.CopyInto(previous, view);
            Assert.IsFalse(previous.Online);
            Assert.IsTrue(previous.Syncing);
            CollectionAssert.AreEquivalent(new[] { "hold" }, previous.Pending);
            Assert.IsTrue(previous.SeenItems.Contains("local"));
            Assert.AreEqual(Now, previous.MailById("letter").ReadAt);
            Assert.AreEqual(0, notified);
            previous.NotifyPresentationChanged();
            Assert.AreEqual(1, notified);
            Assert.AreEqual(s.Revision, previous.Revision);
            Assert.AreEqual(s.Dragon(Child).SpeciesId, previous.Dragon(Child).SpeciesId);
            Assert.IsNull(previous.TutorialBush);
            Assert.AreEqual(s.Inventory["ITM_021"], previous.Inventory["ITM_021"]);
            var saved = Restore(previous);
            Assert.IsTrue(saved.Online);
            Assert.IsFalse(saved.Syncing);
            Assert.IsEmpty(saved.Pending);
            saved.NotifyChanged();
            Assert.AreEqual(1, notified);
            s.Account.Uid = "other";
            Codec.CopyInto(previous, s);
            Assert.IsFalse(previous.SeenItems.Contains("local"));
            Assert.IsNull(previous.MailById("letter").ReadAt);
        }

        [Test]
        public void Recovery_preserves_fractional_growth_starvation_and_frozen_roster_time()
        {
            var s = FakeIsland.CreateGrowth(Now);
            var child = s.Dragon(Child);
            child.Energy = 58;
            child.Health = 79;
            DemoGrowth.Advance(s, Now + 139);
            var t = Restore(s);
            var copy = t.Dragon(Child);
            Assert.AreEqual(139, DemoGrowth.Elapsed(copy));
            long next = DemoGrowth.NextAt(child);
            Assert.AreEqual(next, DemoGrowth.NextAt(copy));
            DemoGrowth.Advance(s, next + 789);
            DemoGrowth.Advance(t, next + 789);
            CollectionAssert.AreEqual(Codec.Encode(s), Codec.Encode(t));
            DemoGrowth.SetPreserved(copy, true, next + 789);
            t.Dragons.Remove(copy);
            t.Preserved.Add(copy);
            var resumed = Restore(t);
            var preserved = resumed.AnyDragon(Child);
            Assert.AreEqual(0, DemoGrowth.NextAt(preserved));
            DemoGrowth.SetPreserved(preserved, false, next + 789 + 86400);
            Assert.AreEqual(DemoGrowth.NextAt(child) + 86400, DemoGrowth.NextAt(preserved));
        }

        [Test]
        public void Breeding_survives_restarts_before_egg_after_egg_and_during_incubation()
        {
            long now = Now;
            var s = FakeIsland.CreateBreeding(now);
            var action = BreedPresenter.Screen(s, "DRG_A4", "DRG_A6", now, Lang.Vi, Rules).Start;
            var server = new FakeServer(s, Rules, () => now);
            var pair = server.Resolve("B-23", action.Endpoint, null, action.Payload);
            Assert.IsTrue(pair.Accepted, pair.ErrorCode);
            FakeServer.Apply(s, Codec.DecodeReceipt(Codec.EncodeReceipt(pair)));
            now = pair.StartedJob.EndAt;
            s = Restore(s);
            long gold = s.Balance("gold");
            FakeServer.Apply(s, pair);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.AreEqual(1, s.Jobs.Count);
            Assert.Less(Codec.EncodeViewReceipt(pair).Length, Codec.EncodeReceipt(pair).Length);
            new FakeServer(s, Rules, () => now).AdvanceTo(now);
            s = Restore(s);
            var egg = s.Eggs.Single();
            int duration = HatchPresenter.HatchSeconds(egg, Rules);
            byte[] projection = Codec.EncodeView(s);
            Assert.Less(projection.Length, Codec.Encode(s).Length);
            var visible = Codec.DecodeView(projection);
            var ve = visible.Eggs.Single();
            Assert.IsNull(ve.SpeciesId);
            CollectionAssert.AreEqual(egg.ParentIds, ve.ParentIds);
            Assert.AreEqual(duration, HatchPresenter.HatchSeconds(ve, Rules));
            var hatch = HatchPresenter.Screen(visible, ve.Id, "newest", now, Lang.Vi, Rules).Start;
            var incubate = new FakeServer(s, Rules, () => now).Resolve("inc", hatch.Endpoint, ve.Id, hatch.Payload);
            Assert.IsTrue(incubate.Accepted, incubate.ErrorCode);
            Assert.AreEqual(now + duration, incubate.StartedJob.EndAt);
            FakeServer.Apply(s, incubate);
            s = Restore(s);
            now = s.Jobs.Single().EndAt;
            var claim = new FakeServer(s, Rules, () => now).Resolve("child", HatchPresenter.ClaimEndpoint, s.Jobs.Single().Id);
            Assert.IsTrue(claim.Accepted, claim.ErrorCode);
            var result = Codec.DecodeViewReceipt(Codec.EncodeViewReceipt(claim));
            var expected = FakeIsland.CreateGrowth(Now).Dragon(Child);
            Assert.AreEqual(expected.SpeciesId, result.NewDragon.SpeciesId);
            CollectionAssert.AreEquivalent(expected.KnownGenes, result.NewDragon.KnownGenes);
            FakeServer.Apply(s, claim);
            var grown = Restore(s).AnyDragon(result.NewDragon.Id);
            Assert.AreEqual(DemoGrowth.NextAt(claim.NewDragon), DemoGrowth.NextAt(grown));
        }

        [Test]
        public void Saved_battle_keeps_photographs_events_and_credit_and_never_pays_twice()
        {
            var s = FakeIsland.CreateGrowth(Now);
            var d = s.Dragon(Child);
            long now = DemoGrowth.NextAt(d);
            var server = new FakeServer(s, Rules, () => now);
            server.AdvanceTo(now);
            var team = new[] { "DRG_A4", null, null, d.Id, null };
            var payload = PvePresenter.Payload("PVE_001", team, "nearest", Rules);
            const string id = "private-deduplication-marker";
            var fight = server.Resolve(id, PvePresenter.ResolveEndpoint, "PVE_001", payload);
            Assert.IsTrue(fight.Accepted, fight.ErrorCode);
            FakeServer.Apply(s, fight);
            StringAssert.Contains(id, System.Text.Encoding.ASCII.GetString(Codec.Encode(s)));
            StringAssert.DoesNotContain(id, System.Text.Encoding.ASCII.GetString(Codec.EncodeView(s)));
            var save = Codec.EncodeReceipt(fight);
            var receipt = Codec.DecodeReceipt(save);
            CollectionAssert.AreEqual(save, Codec.EncodeReceipt(receipt));
            var replay = Codec.DecodeViewReceipt(Codec.EncodeViewReceipt(receipt)).Battle;
            Assert.AreEqual(3, replay.Portraits.Get(d.Id).Slot);
            Assert.AreEqual(AgeStage.Juvenile, replay.Portraits.Get(d.Id).Age);
            Assert.AreEqual(fight.Battle.Portraits.Get(d.Id).Traits.Count, replay.Portraits.Get(d.Id).Traits.Count);
            Assert.AreEqual(fight.Battle.Progress[d.Id], replay.Progress[d.Id]);
            Assert.Greater(replay.Log.Count, 0);
            Assert.IsNotNull(DemoReplay.Playback(replay, Rules));
            var restored = Restore(s);
            FakeServer.Apply(restored, receipt);
            CollectionAssert.AreEqual(Codec.Encode(s), Codec.Encode(restored));
        }

        static byte[] Seal(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return bytes.Concat(sha.ComputeHash(bytes)).ToArray();
        }

        [Test]
        public void Wrong_kind_truncated_tampered_trailing_or_unknown_data_never_loads_as_a_new_island()
        {
            var bytes = Codec.Encode(FakeIsland.CreateNew(Now));
            Assert.Throws<InvalidDataException>(() => Codec.Decode(null));
            Assert.Throws<InvalidDataException>(() => Codec.Decode(bytes.Take(bytes.Length - 1).ToArray()));
            Assert.Throws<InvalidDataException>(() => Codec.DecodeReceipt(bytes));
            Assert.Throws<InvalidDataException>(() => Codec.DecodeView(bytes));
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Codec.EncodeView(FakeIsland.CreateNew(Now))));
            var receipt = new FakeReceipt { RequestId = "r" };
            Assert.Throws<InvalidDataException>(() => Codec.DecodeReceipt(Codec.EncodeViewReceipt(receipt)));
            Assert.Throws<InvalidDataException>(() => Codec.DecodeViewReceipt(Codec.EncodeReceipt(receipt)));
            var body = bytes.Take(bytes.Length - 32).ToArray();
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Seal(body.Take(body.Length - 1).ToArray())));
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Seal(body.Concat(new byte[] { 0 }).ToArray())));
            var invalid = (byte[])body.Clone();
            invalid[42] = 2; // version 1 RecommendedUpdate must be 0 or 1
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Seal(invalid)));
            invalid = (byte[])body.Clone();
            for (int i = 52; i < 56; i++) invalid[i] = 0x7f; // impossibly large deduplication ledger
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Seal(invalid)));
            body[4] = 255;
            Assert.Throws<InvalidDataException>(() => Codec.Decode(Seal(body)));
            bytes[17] ^= 1;
            Assert.Throws<InvalidDataException>(() => Codec.Decode(bytes));
            var s = FakeIsland.CreateNew(Now);
            s.Account.LeaderName = new string('x', 65537);
            Assert.Throws<InvalidDataException>(() => Codec.Encode(s));
        }
    }
}
