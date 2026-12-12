using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class AuthoritativeIslandTests
    {
        static SliceSnapshot Snapshot(int step)
        {
            var s = BattleTestData.Snapshot();
            s.CompletedSteps = Enumerable.Range(1, step).Select(i => "TUT_" + i.ToString("D3")).ToArray();
            s.Buildings = new[] {
                new SliceSnapshot.BuildingRow { Id = "hq-server", DefinitionId = "BLD_001", X = -6, Y = 0, Level = 1, Rotation = 90 },
                new SliceSnapshot.BuildingRow { Id = "unknown-server", DefinitionId = "BLD_002", X = 0, Y = 0, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "nest-server", DefinitionId = "BLD_003", X = 6, Y = 0, Level = 1 },
                new SliceSnapshot.BuildingRow { Id = "farm-server", DefinitionId = "BLD_004", X = -6, Y = 6, Level = 1, BufferAmount = 200, BufferResource = "food" }
            };
            s.ActiveDragons[0].SpeciesId = "DRG_001"; s.ActiveDragons[0].Age = "baby";
            s.Eggs = new[] { new SliceSnapshot.EggRow { Id = "egg-server", SpeciesId = "DRG_001" } };
            s.Jobs = new[] { new SliceSnapshot.JobRow { Id = "hatch-server", Kind = "hatch", State = "ready", TargetId = "egg-server" } };
            s.TutorialState = new SliceSnapshot.TutorialRow { HasIntroStartedAt = true,
                IntroStartedAtMilliseconds = s.AsOfMilliseconds - 3000, StarterEggId = "egg-server",
                StarterHatchJobId = "hatch-server", StarterFarmId = "farm-server", StarterDragonId = BattleTestData.Dragon };
            return s;
        }

        static GameState State(SliceSnapshot s, bool ready = true)
        {
            var state = new GameState();
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = ready }));
            return state;
        }

        static LocalTransportFrame ClockFrame(SliceSnapshot s, long sample, long serverTime)
            => new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true,
                HasServerTime = true, ServerTimeSample = sample, ServerTimeMilliseconds = serverTime };

        [TestCase(0, "0%", "0%")]
        [TestCase(75750, "75,8%", "75.8%")]
        [TestCase(100000, "100%", "100%")]
        public void Verified_millistats_use_display_units_and_locale(int milli, string vi, string en)
        {
            Assert.AreEqual(vi, AuthoritativeIslandPresentation.Stat(milli, Lang.Vi));
            Assert.AreEqual(en, AuthoritativeIslandPresentation.Stat(milli, Lang.En));
        }

        [TestCase(-1)]
        [TestCase(100001)]
        [TestCase(int.MaxValue)]
        public void Invalid_millistats_are_not_clamped_to_a_valid_health_reading(int milli)
        {
            foreach (var lang in new[] { Lang.Vi, Lang.En })
                Assert.AreEqual(Loc.Get("ui.auth_island.value_unavailable", lang), AuthoritativeIslandPresentation.Stat(milli, lang));
        }

        [Test]
        public void Names_and_labels_do_not_require_a_scene_model_or_invent_unknown_catalog_values()
        {
            var s = Snapshot(11);
            var b = s.Buildings[1]; b.DefinitionId = "BLD_010";
            Assert.IsFalse(AuthoritativeIslandProjection.TryBuilding(s, b, Lang.En, out _));
            Assert.AreNotEqual("BLD_010", AuthoritativeIslandPresentation.BuildingName(s, b, Lang.En));
            Assert.AreNotEqual("DRG_001", AuthoritativeIslandPresentation.SpeciesName(s, "DRG_001", Lang.Vi));
            Assert.AreEqual("unmapped", AuthoritativeIslandPresentation.SpeciesName(s, "unmapped", Lang.En));
            s.ConfigVersion = 2;
            Assert.AreEqual("BLD_010", AuthoritativeIslandPresentation.BuildingName(s, b, Lang.Vi));
            Assert.AreEqual("DRG_001", AuthoritativeIslandPresentation.SpeciesName(s, "DRG_001", Lang.En));
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                foreach (var value in new[] { "baby", "juvenile", "adult" })
                    Assert.AreNotEqual("age." + value, AuthoritativeIslandPresentation.Age(value, lang));
                foreach (var value in new[] { "idle", "assigned", "breeding", "evolving", "battle_reserved", "away_mission" })
                    Assert.IsFalse(AuthoritativeIslandPresentation.Activity(value, lang).StartsWith("ui."));
                Assert.AreEqual(Loc.Get("ui.auth_island.value_unavailable", lang), AuthoritativeIslandPresentation.Activity("new-state", lang));
                Assert.AreEqual(Loc.Get("ui.auth_island.value_unavailable", lang), AuthoritativeIslandPresentation.Age("unknown", lang));
            }
        }

        [Test]
        public void Countdown_uses_read_server_time_and_does_not_restart_on_repeated_frame_or_empty_delta()
        {
            var s = Snapshot(11);
            long server = s.AsOfMilliseconds + 90000;
            s.Jobs[0].State = "started"; s.Jobs[0].HasEndAt = true; s.Jobs[0].EndAtMilliseconds = server + 1001;
            var state = new GameState(); var frame = ClockFrame(s, 1, server);
            Assert.IsTrue(state.Apply(frame));
            double monotonic = 10;
            var clock = new ReadPresentationClock(() => monotonic);
            Assert.IsTrue(clock.TryNow(state, out var now));
            Assert.AreEqual(server, now, "Snapshot watermark is deliberately 90 seconds older than the envelope clock");
            Assert.AreEqual(IslandJobTiming.Running, AuthoritativeIslandPresentation.Timing(s.Jobs[0], now, out var remaining));
            Assert.AreEqual(2, remaining, "A positive fractional second must not look finished");
            monotonic += 0.5;
            Assert.IsTrue(state.Apply(frame));
            Assert.IsTrue(clock.TryNow(state, out now));
            Assert.AreEqual(server + 500, now, "Re-export of the same verified sample must keep its first monotonic anchor");
            // Empty delta changes the read envelope time, not snapshot.as_of/revision.
            Assert.IsTrue(state.Apply(ClockFrame(s, 2, server + 1100)));
            Assert.IsTrue(clock.TryNow(state, out now));
            Assert.AreEqual(IslandJobTiming.AwaitServer, AuthoritativeIslandPresentation.Timing(s.Jobs[0], now, out remaining));
            Assert.AreEqual("started", state.Snapshot.Jobs[0].State);
            Assert.AreEqual(s.Revision, state.Snapshot.Revision);
            CollectionAssert.AreEqual(s.Wallet.Select(w => w.Amount), state.Snapshot.Wallet.Select(w => w.Amount));
        }

        [Test]
        public void New_read_with_identical_server_timestamp_does_not_restart_countdown()
        {
            var s = Snapshot(11); var state = new GameState();
            long server = s.AsOfMilliseconds + 1000;
            double monotonic = 10;
            var clock = new ReadPresentationClock(() => monotonic);
            Assert.IsTrue(state.Apply(ClockFrame(s, 1, server)));
            Assert.IsTrue(clock.TryNow(state, out _));
            monotonic = 12;
            Assert.IsTrue(state.Apply(ClockFrame(s, 2, server)));
            Assert.IsTrue(clock.TryNow(state, out var now));
            Assert.AreEqual(server + 2000, now);
            monotonic = 13;
            Assert.IsTrue(clock.TryNow(state, out now));
            Assert.AreEqual(server + 3000, now);
            Assert.IsTrue(state.Apply(ClockFrame(s, 1, server)));
            Assert.IsFalse(clock.TryNow(state, out _), "The newer read identity still fences older exports");
        }

        [Test]
        public void Missing_clock_pending_and_bad_samples_never_use_device_time_or_snapshot_watermark()
        {
            var s = Snapshot(11); var state = State(s);
            double monotonic = 100;
            var clock = new ReadPresentationClock(() => monotonic);
            Assert.IsFalse(clock.TryNow(state, out _));
            Assert.IsTrue(state.Apply(ClockFrame(s, 1, s.AsOfMilliseconds + 1000)));
            Assert.IsTrue(clock.TryNow(state, out _));
            state.BlockWrites("waiting for read"); monotonic += 10;
            Assert.IsFalse(clock.TryNow(state, out _));
            var pending = ClockFrame(s, 2, s.AsOfMilliseconds + 11000);
            pending.CanStart = false; pending.Pending = true;
            Assert.IsTrue(state.Apply(pending));
            Assert.IsFalse(clock.TryNow(state, out _));
            var beforeSnapshot = ClockFrame(s, 3, s.AsOfMilliseconds - 1);
            Assert.IsFalse(state.Apply(beforeSnapshot));
            Assert.IsFalse(state.CanWrite);
            Assert.IsFalse(clock.TryNow(state, out _));
            Assert.IsFalse(state.Apply(ClockFrame(s, 0, s.AsOfMilliseconds + 12000)));
            Assert.IsFalse(state.Apply(ClockFrame(s, 4, long.MaxValue)));
        }

        [Test]
        public void Clock_binding_changes_reanchor_but_regressing_samples_or_monotonic_time_fail_closed()
        {
            var s = Snapshot(11); var state = new GameState();
            double monotonic = 30; long server = s.AsOfMilliseconds + 1000;
            var clock = new ReadPresentationClock(() => monotonic);
            Assert.IsTrue(state.Apply(ClockFrame(s, 5, server)));
            Assert.IsTrue(clock.TryNow(state, out _));
            monotonic = 29;
            Assert.IsFalse(clock.TryNow(state, out _));
            monotonic = 31;
            Assert.IsTrue(state.Apply(ClockFrame(s, 4, server + 1000)));
            Assert.IsFalse(clock.TryNow(state, out _));
            Assert.IsTrue(state.Apply(ClockFrame(s, 6, server - 1)));
            Assert.IsFalse(clock.TryNow(state, out _));
            Assert.IsTrue(state.Apply(ClockFrame(s, 5, server + 1)));
            Assert.IsFalse(clock.TryNow(state, out _), "Changing the value of an already seen sample is invalid");
            s.Epoch++;
            Assert.IsTrue(state.Apply(ClockFrame(s, 1, server + 1000)));
            Assert.IsTrue(clock.TryNow(state, out var now));
            Assert.AreEqual(server + 1000, now);
        }

        [Test]
        public void Job_states_deadlines_and_unpublished_targets_are_reported_without_completion_inference()
        {
            var s = Snapshot(11); var job = s.Jobs[0];
            job.State = "started"; job.HasEndAt = true; job.EndAtMilliseconds = s.AsOfMilliseconds + 1000;
            Assert.AreEqual(IslandJobTiming.NeedClock, AuthoritativeIslandPresentation.Timing(job, null, out _));
            job.HasEndAt = false;
            Assert.AreEqual(IslandJobTiming.NoDeadline, AuthoritativeIslandPresentation.Timing(job, s.AsOfMilliseconds, out _));
            job.State = "queued";
            Assert.AreEqual(IslandJobTiming.Queued, AuthoritativeIslandPresentation.Timing(job, long.MaxValue, out _));
            job.State = "ready";
            Assert.AreEqual(IslandJobTiming.Ready, AuthoritativeIslandPresentation.Timing(job, null, out _));
            job.Kind = "build"; job.TargetId = "new-building-not-yet-in-snapshot";
            Assert.AreEqual(job.TargetId, AuthoritativeIslandPresentation.JobTarget(s, job, Lang.Vi));
            job.TargetId = s.Buildings[0].Id;
            Assert.AreEqual(AuthoritativeIslandPresentation.BuildingName(s, s.Buildings[0], Lang.En),
                AuthoritativeIslandPresentation.JobTarget(s, job, Lang.En));
        }

        [Test]
        public void Signed_anchors_preserve_server_ids_and_rotation_and_do_not_invent_unknown_models()
        {
            var s = Snapshot(8);
            Assert.IsTrue(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[0], Lang.Vi, out var hq));
            Assert.AreEqual("hq-server", hq.BuildingId);
            Assert.AreEqual(26, hq.X); Assert.AreEqual(32, hq.Y);
            Assert.IsTrue(hq.ServerAnchor); Assert.AreEqual(90, hq.ServerRotation);
            Assert.IsFalse(hq.Busy); Assert.IsFalse(hq.Bubble);
            Assert.IsFalse(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[1], Lang.En, out _));
            Assert.IsTrue(AuthoritativeIslandProjection.HasSelection(s, "building", "unknown-server"));
            s.Buildings[1].DefinitionId = "BLD_010";
            Assert.IsFalse(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[1], Lang.En, out _), "No generic model for unmapped catalog type");
            s.ConfigVersion = 2;
            Assert.IsFalse(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[0], Lang.En, out _));
        }

        [Test]
        public void Preview_uses_known_species_and_age_but_not_world_placement()
        {
            var s = Snapshot(6);
            var row = s.ActiveDragons[0];
            Assert.IsTrue(AuthoritativeIslandProjection.TryDragonPreview(s, row, out var vm));
            Assert.AreEqual(row.Id, vm.DragonId);
            Assert.AreEqual(AgeSize.Small, vm.Size); Assert.AreEqual("FAM_001", vm.FamilyId);
            row.Age = "juvenile";
            Assert.IsTrue(AuthoritativeIslandProjection.TryDragonPreview(s, row, out vm));
            Assert.AreEqual(AgeSize.Medium, vm.Size);
            row.SpeciesId = "not-in-catalog";
            Assert.IsFalse(AuthoritativeIslandProjection.TryDragonPreview(s, row, out _));
        }

        [TestCase(0, null, null)]
        [TestCase(1, null, null)]
        [TestCase(2, null, null)]
        [TestCase(3, null, null)]
        [TestCase(4, "building", "nest-server")]
        [TestCase(5, "job", "hatch-server")]
        [TestCase(6, "dragon", BattleTestData.Dragon)]
        [TestCase(7, null, null)]
        [TestCase(8, "building", "farm-server")]
        [TestCase(9, "dragon", BattleTestData.Dragon)]
        [TestCase(10, null, null)]
        public void Only_the_current_step_with_required_server_target_is_enabled(int step, string kind, string id)
        {
            var s = Snapshot(step);
            var state = State(s);
            Assert.AreEqual(IslandActionBlock.None, AuthoritativeIslandProjection.Action(state, kind, id));
            if (kind != null)
            {
                Assert.AreEqual(IslandActionBlock.SelectTarget, AuthoritativeIslandProjection.Action(state, kind, "other"));
                Assert.AreEqual(IslandActionBlock.SelectTarget, AuthoritativeIslandProjection.Action(state, null, null));
            }
            state.BlockWrites("offline");
            Assert.AreEqual(IslandActionBlock.NotReady, AuthoritativeIslandProjection.Action(state, kind, id));
        }

        [Test]
        public void Missing_target_waiting_hatch_and_completed_tutorial_fail_closed()
        {
            var s = Snapshot(5);
            s.Jobs[0].State = "started";
            s.Jobs[0].HasEndAt = false;
            Assert.AreEqual(IslandActionBlock.WaitRead, AuthoritativeIslandProjection.Action(State(s), "job", "hatch-server"));
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            Assert.AreEqual(IslandActionBlock.MissingTarget, AuthoritativeIslandProjection.Action(State(s), "job", "hatch-server"));
            s = Snapshot(8);
            s.TutorialState.StarterFarmId = "unknown-server";
            Assert.AreEqual(IslandActionBlock.MissingTarget, AuthoritativeIslandProjection.Action(State(s), "building", "unknown-server"));
            s = Snapshot(11);
            Assert.AreEqual(IslandActionBlock.Finished, AuthoritativeIslandProjection.Action(State(s), "building", "farm-server"));
        }

        [Test]
        public void Unchanged_checkpoint_does_not_deadlock_intro_or_started_hatch()
        {
            var s = Snapshot(1);
            s.TutorialState.IntroStartedAtMilliseconds = s.AsOfMilliseconds;
            var state = State(s);
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true }));
            Assert.AreEqual(IslandActionBlock.None, AuthoritativeIslandProjection.Action(state, null, null));
            s.TutorialState.HasIntroStartedAt = false;
            Assert.AreEqual(IslandActionBlock.MissingTarget, AuthoritativeIslandProjection.Action(State(s), null, null));

            s = Snapshot(5);
            s.Jobs[0].State = "started"; s.Jobs[0].HasEndAt = true;
            s.Jobs[0].EndAtMilliseconds = s.AsOfMilliseconds + 7000;
            state = State(s);
            Assert.AreEqual(IslandActionBlock.None, AuthoritativeIslandProjection.Action(state, "job", "hatch-server"));
            Assert.AreEqual(IslandActionBlock.SelectTarget, AuthoritativeIslandProjection.Action(state, "job", "other"));
            state.BlockWrites("offline");
            Assert.AreEqual(IslandActionBlock.NotReady, AuthoritativeIslandProjection.Action(state, "job", "hatch-server"));
        }

        [Test]
        public void Old_hud_cta_never_sends_the_next_step_after_a_read()
        {
            var first = Snapshot(0);
            var state = State(first);
            var shown = state.Snapshot;
            Assert.AreEqual(IslandActionBlock.None, AuthoritativeIslandProjection.PresentedAction(state, shown, null, null));
            var second = Snapshot(1);
            second.Revision++; second.AsOfMilliseconds++;
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = second, CanStart = true }));
            Assert.AreEqual(IslandActionBlock.NotReady, AuthoritativeIslandProjection.PresentedAction(state, shown, null, null));
            Assert.AreEqual(IslandActionBlock.None, AuthoritativeIslandProjection.PresentedAction(state, state.Snapshot, null, null));
            var newBinding = state.Snapshot; newBinding.Epoch++;
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = newBinding, CanStart = true }));
            Assert.AreEqual(IslandActionBlock.NotReady, AuthoritativeIslandProjection.PresentedAction(state, second, null, null));
        }

        [Test]
        public void Projection_never_changes_wallet_and_disappeared_rows_cannot_be_selected()
        {
            var s = Snapshot(8); var state = State(s);
            var before = state.Snapshot.Wallet.Select(w => w.Amount).ToArray();
            foreach (var b in state.Snapshot.Buildings) AuthoritativeIslandProjection.TryBuilding(state.Snapshot, b, Lang.En, out _);
            CollectionAssert.AreEqual(before, state.Snapshot.Wallet.Select(w => w.Amount));
            s.Revision++; s.AsOfMilliseconds++;
            s.Buildings = s.Buildings.Where(x => x.Id != "farm-server").ToArray();
            Assert.IsTrue(state.Apply(new LocalTransportFrame { HasSnapshot = true, Snapshot = s, CanStart = true }));
            Assert.IsFalse(AuthoritativeIslandProjection.HasSelection(state.Snapshot, "building", "farm-server"));
            Assert.AreEqual(IslandActionBlock.MissingTarget, AuthoritativeIslandProjection.Action(state, "building", "farm-server"));
        }
    }
}
