using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class IslandBattlePlanTests
    {
        static SliceSnapshot Read(int count = 1)
        {
            var read = BattleTestData.Snapshot();
            read.ActiveDragons = Enumerable.Range(0, count).Select(i => new SliceSnapshot.DragonRow
            {
                Id = "d" + i, Age = "juvenile", Activity = "idle", HealthMilli = 40000,
                EquippedSkillIds = new[] { "SKL_001" }
            }).ToArray();
            read.OwnedCount = count;
            return read;
        }

        [Test]
        public void Profile_inclusion_is_idempotent_and_never_replaces_a_slot_without_a_choice()
        {
            var read = Read(6);
            var plan = new IslandBattlePlan();
            plan.Reconcile(read);
            Assert.IsFalse(plan.Include("d0", 1), "Replacement requires a full team");
            Assert.IsFalse(plan.Include("missing"));
            for (int i = 0; i < 5; i++) Assert.IsTrue(plan.Include("d" + i));
            Assert.IsTrue(plan.SetPriority(1, "strongest"));
            Assert.IsTrue(plan.Include("d1"));
            Assert.IsFalse(plan.Include("d5"));
            Assert.IsFalse(plan.Include("d5", 5));
            Assert.IsFalse(plan.Include("d0", 3), "Never duplicate an existing member");
            Assert.IsTrue(plan.Include("d5", 3));
            var team = plan.Build(read).Team;
            CollectionAssert.AreEqual(new[] { "d0", "d1", "d2", "d5", "d4" }, team.Select(m => m.DragonId));
            Assert.AreEqual("strongest", team[1].TargetPriority);
            Assert.AreEqual("nearest", team[3].TargetPriority);
        }

        [Test]
        public void Profile_reasons_match_the_same_eligibility_check_as_the_fight()
        {
            var read = Read();
            var d = read.ActiveDragons.Single();
            var plan = new IslandBattlePlan();
            void Check(string key)
            {
                plan.Reconcile(read);
                Assert.AreEqual(key, IslandBattlePlan.IneligibleKey(d));
                Assert.AreEqual(key == null, plan.Include(d.Id));
            }
            d.Age = "baby";
            Check("ui.prep.reason.age");
            d.Age = "juvenile";
            Check(null);
            d.HealthMilli--;
            Check("ui.prep.reason.health");
            d.HealthMilli++;
            d.Activity = "breeding";
            Check("ui.prep.reason.busy");
            d.Activity = "idle";
            d.EquippedSkillIds = null;
            Check("ui.local_pve.ineligible");
        }

        [Test]
        public void Only_the_four_wire_stages_are_selectable_and_previous_wins_are_server_owned()
        {
            var read = Read();
            var plan = new IslandBattlePlan();
            Assert.IsFalse(plan.Choose("PVE_001"));
            CollectionAssert.AreEqual(new[] { "PVE_001", "PVE_002", "PVE_003", "PVE_004" },
                IslandBattlePlan.Stages.Select(s => s.Id));
            read.HqLevel = 1;
            plan.Reconcile(read);
            Assert.AreEqual("PVE_001", plan.Stage.Id);
            Assert.IsNull(plan.Build(read));
            Assert.IsTrue(plan.Choose("PVE_002"));
            Assert.AreEqual("PVE_001", plan.Stage.Previous);
            Assert.IsFalse(plan.Choose("PVE_003"));
            Assert.AreEqual("PVE_002", plan.Stage.Id);
            read.HqLevel = 2;
            plan.Reconcile(read);
            Assert.IsTrue(plan.Choose("PVE_003"));
            Assert.IsTrue(plan.Choose("PVE_004"));
            Assert.IsFalse(plan.Choose("PVE_005"));
            Assert.IsFalse(plan.Choose("PVP_001"));
            Assert.IsTrue(plan.Toggle("d0"));
            Assert.AreEqual("PVE_004", plan.Build(read).StageId);
            read.HqLevel = 1;
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.AreEqual("PVE_001", plan.Stage.Id);
        }

        [Test]
        public void Ordered_slots_keep_each_dragons_tactic_and_send_no_equipment_edits()
        {
            var read = Read(6);
            var plan = new IslandBattlePlan();
            plan.Reconcile(read);
            Assert.IsFalse(plan.Toggle("unowned"));
            Assert.IsFalse(plan.Toggle(null));
            Assert.AreEqual(-1, plan.SlotOf(null));
            Assert.IsNull(plan.DragonAt(-1));
            Assert.IsNull(plan.PriorityAt(5));
            Assert.IsFalse(plan.SetPriority(0, "nearest"));
            for (int i = 0; i < 5; i++) Assert.IsTrue(plan.Toggle("d" + i));
            Assert.IsFalse(plan.Toggle("d5"));
            Assert.AreEqual(5, plan.Count);
            Assert.IsTrue(plan.SetPriority(0, "protect_ally"));
            Assert.IsTrue(plan.SetPriority(3, "strongest"));
            Assert.IsTrue(plan.SetPriority(4, "lowest_hp"));
            Assert.IsFalse(plan.SetPriority(4, "invented"));
            Assert.IsFalse(plan.Move(-1, 4));
            Assert.IsFalse(plan.Move(0, 5));
            Assert.IsTrue(plan.Move(0, 4));
            Assert.IsTrue(plan.Toggle("d1"));
            Assert.IsFalse(plan.Move(1, 2));
            Assert.IsTrue(plan.Move(3, 1));
            Assert.AreEqual(1, plan.SlotOf("d3"));
            Assert.AreEqual("protect_ally", plan.PriorityAt(4));
            var selection = plan.Build(read);
            CollectionAssert.AreEqual(new[] { "d4", "d3", "d2", "d0" }, selection.Team.Select(m => m.DragonId));
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 4 }, selection.Team.Select(m => m.Position));
            CollectionAssert.AreEqual(new[] { "lowest_hp", "strongest", "nearest", "protect_ally" },
                selection.Team.Select(m => m.TargetPriority));
            Assert.IsTrue(selection.Team.All(m => m.SkillOrder.Length == 0));
            Assert.IsNotEmpty(selection.BuildPayload(read));
            selection.Team[0].DragonId = "alias";
            Assert.AreEqual("d4", plan.DragonAt(0));
            Assert.IsTrue(plan.Toggle("d5"));
            Assert.AreEqual(3, plan.SlotOf("d5"));
            Assert.AreEqual("nearest", plan.PriorityAt(3));
        }

        [Test]
        public void Reconcile_keeps_other_slots_and_a_late_click_cannot_shorten_the_lineup()
        {
            var read = Read(4);
            var plan = new IslandBattlePlan();
            plan.Reconcile(read);
            foreach (var dragon in read.ActiveDragons) Assert.IsTrue(plan.Toggle(dragon.Id));
            read.ActiveDragons[0].Age = "baby";
            read.ActiveDragons[1].HealthMilli--;
            read.ActiveDragons[2].Activity = "working";
            read.ActiveDragons[3].Age = "adult";
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(3, plan.Build(read).Team.Single().Position);
            Assert.IsFalse(plan.Toggle("d0"));
            Assert.IsFalse(plan.Toggle("d1"));
            Assert.IsFalse(plan.Toggle("d2"));
            read.ActiveDragons = Array.Empty<SliceSnapshot.DragonRow>();
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.AreEqual(0, plan.Count);
        }

        [Test]
        public void Checkpoint_identity_is_captured_by_value_and_slot_choices_do_not_cross_sessions()
        {
            var read = Read();
            var plan = new IslandBattlePlan();
            plan.Reconcile(read);
            Assert.IsTrue(plan.Toggle("d0"));
            read.Revision++;
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.IsNotNull(plan.Build(read));
            read.AsOfMilliseconds++;
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.IsNotNull(plan.Build(read));
            read.Epoch++;
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.AreEqual(0, plan.Count);
            Assert.IsTrue(plan.Toggle("d0"));
            read.Uid = "other";
            Assert.IsNull(plan.Build(read));
            plan.Reconcile(read);
            Assert.AreEqual(0, plan.Count);
            foreach (var invalidate in new Action<SliceSnapshot>[]
                { s => s.ConfigVersion++, s => s.ServerReady = false, s => s.CompletedSteps = Array.Empty<string>() })
            {
                read = Read();
                plan.Reconcile(read);
                Assert.IsTrue(plan.Toggle("d0"));
                invalidate(read);
                Assert.IsNull(plan.Build(read));
                plan.Reconcile(read);
                Assert.IsFalse(plan.Toggle("d0"));
            }
        }

        // Encoded by Backend/vs2/lib/battle-replay.mjs for a 12-tick fixture.
        const string Win = "RFJWMQlFTkdJTkVfVjEBMQpsb2NhbC10ZXN0B1BWRV8wMDEMAQIAAA1zZXJ2ZXItZHJhZ29u0A/QD+CnEgEAB0VOTV8wMDGoRtAPkE4DAwsAAQoAAAcAAQgBAQ==";
        const string Loss = "RFJWMQlFTkdJTkVfVjEBMQpsb2NhbC10ZXN0B1BWRV8wMDEMAAIAAA1zZXJ2ZXItZHJhZ29u0A/QD+CnEgEAB0VOTV8wMDGoRtAPkE4DAwsBAKwCAAAHAAAIAQA=";

        static LocalBattleFrame Receipt(bool win) => new LocalBattleFrame
        {
            Phase = "Committed", BattleId = "local-test", StageId = "PVE_001", Ticks = 12,
            Outcome = win ? "win" : "loss", ReplayBytes = win ? 91 : 92, ReplayBase64 = win ? Win : Loss
        };

        [TestCase(true)]
        [TestCase(false)]
        public void Replay_is_independent_of_the_wallet_and_can_be_restarted(bool win)
        {
            var frame = Receipt(win);
            var playback = IslandBattlePlan.Decode(frame);
            Assert.NotNull(playback);
            playback.AdvanceTo(12);
            Assert.IsTrue(playback.Finished);
            Assert.IsTrue(playback.Units[win ? 1 : 0].Defeated);
            Assert.IsFalse(playback.Units[win ? 0 : 1].Defeated);
            Assert.AreEqual(win, playback.Replay.Win);
            var again = IslandBattlePlan.Decode(frame);
            Assert.AreEqual(0, again.Tick);
            Assert.IsFalse(again.Units.Any(u => u.Defeated));
            Assert.IsTrue(playback.Finished);
        }

        [Test]
        public void Stale_mismatched_or_corrupt_replay_yields_the_report_only()
        {
            Assert.IsNull(IslandBattlePlan.Decode(null));
            foreach (var invalidate in new Action<LocalBattleFrame>[]
            {
                f => f.Phase = "Waiting", f => f.Pending = true, f => f.ErrorCode = "BATTLE_BUSY",
                f => f.BattleId = "different", f => f.StageId = "PVE_002", f => f.Ticks++,
                f => f.Outcome = "loss", f => f.ReplayBytes++, f => f.ReplayBytes = 0,
                f => f.ReplayBase64 = null, f => f.ReplayBase64 = "!" + Win.Substring(1),
                f => f.ReplayBase64 = "A" + Win.Substring(1)
            })
            {
                var frame = Receipt(true);
                invalidate(frame);
                Assert.IsNull(IslandBattlePlan.Decode(frame));
            }
            var loss = Receipt(false);
            loss.Outcome = "unknown";
            Assert.IsNull(IslandBattlePlan.Decode(loss));
        }
    }
}
