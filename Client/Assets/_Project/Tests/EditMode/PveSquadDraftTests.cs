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

        static PveSquadDraft SuggestionDraft(IslandState s, string stage = "PVE_006")
        {
            s.Account.HqLevel = 4;
            foreach (var id in new[] { "PVE_001", "PVE_002", "PVE_003", "PVE_004", "PVE_005" })
                s.Pve.FirstWins.Add(id);
            return new PveSquadDraft(s, DeepLink.Parse("pve_prep?stage=" + stage + "&draft=1"), Now, Rules);
        }

        static DragonState Candidate(string id, int level, string element, int health = 100) =>
            new DragonState { Id = id, Level = level, ElementPrimary = element, Age = AgeStage.Adult, Health = health };

        [Test]
        public void Suggestion_prefers_recommended_level_then_matchup_and_is_independent_of_roster_order()
        {
            var s = Family();
            s.Dragons.Clear();
            // Stage 6 recommends Lv12 and two dragons. Main enemy is wood.
            s.Dragons.AddRange(new[] {
                Candidate("under", 11, "fire"), Candidate("neutral", 20, "wood"),
                Candidate("counter-b", 12, "fire"), Candidate("counter-a", 12, "fire"),
            });
            var draft = SuggestionDraft(s);
            var plan = draft.SuggestedAdditions(s, Now, Rules);
            CollectionAssert.AreEqual(new[] { "counter-a", "counter-b", null, null, null }, plan);
            s.Dragons.Reverse();
            CollectionAssert.AreEqual(plan, draft.SuggestedAdditions(s, Now, Rules));
            Assert.IsNull(draft.At(0), "preview alone cannot modify a draft");
            var saved = s.Pve.LastLineup.ToArray();
            var gold = s.Balance("gold");
            string tactic = draft.Tactics;
            Assert.True(draft.ApplySuggestedAdditions(s, Now, Rules, plan));
            Assert.AreEqual("counter-a", draft.At(0));
            Assert.AreEqual("counter-b", draft.At(1));
            Assert.IsNull(draft.At(2));
            Assert.AreEqual(tactic, draft.Tactics);
            CollectionAssert.AreEqual(saved, s.Pve.LastLineup);
            Assert.AreEqual(gold, s.Balance("gold"));
            Assert.IsEmpty(s.Pending);
            Assert.IsFalse(draft.ApplySuggestedAdditions(s, Now, Rules, plan), "cannot apply the old plan twice");
            var rebuilt = new PveSquadDraft(s, draft.RebuildLink(), Now, Rules);
            Assert.AreEqual("counter-a", rebuilt.At(0));
            Assert.AreEqual("counter-b", rebuilt.At(1));
        }

        [Test]
        public void Suggestion_keeps_manual_positions_and_excludes_every_ineligible_or_preserved_dragon()
        {
            var s = Family();
            s.Dragons.Clear();
            var healthy = Candidate("healthy", 11, "wood", 40);
            var young = Candidate("baby", 99, "fire"); young.Age = AgeStage.Baby;
            var tired = Candidate("tired", 99, "fire", 39);
            var busy = Candidate("busy", 99, "fire"); busy.Task = new DragonTask { Kind = "build", EndAt = Now + 10 };
            var evolving = Candidate("evolving", 99, "fire"); evolving.Evolving = true;
            var parent = Candidate("manual", 8, "fire");
            s.Dragons.AddRange(new[] { healthy, young, tired, busy, evolving, parent });
            s.Preserved.Add(Candidate("preserved", 99, "fire"));
            var draft = SuggestionDraft(s);
            Assert.IsNull(draft.Toggle(s, Now, parent.Id));
            Assert.True(draft.Swap(0, parent.Id, 4));
            CollectionAssert.AreEqual(new[] { healthy.Id, null, null, null, null }, draft.SuggestedAdditions(s, Now, Rules));
            Assert.True(draft.ApplySuggestedAdditions(s, Now, Rules, draft.SuggestedAdditions(s, Now, Rules)));
            Assert.AreEqual(parent.Id, draft.At(4));
            Assert.AreEqual(healthy.Id, draft.At(0));
        }

        [Test]
        public void Stale_suggestion_is_atomic_and_does_not_replace_a_busy_or_locked_member()
        {
            var s = Family();
            var draft = SuggestionDraft(s);
            var plan = draft.SuggestedAdditions(s, Now, Rules);
            Assert.AreEqual(2, plan.Count(x => x != null));
            s.Dragon(plan[0]).Health = 39;
            Assert.IsFalse(draft.ApplySuggestedAdditions(s, Now, Rules, plan));
            Assert.IsNull(draft.At(0));
            Assert.IsNull(draft.At(1));
            var newPlan = draft.SuggestedAdditions(s, Now, Rules);
            Assert.AreNotEqual(plan[0], newPlan[0]);
            s.Pending.Add("battle");
            Assert.IsTrue(draft.SuggestedAdditions(s, Now, Rules).All(x => x == null));
            Assert.IsFalse(draft.ApplySuggestedAdditions(s, Now, Rules, newPlan));
            s.Pending.Clear();
            Assert.IsNull(draft.Toggle(s, Now, newPlan[0]));
            s.Dragon(newPlan[0]).Evolving = true;
            Assert.IsTrue(draft.SuggestedAdditions(s, Now, Rules).All(x => x == null));
            Assert.AreEqual(newPlan[0], draft.At(0), "never auto-remove a manually selected member");
            Assert.IsTrue(SuggestionDraft(s, "PVE_020").SuggestedAdditions(s, Now, Rules).All(x => x == null));
        }

        [Test]
        public void Suggestion_below_recommended_level_prefers_level_before_matchup_and_leaves_extra_slots_empty()
        {
            var s = Family();
            s.Dragons.Clear();
            s.Dragons.AddRange(new[] { Candidate("high", 11, "water"), Candidate("low", 10, "fire") });
            var draft = SuggestionDraft(s);
            CollectionAssert.AreEqual(new[] { "high", "low", null, null, null }, draft.SuggestedAdditions(s, Now, Rules));
        }

        [Test]
        public void Training_roundtrip_preserves_manual_slots_gaps_tactics_and_focus_through_replacement()
        {
            var s = Family();
            var draft = Open(s);
            draft.CycleTactics();
            Assert.True(draft.Swap(0, First, 4));
            var stack = new ScreenStack();
            stack.Open(DeepLink.Parse("pve"));
            stack.Open(draft.RebuildLink());
            var training = draft.TrainingLink(s, 4, First);
            Assert.NotNull(training);
            Assert.AreEqual(StackOp.ReplaceTop, stack.Open(training).Op);
            Assert.AreEqual("skills", stack.Top.ScreenId);
            Assert.AreEqual(First, stack.Top.Arg("id"));
            var target = PveSquadDraft.TrainingReturn(DeepLink.Parse(training.ToString()), Rules);
            Assert.AreEqual(StackOp.ReplaceTop, stack.Open(target).Op);
            var restored = new PveSquadDraft(s, target, Now, Rules);
            Assert.AreEqual(draft.StageId, restored.StageId);
            Assert.AreEqual(draft.Tactics, restored.Tactics);
            Assert.AreEqual(draft.FocusId, restored.FocusId);
            for (int i = 0; i < PveCatalog.TeamMax; i++) Assert.AreEqual(draft.At(i), restored.At(i));
            Assert.AreEqual(2, stack.Count);
            Assert.IsEmpty(s.Pending);
        }

        [Test]
        public void Training_return_rejects_non_draft_foreign_targets_and_stale_taps()
        {
            var s = Family();
            var draft = Open(s);
            Assert.IsNull(draft.TrainingLink(s, 0, Second));
            Assert.IsNull(draft.TrainingLink(s, -1, First));
            s.Pending.Add("battle");
            Assert.IsNull(draft.TrainingLink(s, 0, First));
            s.Pending.Clear();
            var training = draft.TrainingLink(s, 0, First);
            Assert.NotNull(training);
            foreach (string raw in new[] { "world_map", "pve_prep?stage=PVE_001", "pve_prep?draft=1&stage=invalid",
                "pve_prep?draft=1&stage=PVE_001&slot0=" + Second,
                "pve_prep?draft=1&stage=PVE_001&slot0=" + First + "&slot1=" + First })
            {
                var invalid = new DeepLink("skills", new System.Collections.Generic.Dictionary<string, string>
                    { { "id", First }, { "from", "pve_prep" }, { "return", raw } });
                Assert.IsNull(PveSquadDraft.TrainingReturn(invalid, Rules));
            }
            var gone = s.Dragon(First);
            s.Dragons.Remove(gone);
            s.Preserved.Add(gone);
            Assert.IsNull(draft.TrainingLink(s, 0, First));
            var restored = new PveSquadDraft(s, PveSquadDraft.TrainingReturn(training, Rules), Now, Rules);
            Assert.IsNull(restored.At(0), "only still eligible active members return");
            Assert.AreEqual(Young, restored.At(3));
        }

        [Test]
        public void Training_loadout_counts_only_unlocked_equipped_slots_and_distinguishes_work()
        {
            var s = Family();
            var d = s.Dragon(Young);
            d.Level = 12;
            d.Skills.Clear();
            d.Skills.Add(new DragonSkill { Id = "SKL_010", Slot = 1, Level = 2 });
            d.Skills.Add(new DragonSkill { Id = "SKL_006", Slot = 2 });
            d.Skills.Add(new DragonSkill { Id = "SKL_001", Slot = 4 });
            d.Skills.Add(new DragonSkill { Id = "SKL_002", Slot = 0 });
            Assert.AreEqual((1, 1, 1, 0), PveSquadDraft.Loadout(d, Rules));
            d.Skills.Add(new DragonSkill { Id = "unknown", Slot = 3 });
            Assert.AreEqual((1, 1, 0, 1), PveSquadDraft.Loadout(d, Rules));
            StringAssert.Contains("Quick Pounce Lv 2", PveSquadDraft.Skills(d, Lang.En, Rules));
            StringAssert.DoesNotContain("Diligence", PveSquadDraft.Skills(d, Lang.En, Rules));
            d.Skills.RemoveAll(x => x.Id == "unknown");
            d.Skills.Add(new DragonSkill { Id = "SKL_003", Slot = 3 });
            Assert.AreEqual((1, 1, 0, 1), PveSquadDraft.Loadout(d, Rules));
            Assert.AreEqual("Quick Pounce Lv 2", PveSquadDraft.Skills(d, Lang.En, Rules));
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
