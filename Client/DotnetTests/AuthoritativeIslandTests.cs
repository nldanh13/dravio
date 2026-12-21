using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Navigation;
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

        [Test]
        public void Harvest_controls_agree_on_production_even_when_the_buffer_is_empty()
        {
            var s = Snapshot(11);
            var farm = s.Buildings.Single(b => b.Id == "farm-server");
            s.Wallet = new[] { "gold", "food" }.Select(id => new SliceSnapshot.WalletRow { Id = id }).ToArray();
            Assert.IsTrue(LocalConstructionPresentation.IsProducer(s, farm));
            farm.BufferAmount = 0;
            Assert.IsTrue(LocalConstructionPresentation.IsProducer(s, farm));
            farm.BufferResource = "gold";
            Assert.IsFalse(LocalConstructionPresentation.IsProducer(s, farm));
            farm.BufferResource = "";
            Assert.IsFalse(LocalConstructionPresentation.IsProducer(s, farm));
        }

        [Test]
        public void Daily_title_uses_the_reviewed_threshold_and_never_relabels_unknown_quests()
        {
            var s = Snapshot(11);
            var q = new SliceSnapshot.QuestRow { Id = "DLY_04", Progress = 216 };
            Assert.AreEqual("Thu 200 thức ăn", LocalConstructionPresentation.QuestName(s, q, Lang.Vi));
            Assert.AreEqual("Collect 200 food", LocalConstructionPresentation.QuestName(s, q, Lang.En));
            s.ConfigVersion = 2;
            Assert.AreEqual(q.Id, LocalConstructionPresentation.QuestName(s, q, Lang.Vi));
            s.ConfigVersion = 1;
            q.Id = "DLY_future";
            Assert.AreEqual(q.Id, LocalConstructionPresentation.QuestName(s, q, Lang.En));
        }

        [Test]
        public void The_next_hq_goal_needs_a_known_affordable_upgrade_and_an_idle_island()
        {
            var s = Snapshot(11);
            s.HqLevel = 1;
            s.Wallet = new[] { "wood", "stone", "gold", "food", "crystal" }
                .Select(id => new SliceSnapshot.WalletRow { Id = id, Amount = 20000 }).ToArray();
            Assert.IsFalse(LocalConstructionPresentation.TryHqGoal(s, out _, out _));
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            Assert.IsTrue(LocalConstructionPresentation.TryHqGoal(s, out var id, out var next));
            Assert.AreEqual("hq-server", id);
            Assert.AreEqual(2, next);
            foreach (var wallet in s.Wallet) wallet.Reserved = wallet.Amount;
            Assert.IsFalse(LocalConstructionPresentation.TryHqGoal(s, out _, out _));
            foreach (var wallet in s.Wallet) wallet.Reserved = 0;
            s.ServerReady = false;
            Assert.IsFalse(LocalConstructionPresentation.TryHqGoal(s, out _, out _));
            s.ServerReady = true;
            s.ConfigVersion = 2;
            Assert.IsFalse(LocalConstructionPresentation.TryHqGoal(s, out _, out _));
            s.ConfigVersion = 1;
            s.CompletedSteps = Snapshot(10).CompletedSteps;
            Assert.IsFalse(LocalConstructionPresentation.TryHqGoal(s, out _, out _));
        }

        [Test]
        public void Due_builds_share_one_read_without_local_completion_or_polling()
        {
            var snapshot = Snapshot(11);
            long end = snapshot.AsOfMilliseconds + 5000;
            var create = new SliceSnapshot.JobRow { Id = "create", Kind = "build", State = "started",
                HasEndAt = true, EndAtMilliseconds = end, TargetId = "not-published" };
            var upgrade = new SliceSnapshot.JobRow { Id = "upgrade", Kind = "build", State = "started",
                HasEndAt = true, EndAtMilliseconds = end, TargetId = "farm-server" };
            snapshot.Jobs = new[] { create, upgrade };
            var refresh = new LocalBuildRefresh();
            Assert.IsFalse(refresh.TakeDue(snapshot, null));
            Assert.IsFalse(refresh.TakeDue(snapshot, end - 1));
            Assert.IsTrue(refresh.TakeDue(snapshot, end));
            Assert.AreEqual("started", create.State);
            Assert.IsFalse(snapshot.Buildings.Any(b => b.Id == create.TargetId));
            Assert.AreEqual(1, snapshot.Buildings.Single(b => b.Id == upgrade.TargetId).Level);
            snapshot.Revision++;
            snapshot.Jobs = new[] { upgrade, create };
            Assert.IsFalse(refresh.TakeDue(snapshot, end - 1));
            Assert.IsFalse(refresh.TakeDue(snapshot, end + 60000), "Unchanged deadlines must not loop");
            upgrade.EndAtMilliseconds += 100000;
            Assert.IsFalse(refresh.TakeDue(snapshot, end + 60001));
            Assert.IsTrue(refresh.TakeDue(snapshot, upgrade.EndAtMilliseconds));
            Assert.IsFalse(refresh.TakeDue(snapshot, upgrade.EndAtMilliseconds));
            snapshot.Epoch++;
            Assert.IsTrue(refresh.TakeDue(snapshot, upgrade.EndAtMilliseconds));
        }

        [Test]
        public void Build_read_requires_a_ready_post_tutorial_build_with_a_verified_deadline()
        {
            var snapshot = Snapshot(10);
            var job = snapshot.Jobs.Single();
            long now = snapshot.AsOfMilliseconds;
            job.HasEndAt = true;
            job.EndAtMilliseconds = now;
            job.State = "started";
            job.Kind = "build";
            var refresh = new LocalBuildRefresh();
            Assert.IsFalse(refresh.TakeDue(snapshot, now));
            snapshot.CompletedSteps = Snapshot(11).CompletedSteps;
            snapshot.ServerReady = false;
            Assert.IsFalse(refresh.TakeDue(snapshot, now));
            snapshot.ServerReady = true;
            job.Kind = "hatch";
            Assert.IsFalse(refresh.TakeDue(snapshot, now));
            job.Kind = "build";
            job.State = "queued";
            Assert.IsFalse(refresh.TakeDue(snapshot, now));
            job.State = "started";
            job.HasEndAt = false;
            Assert.IsFalse(refresh.TakeDue(snapshot, now));
            job.HasEndAt = true;
            Assert.IsFalse(refresh.TakeDue(snapshot, long.MaxValue));
            Assert.IsTrue(refresh.TakeDue(snapshot, now));
        }

        [Test]
        public void Collection_needs_a_real_buffer_and_the_same_checkpoint()
        {
            var snapshot = Snapshot(11);
            var hq = snapshot.Buildings.First();
            var collect = LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, hq.Id);
            foreach (string value in new[] { null, "", "  ", "unknown" })
            {
                hq.BufferResource = value;
                Assert.IsFalse(LocalP1Command.HasProductionBuffer(snapshot, hq));
                Assert.AreEqual(LocalP1Block.InvalidInput, collect.Check(snapshot, true));
            }
            var farm = snapshot.Buildings.Single(b => b.Id == "farm-server");
            collect = LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, farm.Id);
            Assert.AreEqual(LocalP1Block.None, collect.Check(snapshot, true));
            farm.BufferAmount = -1;
            Assert.AreEqual(LocalP1Block.InvalidInput, collect.Check(snapshot, true));
            farm.BufferAmount = 0;
            Assert.AreEqual(LocalP1Block.None, collect.Check(snapshot, true), "Server settles elapsed production on collection");
            Assert.AreEqual(LocalP1Block.NotReady, collect.Check(snapshot, false));
            snapshot.Revision++;
            Assert.AreEqual(LocalP1Block.StaleCheckpoint, collect.Check(snapshot, true));
        }

        const IslandHudCapabilities HudRoutes = IslandHudCapabilities.Overview | IslandHudCapabilities.Wallet |
            IslandHudCapabilities.Build | IslandHudCapabilities.Jobs | IslandHudCapabilities.Quests |
            IslandHudCapabilities.Dragons | IslandHudCapabilities.Settings;

        [Test]
        public void Shared_hud_uses_verified_identity_and_wallet_without_inventing_leader_progression_or_builders()
        {
            var snapshot = Snapshot(11);
            snapshot.HqLevel = 10;
            snapshot.TutorialState.HasLeader = true;
            snapshot.TutorialState.LeaderName = "Bạch Long";
            snapshot.TutorialState.LeaderTemplate = "f";
            snapshot.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            var gold = snapshot.Wallet.Single(w => w.Id == "gold"); gold.Amount = 10000; gold.Reserved = 125;
            var food = snapshot.Wallet.Single(w => w.Id == "food"); food.Amount = 1000; food.Reserved = 100;
            var state = State(snapshot);

            var hud = AuthoritativeIslandHudProjection.Build(state, null, Lang.Vi, HudRoutes);

            Assert.AreEqual("Bạch Long", hud.LeaderName);
            Assert.AreEqual("f", hud.LeaderTemplate);
            Assert.AreEqual("island", hud.AvatarTarget);
            Assert.AreEqual("resource_ledger", hud.ResourceTarget);
            Assert.IsNull(hud.LevelText, "HQ10 is not evidence of leader level 10");
            Assert.IsFalse(hud.HasXp);
            Assert.AreEqual(0, hud.Builders.Count, "No jobs does not prove idle or locked builder capacity");
            CollectionAssert.AreEqual(new[] { "gold", "food", "wood", "stone", "crystal", "diamond" },
                hud.Resources.Select(r => r.ResourceId));
            var shownGold = hud.Resources.Single(r => r.ResourceId == "gold");
            Assert.AreEqual(10000, shownGold.AmountExact);
            Assert.AreEqual("10K", shownGold.AmountText);
            Assert.AreEqual(125, shownGold.ReservedExact);
            Assert.AreEqual("Giữ chỗ: 125", shownGold.ReservedText);
            Assert.AreEqual("1.000", hud.Resources.Single(r => r.ResourceId == "food").AmountText);
            Assert.AreEqual("Giữ chỗ: 100", hud.Resources.Single(r => r.ResourceId == "food").ReservedText);
            shownGold.AmountExact = 1;
            Assert.AreEqual(10000, state.Snapshot.Wallet.Single(w => w.Id == "gold").Amount);
            Assert.AreEqual(snapshot.Revision, state.Snapshot.Revision);
        }

        [TestCase(1)]
        [TestCase(9)]
        public void Shared_hud_respects_resource_gates_and_does_not_publish_missing_leader_identity(int hq)
        {
            var snapshot = Snapshot(11);
            snapshot.HqLevel = hq;
            snapshot.TutorialState.HasLeader = false;
            snapshot.TutorialState.LeaderName = "Unpublished name";
            snapshot.TutorialState.LeaderTemplate = "m";
            var hud = AuthoritativeIslandHudProjection.Build(State(snapshot), null, Lang.En, HudRoutes);
            Assert.IsNull(hud.LeaderName);
            Assert.IsNull(hud.LeaderTemplate);
            Assert.IsNull(hud.AvatarTarget);
            CollectionAssert.AreEqual(new[] { "gold", "food", "wood", "stone", "diamond" }, hud.Resources.Select(r => r.ResourceId));

            var tutorial = Snapshot(8); tutorial.HqLevel = 10;
            hud = AuthoritativeIslandHudProjection.Build(State(tutorial), null, Lang.En, HudRoutes);
            Assert.IsTrue(hud.TutorialMode);
            CollectionAssert.AreEqual(new[] { "gold", "food" }, hud.Resources.Select(r => r.ResourceId));
            Assert.IsEmpty(hud.Side);
            Assert.IsEmpty(hud.Main);
        }

        [Test]
        public void Shared_hud_navigation_requires_host_capabilities_and_badges_use_received_rows()
        {
            var snapshot = Snapshot(11);
            snapshot.TutorialState.HasLeader = true;
            snapshot.TutorialState.LeaderName = "Mộc Long";
            snapshot.TutorialState.LeaderTemplate = "m";
            snapshot.Quests = new[] {
                new SliceSnapshot.QuestRow { Id = "quest-one", PeriodId = "today", Claimable = true },
                new SliceSnapshot.QuestRow { Id = "quest-one", PeriodId = "yesterday", Claimable = true, Claimed = true },
                new SliceSnapshot.QuestRow { Id = "quest-two", PeriodId = "today" },
                new SliceSnapshot.QuestRow { Id = "quest-three", PeriodId = "current", Claimable = true }
            };
            var state = State(snapshot);
            var caps = IslandHudCapabilities.Jobs | IslandHudCapabilities.Quests | IslandHudCapabilities.Dragons;
            var hud = AuthoritativeIslandHudProjection.Build(state, null, Lang.En, caps);
            CollectionAssert.AreEqual(new[] { "quest", "dragon_list", "todo" }, hud.Side.Concat(hud.Main).Select(b => b.Target));
            Assert.AreEqual(2, hud.Side.Single(b => b.Target == "quest").BadgeCount);
            Assert.AreEqual(1, hud.Main.Single(b => b.Target == "todo").BadgeCount);
            Assert.AreEqual("Jobs", hud.Main.Single(b => b.Target == "todo").LabelText);
            Assert.IsNull(hud.AvatarTarget);
            Assert.IsNull(hud.ResourceTarget);
            Assert.IsNull(hud.Builders.Single().Target);

            hud = AuthoritativeIslandHudProjection.Build(state, null, Lang.En, HudRoutes);
            CollectionAssert.AreEquivalent(new[] { "quest", "settings", "build_catalog", "dragon_list", "todo" },
                hud.Side.Concat(hud.Main).Select(b => b.Target));
            Assert.IsTrue(hud.Side.Concat(hud.Main).All(b => b.Enabled));
            Assert.IsFalse(hud.Side.Concat(hud.Main).Any(b => b.Target == "mail" || b.Target == "bag" ||
                b.Target == "codex" || b.Target == "pve" || b.Target == "world_map"));
            var focus = DeepLink.Parse(hud.Builders.Single().Target);
            Assert.IsTrue(focus.TryIslandFocus(out var kind, out var id));
            Assert.AreEqual("job", kind); Assert.AreEqual("hatch-server", id);
        }

        [Test]
        public void Shared_hud_lists_real_jobs_without_progress_percent_or_inferred_completion()
        {
            var snapshot = Snapshot(11);
            long server = snapshot.AsOfMilliseconds + 1000;
            snapshot.Jobs = new[] {
                new SliceSnapshot.JobRow { Id = "elapsed", Kind = "build", State = "started", TargetId = "unpublished-building",
                    HasEndAt = true, EndAtMilliseconds = server - 1 },
                new SliceSnapshot.JobRow { Id = "ready", Kind = "hatch", State = "ready", TargetId = "egg-server" },
                new SliceSnapshot.JobRow { Id = "running", Kind = "build", State = "started", TargetId = "hq-server",
                    HasEndAt = true, EndAtMilliseconds = server + 1001 },
                new SliceSnapshot.JobRow { Id = "queued", Kind = "build", State = "queued", TargetId = "unpublished-other" }
            };
            var state = new GameState();
            Assert.IsTrue(state.Apply(ClockFrame(snapshot, 1, server)));

            var hud = AuthoritativeIslandHudProjection.Build(state, server, Lang.En, HudRoutes);

            CollectionAssert.AreEqual(new[] { "elapsed", "ready", "running", "queued" }, hud.Builders.Select(j => j.JobId));
            Assert.IsTrue(hud.Builders.All(j => !j.HasProgress));
            Assert.AreEqual(SlotState.Running, hud.Builders[0].State);
            Assert.AreEqual("The expected time has arrived. Refresh to check completion.", hud.Builders[0].DetailText);
            StringAssert.Contains("unpublished-building", hud.Builders[0].TitleText);
            Assert.AreEqual(SlotState.Done, hud.Builders[1].State);
            Assert.AreEqual("Server reports ready", hud.Builders[1].DetailText);
            Assert.AreEqual(2, hud.Builders[2].RemainingSeconds);
            Assert.AreEqual("About 00:02 remaining", hud.Builders[2].DetailText);
            Assert.AreEqual("Queued", hud.Builders[3].DetailText);
            Assert.AreEqual("started", state.Snapshot.Jobs[0].State);
            Assert.AreEqual(snapshot.Revision, state.Snapshot.Revision);
        }

        [TestCase("error")]
        [TestCase("pending")]
        [TestCase("stale")]
        public void Shared_hud_keeps_cached_assets_read_only_and_discards_stale_clock_estimates(string blockedBy)
        {
            var snapshot = Snapshot(11);
            snapshot.Revision = 20;
            long server = snapshot.AsOfMilliseconds + 1000;
            snapshot.Jobs[0].State = "started";
            snapshot.Jobs[0].HasEndAt = true;
            snapshot.Jobs[0].EndAtMilliseconds = server + 60000;
            var state = new GameState();
            Assert.IsTrue(state.Apply(ClockFrame(snapshot, 1, server)));
            var before = AuthoritativeIslandHudProjection.Build(state, server, Lang.En, HudRoutes);
            Assert.AreEqual("About 01:00 remaining", before.Builders.Single().DetailText);

            if (blockedBy == "error") state.BlockWrites("Connection unavailable", LocalConnectionReason.BackendUnavailable);
            else if (blockedBy == "pending") Assert.IsTrue(state.Apply(new LocalTransportFrame {
                HasSnapshot = true, Snapshot = snapshot, Pending = true, Status = "Pending" }));
            else
            {
                var stale = state.Snapshot; stale.Revision--;
                stale.Wallet.Single(w => w.Id == "food").Amount++;
                Assert.IsFalse(state.Apply(ClockFrame(stale, 2, server)));
            }

            var hud = AuthoritativeIslandHudProjection.Build(state, server, Lang.En, HudRoutes);

            Assert.IsFalse(state.CanWrite);
            Assert.IsFalse(state.HasServerTime);
            CollectionAssert.AreEqual(before.Resources.Select(r => (r.ResourceId, r.AmountExact, r.ReservedExact)),
                hud.Resources.Select(r => (r.ResourceId, r.AmountExact, r.ReservedExact)));
            Assert.AreEqual("Refresh to update the remaining time.", hud.Builders.Single().DetailText);
            Assert.AreEqual(SlotState.Running, hud.Builders.Single().State);
            Assert.IsFalse(hud.Builders.Single().HasProgress);
            Assert.IsTrue(hud.Side.Concat(hud.Main).All(b => b.Enabled), "Read-only panel navigation does not authorize commands");
            Assert.AreEqual(snapshot.Revision, state.Snapshot.Revision);
        }

        [Test]
        public void Shared_hud_without_a_checkpoint_has_no_invented_identity_assets_or_navigation()
        {
            foreach (var state in new[] { null, new GameState() })
            {
                var hud = AuthoritativeIslandHudProjection.Build(state, 1800000000000, Lang.En, HudRoutes);
                Assert.IsTrue(hud.TutorialMode);
                Assert.IsNull(hud.LeaderName);
                Assert.IsNull(hud.LeaderTemplate);
                Assert.IsNull(hud.LevelText);
                Assert.IsFalse(hud.HasXp);
                Assert.IsNull(hud.AvatarTarget);
                Assert.IsNull(hud.ResourceTarget);
                Assert.IsEmpty(hud.Resources);
                Assert.IsEmpty(hud.Builders);
                Assert.IsEmpty(hud.Side);
                Assert.IsEmpty(hud.Main);
            }
        }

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
            Assert.IsTrue(AuthoritativeIslandProjection.TryBuilding(s, b, Lang.En, out var crystal));
            Assert.AreEqual(AuthoritativeIslandPresentation.BuildingName(s, b, Lang.En), crystal.NameText);
            b.DefinitionId = "BLD_012"; // Island mesh exists, but no P1 catalog record.
            Assert.IsFalse(AuthoritativeIslandProjection.TryBuilding(s, b, Lang.En, out _));
            b.DefinitionId = "BLD_010";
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
            // The starter builder's hut has no catalog record but its own mesh, size and name.
            Assert.IsTrue(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[1], Lang.En, out var hut));
            Assert.AreEqual(2, hut.Footprint);
            Assert.AreEqual(Loc.Get("ui.local_p1.builder_hut", Lang.En), hut.NameText);
            Assert.IsTrue(AuthoritativeIslandProjection.HasSelection(s, "building", "unknown-server"));
            s.Buildings[1].DefinitionId = "BLD_010";
            Assert.IsTrue(AuthoritativeIslandProjection.TryBuilding(s, s.Buildings[1], Lang.En, out _), "Crystal mine has its own mesh");
            s.Buildings[1].DefinitionId = "BLD_999";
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

        static List<SceneBuildingVM> VisibleBuildings(SliceSnapshot snapshot)
        {
            var list = new List<SceneBuildingVM>();
            foreach (var row in snapshot.Buildings)
                if (AuthoritativeIslandProjection.TryBuilding(snapshot, row, Lang.En, out var model)) list.Add(model);
            return list;
        }

        [Test]
        public void Island_homes_are_stable_and_allow_room_to_wander_without_moving_the_snapshot()
        {
            var s = Snapshot(11);
            s.ActiveDragons = Enumerable.Range(1, 4).Select(i => new SliceSnapshot.DragonRow {
                Id = "dragon-" + i, SpeciesId = "DRG_001", Age = "adult", Activity = "idle",
                HealthMilli = 100000, SatietyMilli = 100000, EnergyMilli = 100000
            }).Reverse().ToArray();
            s.OwnedCount = s.ActiveDragons.Length;
            var buildings = VisibleBuildings(s);
            var first = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi);
            Assert.AreEqual(4, first.Count);
            Assert.AreEqual("dragon-4", s.ActiveDragons[0].Id);
            Assert.AreEqual("dragon-1", first[0].DragonId);
            Assert.AreEqual(AgeSize.Large, first[0].Size);
            foreach (var d in first)
            {
                Assert.That(d.X, Is.InRange(19f, 45f));
                Assert.That(d.Z, Is.InRange(19f, 45f));
                Assert.IsFalse(buildings.Any(b => d.X > b.X - 3 && d.X < b.X + b.Footprint + 3 &&
                                                  d.Z > b.Y - 3 && d.Z < b.Y + b.Footprint + 3));
                Assert.IsFalse(first.Any(other => other != d && Math.Abs(other.X - d.X) < 6 && Math.Abs(other.Z - d.Z) < 6));
            }
            Array.Reverse(s.ActiveDragons);
            buildings.Reverse();
            var next = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En);
            CollectionAssert.AreEqual(first.Select(d => (d.DragonId, d.X, d.Z)), next.Select(d => (d.DragonId, d.X, d.Z)));
            buildings.Add(new SceneBuildingVM { X = (int)first[0].X, Y = (int)first[0].Z, Footprint = 3 });
            Assert.IsFalse(AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En)
                .Any(d => d.X == first[0].X && d.Z == first[0].Z), "A newly published building takes precedence");
        }

        [Test]
        public void Island_only_shows_known_active_idle_dragons_after_tutorial_and_never_falls_back_to_the_origin()
        {
            var s = Snapshot(10);
            var buildings = VisibleBuildings(s);
            List<SceneDragonVM> Scene() => AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi);
            Assert.IsEmpty(Scene());
            s.CompletedSteps = Snapshot(11).CompletedSteps;
            s.ServerReady = false;
            Assert.IsEmpty(Scene());
            s.ServerReady = true;
            s.ConfigVersion = 2;
            Assert.IsEmpty(Scene());
            s.ConfigVersion = 1;
            var dragon = s.ActiveDragons.Single();
            Assert.AreEqual(AgeSize.Small, Scene().Single().Size);
            dragon.Age = "juvenile";
            Assert.AreEqual(AgeSize.Medium, Scene().Single().Size);
            dragon.Activity = "working";
            Assert.IsEmpty(Scene());
            dragon.Activity = "idle";
            dragon.SpeciesId = "unknown";
            Assert.IsEmpty(Scene());
            Assert.IsTrue(AuthoritativeIslandProjection.HasSelection(s, "dragon", dragon.Id));
            dragon.SpeciesId = "DRG_001";
            buildings.Add(new SceneBuildingVM { X = 16, Y = 16, Footprint = 32 });
            Assert.IsEmpty(Scene());
            buildings.Clear();
            Assert.IsEmpty(Scene());
        }

        [Test]
        public void Rest_preferences_reserve_space_before_defaults_and_resolve_conflicts_by_id()
        {
            var s = Snapshot(11);
            s.ActiveDragons = new[] { "c", "a", "b" }.Select(id => new SliceSnapshot.DragonRow {
                Id = id, Activity = "idle", Age = "adult", SpeciesId = "DRG_001"
            }).ToArray();
            s.OwnedCount = s.ActiveDragons.Length;
            var buildings = VisibleBuildings(s);
            var automatic = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi);
            var reserved = ((int)automatic[0].X, (int)automatic[0].Z);
            var saved = new Dictionary<string, (int X, int Z)> { ["c"] = reserved, ["b"] = reserved };
            var homes = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, homes.Select(d => d.DragonId));
            Assert.AreEqual(reserved, ((int)homes[1].X, (int)homes[1].Z));
            foreach (var d in homes)
                Assert.IsTrue(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, d.DragonId, (int)d.X, (int)d.Z));
            Assert.IsFalse(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, "a", reserved.Item1, reserved.Item2));
            Assert.IsFalse(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, "missing", 19, 19));

            Array.Reverse(s.ActiveDragons);
            var next = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi, saved);
            CollectionAssert.AreEqual(homes.Select(d => (d.DragonId, d.X, d.Z)), next.Select(d => (d.DragonId, d.X, d.Z)));
            s.ActiveDragons.Single(d => d.Id == "b").Activity = "working";
            Assert.IsFalse(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, "b", reserved.Item1, reserved.Item2));
            var remaining = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved);
            var c = remaining.Single(d => d.DragonId == "c");
            Assert.AreEqual(reserved, ((int)c.X, (int)c.Z));
        }

        [Test]
        public void Dense_islands_use_the_last_safe_gap_when_the_saved_home_is_occupied()
        {
            var s = Snapshot(11);
            var buildings = VisibleBuildings(s);
            // Leave only (19,19) clear, between the normal HQ-aligned homes.
            buildings.Add(new SceneBuildingVM { X = 22, Y = 16, Footprint = 26 });
            buildings.Add(new SceneBuildingVM { X = 16, Y = 22, Footprint = 26 });
            var saved = new Dictionary<string, (int X, int Z)> { [s.ActiveDragons.Single().Id] = (26, 26) };
            var d = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved).Single();
            Assert.AreEqual((19f, 19f), (d.X, d.Z));
            Assert.AreEqual((26, 26), saved[d.DragonId], "A temporary obstruction must never rewrite preferences");
        }

        [TestCase("BLD_002", 2)]
        [TestCase("BLD_010", 3)]
        public void Homes_respect_the_far_corner_of_published_buildings_and_recover_after_removal(string definition, int size)
        {
            var s = Snapshot(11);
            var dragonId = s.ActiveDragons.Single().Id;
            var saved = new Dictionary<string, (int X, int Z)> { [dragonId] = (21, 23) };
            var hidden = s.Buildings[1];
            hidden.DefinitionId = definition;
            hidden.X = 21 - 32 - size - 2;
            hidden.Y = 23 - 32 - size - 2;
            var buildings = VisibleBuildings(s);
            // The builder's hut and crystal mine now have island meshes.
            Assert.AreEqual(size, buildings.Single(b => b.BuildingId == hidden.Id).Footprint);
            var homes = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.Vi, saved);
            var fallback = homes.Single();
            Assert.AreNotEqual((21f, 23f), (fallback.X, fallback.Z));
            Assert.IsFalse(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, dragonId, 21, 23));
            Assert.IsTrue(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, dragonId, 22, 23));
            s.Buildings = s.Buildings.Where(b => b != hidden).ToArray();
            buildings = VisibleBuildings(s);
            Assert.IsTrue(AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, dragonId, 21, 23));
            var restored = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved).Single();
            Assert.AreEqual((21f, 23f), (restored.X, restored.Z));
        }

        [Test]
        public void Rest_points_are_world_coordinates_with_margin_and_invalid_preferences_fall_back()
        {
            var s = Snapshot(11);
            var buildings = VisibleBuildings(s);
            var homes = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En);
            var d = homes.Single();
            bool Accept(int x, int z) => AuthoritativeIslandProjection.CanRestAt(s, buildings, homes, d.DragonId, x, z);
            Assert.IsTrue(Accept(19, 45));
            Assert.IsTrue(Accept(45, 19));
            Assert.IsFalse(Accept(18, 45));
            Assert.IsFalse(Accept(19, 46));
            Assert.IsFalse(Accept(34, 30), "The starter builder's hut occupies its published footprint");
            Assert.IsFalse(Accept(33, 39), "Leave room beyond the 5x5 HQ's upper-right corner");
            var saved = new Dictionary<string, (int X, int Z)> { [d.DragonId] = (int.MinValue, int.MaxValue) };
            var fallback = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved).Single();
            Assert.AreEqual((d.X, d.Z), (fallback.X, fallback.Z));
            saved[d.DragonId] = (45, 19);
            var placed = AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved).Single();
            Assert.AreEqual((45f, 19f), (placed.X, placed.Z));
            s.ServerReady = false;
            Assert.IsFalse(Accept(45, 19));
            Assert.IsEmpty(AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved));
            s.ServerReady = true;
            s.CompletedSteps = Snapshot(10).CompletedSteps;
            Assert.IsFalse(Accept(45, 19));
            Assert.IsEmpty(AuthoritativeIslandProjection.IslandDragons(s, buildings, Lang.En, saved));
        }

        [TestCase(39999, 24999, 0, DragonBadge.Sick)]
        [TestCase(40000, 24999, 0, DragonBadge.Hungry)]
        [TestCase(40000, 25000, 0, DragonBadge.Tired)]
        [TestCase(40000, 25000, 1, DragonBadge.None)]
        public void Island_badges_follow_verified_milli_values_in_priority_order(int health, int food, int energy, DragonBadge expected)
        {
            var s = Snapshot(11);
            var dragon = s.ActiveDragons.Single();
            dragon.HealthMilli = health;
            dragon.SatietyMilli = food;
            dragon.EnergyMilli = energy;
            var vm = AuthoritativeIslandProjection.IslandDragons(s, VisibleBuildings(s), Lang.En).Single();
            Assert.AreEqual(expected, vm.Badge);
            Assert.AreEqual(expected == DragonBadge.None ? null : Loc.Get(DragonPresenter.BadgeKey(expected), Lang.En), vm.BadgeText);
            dragon.HealthMilli = -1;
            Assert.IsEmpty(AuthoritativeIslandProjection.IslandDragons(s, VisibleBuildings(s), Lang.En));
        }

        [Test]
        public void Only_a_published_build_target_gets_a_worker_until_the_server_clears_the_job()
        {
            var s = Snapshot(10);
            var job = s.Jobs.Single();
            job.Kind = "build";
            job.State = "started";
            job.TargetId = "farm-server";
            job.HasEndAt = true;
            job.EndAtMilliseconds = s.AsOfMilliseconds - 1;
            Assert.IsFalse(VisibleBuildings(s).Any(b => b.Busy));
            s.CompletedSteps = Snapshot(11).CompletedSteps;
            var farm = VisibleBuildings(s).Single(b => b.Busy);
            Assert.AreEqual(job.TargetId, farm.BuildingId);
            Assert.AreEqual("1", farm.LevelText);
            Assert.AreEqual(0, farm.Job01);
            job.Kind = "hatch";
            Assert.IsFalse(VisibleBuildings(s).Any(b => b.Busy));
            job.Kind = "build";
            job.State = "queued";
            Assert.IsFalse(VisibleBuildings(s).Any(b => b.Busy));
            job.State = "started";
            job.TargetId = "unpublished";
            Assert.IsFalse(VisibleBuildings(s).Any(b => b.Busy));
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            Assert.IsFalse(VisibleBuildings(s).Any(b => b.Busy));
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
