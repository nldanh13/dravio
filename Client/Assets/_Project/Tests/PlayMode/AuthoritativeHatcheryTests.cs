#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        const string RewardEgg = "reward-egg", NestJob = "nest-job";
        static SliceSnapshot.EggRow MossEgg() => new SliceSnapshot.EggRow { Id = RewardEgg, SpeciesId = "DRG_002" };
        static SliceSnapshot.JobRow Incubating(long deadline) => new SliceSnapshot.JobRow {
            Id = NestJob, Kind = "hatch", TargetId = RewardEgg, State = "started",
            HasEndAt = true, EndAtMilliseconds = deadline
        };

        LocalTransportFrame NestRead(SliceSnapshot s)
        {
            var frame = Ready(s);
            frame.SupportsHatch = true;
            return frame;
        }

        void OfferEgg(string id = RewardEgg, bool full = false)
        {
            var s = _ctx.GameState.Snapshot;
            var frame = NestRead(s);
            frame.HatchPreview = new LocalHatchPreview {
                Uid = s.Uid, Epoch = s.Epoch, ConfigVersion = s.ConfigVersion, Revision = s.Revision,
                AsOfMilliseconds = s.AsOfMilliseconds, ServerTimeMilliseconds = frame.ServerTimeMilliseconds,
                EggId = id, PreviewId = "preview-" + id, DurationSeconds = 1800,
                Eligible = !full, SlotIds = new[] { "nest-1" }, ExpiresAtMilliseconds = frame.ServerTimeMilliseconds + 60000,
                Active = s.ActiveDragons.Length, ActiveCap = 13, Owned = s.OwnedCount, OwnedCap = full ? s.OwnedCount : 80,
                Requirements = full ? new[] { "DRAGON_CAP_FULL" } : Array.Empty<string>()
            };
            CompleteCommand(frame);
        }

        void Newborn(bool preserved, string job = NestJob)
        {
            var s = NewRead();
            s.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            s.OwnedCount++;
            if (preserved) s.PreservedCount++;
            else s.ActiveDragons = s.ActiveDragons.Append(new SliceSnapshot.DragonRow {
                Id = "moss", SpeciesId = "DRG_002", Age = "baby", Activity = "idle", Level = 1,
                HealthMilli = 100000, EnergyMilli = 100000, SatietyMilli = 50000, EquippedSkillIds = Array.Empty<string>()
            }).ToArray();
            var frame = NestRead(s);
            frame.ActionReceipt = Receipt("egg.hatch_claim", s);
            frame.ActionReceipt.Hatch = new LocalHatchResult {
                JobId = job, DragonId = "moss", SpeciesId = "DRG_002", Destination = preserved ? "preserved" : "active",
                Active = s.ActiveDragons.Length, Owned = s.OwnedCount
            };
            CompleteCommand(frame);
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_from_win_previews_only_the_new_egg_then_resumes_and_feeds_the_newborn()
        {
            _transport.SupportsHatch = true;
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _transport.Current.Eggs = new[] { new SliceSnapshot.EggRow { Id = "fern", SpeciesId = "DRG_003" } };
            yield return OpenBattle();
            yield return Tap("auth.pve.fight");
            WinBattle(egg: MossEgg());
            yield return Idle();
            yield return Tap("auth.pve.hatch", twice: true);
            Assert.IsNull(Find("auth.pve.result"));
            Assert.IsFalse(_view.SceneInputEnabled);
            Assert.IsFalse(_view.OpenSelection("dragon", Dragon));
            Assert.AreEqual(LocalP1Action.HatchPreview, _transport.Commands.Single().Action);
            Assert.AreEqual(RewardEgg, _transport.Commands.Single().TargetId);
            OfferEgg();
            yield return Idle();
            StringAssert.Contains("Moss", Node("auth.hatch.selected").GetComponent<Text>().text);
            Assert.AreEqual(2, _ctx.GameState.Snapshot.Eggs.Length);
            yield return Tap("auth.hatch.start", twice: true);
            var start = _transport.Commands.Last();
            Assert.AreEqual(2, _transport.Commands.Count);
            Assert.AreEqual(LocalP1Action.HatchStart, start.Action);
            Assert.AreEqual("preview-" + RewardEgg, start.PreviewId);
            Assert.AreEqual("nest-1", start.SlotId);
            var s = NewRead();
            s.Eggs = s.Eggs.Where(e => e.Id != RewardEgg).ToArray();
            long deadline = s.AsOfMilliseconds + 1800000;
            s.Jobs = new[] { Incubating(deadline) };
            var frame = NestRead(s);
            frame.ActionReceipt = Receipt("egg.hatch_start", s);
            frame.ActionReceipt.Hatch = new LocalHatchResult { EggId = RewardEgg, JobId = NestJob, ReadyAtMilliseconds = deadline };
            CompleteCommand(frame);
            yield return Idle();
            Assert.IsNotNull(Node("auth.hatch.timer"));
            Assert.IsNull(Find("auth.hatch.claim"));
            _view.HandleBack();
            yield return Settle();
            yield return Tap("island.main.todo");
            yield return Tap("auth.hatch.jobs");
            Assert.AreEqual(2, _transport.Commands.Count, "Resuming must only display the pending nest");
            var mature = NewRead();
            mature.AsOfMilliseconds = deadline;
            _transport.Current = mature;
            yield return Tap("auth.hatch.refresh");
            yield return Idle();
            Assert.AreEqual(2, _transport.Commands.Count, "A deadline never triggers an automatic claim");
            yield return Tap("auth.hatch.claim", twice: true);
            Assert.AreEqual(3, _transport.Commands.Count);
            Assert.AreEqual(NestJob, _transport.Commands.Last().TargetId);
            Assert.IsNull(Find("auth.hatch.newborn"));
            Newborn(false);
            yield return Idle();
            Assert.IsNull(Find("auth.hatch.skip"), "Reduced motion goes directly to the newborn");
            Assert.IsNotNull(Node("auth.hatch.newborn"));
            yield return Tap("auth.hatch.care");
            yield return Tap("auth.care.review");
            yield return Tap("auth.confirm", twice: true);
            Assert.AreEqual("moss", _transport.Commands.Last().TargetId);
            Assert.AreEqual(LocalP1Action.FeedDragon, _transport.Commands.Last().Action);
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_after_skipping_a_slow_replay_waits_for_storage()
        {
            _transport.SupportsHatch = true;
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _transport.Current.Eggs = Array.Empty<SliceSnapshot.EggRow>();
            yield return OpenBattle();
            DisplaySettings.ReducedMotion = false;
            yield return Tap("auth.pve.fight");
            WinBattle(egg: MossEgg());
            for (int i = 0; i < 120 && _transport.ReplayReads == 0; i++) yield return null;
            yield return Settle();
            yield return Tap("auth.pve.skip");
            Assert.IsNull(Find("auth.pve.hatch"));
            yield return RespondWithReplay();
            yield return Tap("auth.pve.hatch");
            Assert.AreEqual(RewardEgg, _transport.Commands.Single().TargetId);
            OfferEgg();
            yield return Idle();
            Assert.IsNotNull(Node("auth.hatch.start"));
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_picks_a_stored_egg_and_rejects_a_retired_start_after_a_new_read()
        {
            _transport.SupportsHatch = true;
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _transport.Current.Eggs = new[] { MossEgg(), new SliceSnapshot.EggRow { Id = "fern", SpeciesId = "DRG_003" } };
            yield return StartReady();
            yield return Tap("island.main.todo");
            yield return Tap("auth.hatch.jobs");
            OfferEgg(full: true);
            yield return Idle();
            Assert.IsNotNull(Node("auth.hatch.blocked"));
            Assert.IsNull(Find("auth.hatch.start"));
            yield return Tap("auth.hatch.egg:fern", twice: true);
            Assert.AreEqual("fern", _transport.Commands.Last().TargetId);
            OfferEgg("fern");
            yield return Idle();
            var stale = Node("auth.hatch.start");
            var newer = NewRead();
            newer.Eggs = Array.Empty<SliceSnapshot.EggRow>();
            Assert.IsTrue(_ctx.GameState.Apply(NestRead(newer)));
            DispatchClick(stale.gameObject, Center((RectTransform)stale.transform));
            yield return Settle();
            Assert.IsTrue(_transport.Commands.All(c => c.Action == LocalP1Action.HatchPreview));
            Assert.IsNull(Find("auth.hatch.start"));
            Assert.IsNull(Find("auth.hatch.pve"), "No battle server in this fixture");
            yield return Tap("auth.hatch.exit");
            Assert.IsTrue(_view.SceneInputEnabled);
        }

        IEnumerator OpenReadyNest()
        {
            _transport.SupportsHatch = true;
            _transport.Current.Jobs = new[] { Incubating(InitialTime) };
            _transport.Current.Eggs = Array.Empty<SliceSnapshot.EggRow>();
            yield return StartReady();
            yield return Tap("auth.hatch.dock");
            yield return Tap("auth.hatch.claim", twice: true);
            Assert.AreEqual(LocalP1Action.HatchClaim, _transport.Commands.Single().Action);
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_skips_reveal_and_preserves_the_dragon_when_the_active_roster_is_full()
        {
            DisplaySettings.ReducedMotion = false;
            yield return OpenReadyNest();
            Newborn(true);
            yield return Idle();
            Assert.IsNotNull(Node("auth.hatch.skip"));
            yield return Tap("auth.hatch.skip");
            Assert.IsNotNull(Node("auth.hatch.preserved"));
            Assert.IsNull(Find("auth.hatch.care"));
            Assert.AreEqual(1, _ctx.GameState.Snapshot.PreservedCount);
            Assert.AreEqual(1, _ctx.GameState.Snapshot.ActiveDragons.Length);
            yield return Tap("auth.hatch.exit");
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_never_reveals_a_dragon_for_another_job()
        {
            yield return OpenReadyNest();
            Newborn(false, "unrelated-job");
            yield return Idle();
            Assert.IsNull(Find("auth.hatch.newborn"));
            Assert.IsNull(Find("auth.hatch.care"));
            Assert.IsNotNull(Node("auth.hatch.retry"));
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_expired_binding_requires_explicit_login_before_confirming_takeover()
        {
            _transport.SupportsHatch = true;
            _transport.Current.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _transport.Current.Eggs = new[] { MossEgg() };
            yield return StartReady();
            yield return Tap("auth.hatch.dock");
            var expired = NestRead(_ctx.GameState.Snapshot);
            expired.CanStart = false;
            expired.ConnectionReason = LocalConnectionReason.SessionReplaced;
            CompleteCommand(expired);
            yield return Idle();
            Assert.IsFalse(_transport.Operations.Contains(LocalOperation.NewSession));
            yield return Tap("auth.hatch.login", twice: true);
            _transport.Recovery.SetResult(new LocalTransportFrame { TakeoverRequired = true });
            yield return Idle();
            Assert.AreEqual(1, _transport.Operations.Count(op => op == LocalOperation.NewSession));
            Assert.IsNull(Find("auth.hatch"));
            Assert.IsFalse(_transport.Operations.Contains(LocalOperation.ConfirmTakeover));
            yield return Tap("local.system.takeover.begin");
            yield return Tap("local.system.takeover.confirm", twice: true);
            var recovered = NewRead();
            recovered.Epoch++;
            _transport.Current = recovered;
            _transport.Takeover.SetResult(NestRead(recovered));
            yield return Idle();
            Assert.AreEqual(1, _transport.Operations.Count(op => op == LocalOperation.ConfirmTakeover));
            Assert.AreEqual(LocalP1Action.HatchPreview, _transport.Commands.Single().Action);
            Assert.IsNull(Find("auth.hatch.start"));
        }

        [UnityTest]
        public IEnumerator Canvas_hatch_grown_dragon_can_join_its_first_two_member_team()
        {
            _transport.BattleServed = true;
            _transport.Current.ActiveDragons.Single().Age = "juvenile";
            yield return OpenReadyNest();
            Newborn(false);
            yield return Idle();
            yield return Tap("auth.hatch.exit");
            yield return Tap("island.main.pve");
            Assert.IsFalse(Node("auth.pve.dragon:moss").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.pve.dragon:" + Dragon);
            var grown = NewRead();
            grown.ActiveDragons.Single(d => d.Id == "moss").Age = "juvenile";
            _transport.Current = grown;
            Assert.IsTrue(_ctx.GameState.Apply(NestRead(grown)));
            yield return Settle();
            yield return Tap("auth.pve.dragon:moss");
            yield return Tap("auth.pve.fight", twice: true);
            CollectionAssert.AreEquivalent(new[] { Dragon, "moss" },
                _transport.Fights.Single().Team.Select(m => m.DragonId));
        }
    }
}
#endif
