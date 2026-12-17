using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class PveSquadDraftTests
    {
        const long Now = 1800000000;
        const string Young = "DRG_A3";
        const string First = "DRG_A4";
        const string Second = "DRG_A6";
        static readonly P1Rules Rules = P1Rules.Default;

        static IslandState Family()
        {
            var s = FakeIsland.CreateBreeding(Now);
            var d = s.Dragon(Young);
            d.Age = AgeStage.Juvenile;
            d.Health = d.Satiety = d.Energy = 100;
            d.ParentIds = new[] { First, Second };
            return s;
        }

        static PveSquadDraft Open(IslandState s, string id = Young, string stage = "PVE_001", string parent = First) =>
            new PveSquadDraft(s, DeepLink.Parse(PveSquadDraft.FamilyLink(stage, id, parent)), Now, Rules);

        [Test]
        public void Family_link_prefills_a_parent_in_front_and_child_in_back_without_mutating_the_team()
        {
            var s = Family();
            var before = s.Pve.LastLineup.ToArray();
            var draft = Open(s);
            Assert.AreEqual(First, draft.SelectedParent(s).Id);
            Assert.AreEqual(First, draft.At(0));
            Assert.IsNull(draft.At(1));
            Assert.AreEqual(Young, draft.At(3));
            var vm = draft.Preview(s, Now, Lang.Vi, Rules);
            Assert.IsTrue(vm.Fight.Enabled);
            StringAssert.Contains("lineup=DRG_A4,,,DRG_A3,&", vm.Fight.Payload);
            CollectionAssert.AreEqual(before, s.Pve.LastLineup);
            Assert.IsEmpty(s.Pending);
        }

        [Test]
        public void Family_link_skips_unfit_and_preserved_parents_and_never_replaces_a_missing_child()
        {
            var s = Family();
            s.Dragon(First).Health = 39;
            Assert.IsNull(Open(s).At(0), "do not substitute the other parent for a stale request");
            Assert.AreEqual(Second, PveSquadDraft.AvailableParent(s, s.Dragon(Young), Now).Id);
            Assert.AreEqual(Second, Open(s, parent: Second).At(0));
            var second = s.Dragon(Second);
            s.Dragons.Remove(second);
            s.Preserved.Add(second);
            Assert.IsNull(PveSquadDraft.AvailableParent(s, s.Dragon(Young), Now));
            var solo = new PveSquadDraft(s, DeepLink.Parse("pve_prep?stage=PVE_001&dragon=" + Young), Now, Rules);
            Assert.IsNull(solo.SelectedParent(s));
            Assert.AreEqual(Young, solo.At(0));
            s.Dragon(Young).Age = AgeStage.Baby;
            foreach (string bad in new[] { Young, Second, "", "released" })
            {
                var vm = Open(s, bad).Preview(s, Now, Lang.En, Rules);
                Assert.IsTrue(vm.Slots.All(x => x == null));
                Assert.IsFalse(vm.Fight.Enabled);
            }
        }

        [Test]
        public void Taps_recheck_the_slot_and_survive_a_localized_rebuild_without_restoring_removed_dragons()
        {
            var s = Family();
            var draft = Open(s);
            string tactics = draft.Tactics;
            draft.CycleTactics();
            Assert.AreNotEqual(tactics, draft.Tactics);
            draft.Remove(0, First);
            Assert.IsNull(draft.Toggle(s, Now, Second));
            draft.Remove(0, First);
            var restored = new PveSquadDraft(s, DeepLink.Parse(draft.RebuildLink().ToString()), Now, Rules);
            Assert.AreEqual(Second, restored.At(0));
            Assert.AreEqual(Young, restored.At(3));
            Assert.AreEqual(Second, restored.SelectedParent(s).Id);
            Assert.AreEqual(draft.Tactics, restored.Tactics);
            Assert.AreEqual(tactics, s.Pve.Tactics);
            s.Dragon(Young).Task = new DragonTask { Kind = "build", EndAt = Now + 5 };
            Assert.IsFalse(restored.Preview(s, Now, Lang.En, Rules).Fight.Enabled);
            Assert.IsNull(restored.Toggle(s, Now, Young), "a busy selected member can leave");
            Assert.AreEqual("ui.prep.reason.busy", restored.Toggle(s, Now, Young));
            Assert.IsNull(restored.SelectedParent(s));
        }

        [Test]
        public void Restore_drops_duplicates_and_unavailable_IDs_and_prevents_locked_stage_dispatch()
        {
            var s = Family();
            s.Pve.LastLineup = new[] { Young, "missing", Young, Second, First };
            s.Dragon(Second).Evolving = true;
            var draft = Open(s, Young, "PVE_020");
            draft.FillLast(s, Now);
            var vm = draft.Preview(s, Now, Lang.Vi, Rules);
            Assert.IsFalse(vm.Fight.Enabled);
            CollectionAssert.AreEqual(new[] { Young, null, null, null, First }, vm.Slots.Select(x => x?.DragonId).ToArray());
            s.Dragons.Remove(s.Dragon(Young));
            StringAssert.DoesNotContain(Young, draft.Preview(s, Now, Lang.En, Rules).Fight.Payload);
            Assert.IsNull(draft.At(0));
        }

        [Test]
        public void Drag_swaps_or_moves_without_losing_members_and_rejects_retired_or_invalid_targets()
        {
            var s = Family();
            var draft = Open(s);
            Assert.IsTrue(draft.Swap(0, First, 3));
            Assert.AreEqual(Young, draft.At(0));
            Assert.AreEqual(First, draft.At(3));
            Assert.IsTrue(draft.Swap(3, First, 4));
            Assert.IsNull(draft.At(3));
            Assert.IsFalse(draft.Swap(0, First, 2), "stale drag cannot move the replacement");
            Assert.IsFalse(draft.Swap(0, Young, 5));
            Assert.IsFalse(draft.Swap(-1, Young, 0));
            Assert.IsFalse(draft.Swap(1, null, 1));
            StringAssert.Contains("lineup=DRG_A3,,,,DRG_A4&", draft.Preview(s, Now, Lang.En, Rules).Fight.Payload);
            draft.Remove(4, First);
            Assert.IsNull(draft.SelectedParent(s));
            Assert.AreEqual(Young, draft.At(0));
        }

        [Test]
        public void Combat_loadout_filters_unlearned_work_and_locked_slots_and_results_use_actual_credit()
        {
            var d = Family().Dragon(Young);
            d.Level = 1;
            d.Skills.Clear();
            d.Skills.Add(new DragonSkill { Id = "SKL_001", Slot = 0 });
            d.Skills.Add(new DragonSkill { Id = "SKL_006", Slot = 1 });
            d.Skills.Add(new DragonSkill { Id = "SKL_057", Slot = 3 });
            Assert.AreEqual(Loc.Get("ui.prep.no_skills", Lang.En), PveSquadDraft.Skills(d, Lang.En, Rules));
            d.Skills.Add(new DragonSkill { Id = "SKL_010", Slot = 2, Level = 3 });
            Assert.AreEqual("Quick Pounce Lv 3", PveSquadDraft.Skills(d, Lang.En, Rules));
            var result = new BattleOutcome { Win = true, Xp = 100 };
            result.Progress[Young] = (1, 2, 75);
            result.Progress[First] = (40, 40, 0);
            StringAssert.Contains("+75 XP", PveSquadDraft.Progress(result, Young, Lang.Vi));
            StringAssert.Contains("1 → 2", PveSquadDraft.Progress(result, Young, Lang.En));
            StringAssert.Contains("+0 XP", PveSquadDraft.Progress(result, First, Lang.Vi));
            Assert.IsNull(PveSquadDraft.Progress(result, "missing", Lang.En));
        }
    }
}
