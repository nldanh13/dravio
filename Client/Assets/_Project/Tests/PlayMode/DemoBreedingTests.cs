#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class DemoBreedingTests
    {
        GameObject _services, _events;
        GameContext _ctx;
        FakeServer _server;
        FixedClock _clock;
        Lang _language;
        bool _motion;
        System.Action<string> _previousReason;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _language = Loc.Current;
            _motion = DisplaySettings.ReducedMotion;
            _previousReason = UiButton.ShowDisabledReason;
            Loc.SetLang(Lang.Vi);
            DisplaySettings.ReducedMotion = true;
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            _services = new GameObject("Breeding test");
            _clock = new FixedClock(1_800_000_000);
            _ctx = new GameContext
            {
                State = FakeIsland.CreateBreeding(_clock.NowSeconds), Clock = _clock,
                Rules = P1Rules.Default, Uid = "test-breed", Bus = _services.AddComponent<CommandBus>(),
            };
            _server = new FakeServer(_ctx.State, _ctx.Rules, () => _ctx.Now);
            _ctx.Bus.FakeLatencySeconds = .05f;
            _ctx.Bus.Init(_ctx, _server);
            _ctx.Portraits = _services.AddComponent<PortraitService>();
            _ctx.Portraits.Init(new PngCodec(), System.IO.Path.Combine(Application.temporaryCachePath, "portraits-test"));
            UiRoot.Create(_ctx);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_ctx?.Root != null) Object.Destroy(_ctx.Root.gameObject);
            if (_services != null) Object.Destroy(_services);
            if (_events != null) Object.Destroy(_events);
            yield return null;
            UiButton.ShowDisabledReason = _previousReason;
            DisplaySettings.ReducedMotion = _motion;
            Loc.SetLang(_language);
        }

        UxId Visible(string id) => UxId.All(_ctx.Root.transform).Find(x => x.Value == id);

        void Press(string id)
        {
            var target = Visible(id);
            Assert.IsNotNull(target, id);
            var button = target.GetComponent<UiButton>();
            Assert.IsTrue(button.Interactable, id);
            button.SimulateClick();
        }

        void Finish(JobState job)
        {
            _clock.NowSeconds = job.EndAt;
            _server.AdvanceTo(_ctx.Now);
            _ctx.State.NotifyChanged();
        }

        [UnityTest]
        public IEnumerator Campaign_open_hub_resumes_jobs_and_uses_one_island()
        {
            var island = _ctx.State;
            _ctx.Campaign = true;
            _ctx.LastVisitAt = _ctx.Now - 7200;
            _ctx.GrownWhileAway = 1;
            _ctx.SavedAt = _ctx.Now;
            island.Jobs.Add(new JobState
            {
                Id = "inc-1", Kind = JobKind.Incubate, EggId = "egg-1", SpeciesId = "DRG_002",
                Rarity = "Common", StartAt = _ctx.Now - 7200, EndAt = _ctx.Now - 60,
            });
            _ctx.Root.RebuildAll();
            yield return null;
            Press("island.campaign");
            yield return null;
            Assert.IsNotNull(Visible("campaign.last_visit"));
            Assert.IsNotNull(Visible("campaign.while_away"));
            Assert.IsNotNull(Visible("campaign.save"));
            Assert.IsNotNull(Visible("campaign.job.0"));
            Press("campaign.resume");
            yield return null;
            Assert.IsNotNull(Visible("hatch.claim"));
            Assert.AreEqual("inc-1", island.Jobs[0].Id, "Opening the hatchery must not claim the egg.");
            _ctx.Root.Back();
            yield return null;
            Press("campaign.next");
            _ctx.Root.RebuildAll();
            yield return null;
            string id = _ctx.Root.Stack[0].Arg("id");
            Assert.IsNotNull(island.Dragon(id));
            foreach (string action in new[] { "growth", "skills", "gear" })
            {
                Press("campaign." + action);
                yield return null;
                Assert.AreEqual(id, _ctx.Root.Stack[_ctx.Root.StackDepth - 1].Arg("id"));
                _ctx.Root.Back();
                yield return null;
            }
            Press("campaign.island");
            yield return null;
            Assert.AreSame(island, _ctx.State);
            Assert.AreEqual(0, _ctx.Root.StackDepth);
            Assert.IsNotNull(Visible("island.campaign"));
        }

        [UnityTest]
        public IEnumerator Campaign_gates_tutorial_account_and_time_skips()
        {
            _ctx.Root.Open("campaign");
            _ctx.Root.Open("battle_history");
            Assert.AreEqual(0, _ctx.Root.StackDepth);
            _ctx.Campaign = true;
            _ctx.State.Account.TutorialDone = false;
            _ctx.Root.RebuildAll();
            _ctx.Root.Open("campaign");
            _ctx.Root.Open("battle_history");
            _ctx.Root.Open("battle_replay?record=7");
            _ctx.Root.Open("pve_prep?stage=PVE_001&record=7");
            Assert.AreEqual(0, _ctx.Root.StackDepth);
            Assert.IsNull(Visible("island.campaign"));
            _ctx.State.Account.TutorialDone = true;
            _ctx.State.NotifyChanged();
            yield return null;
            _ctx.Root.Open("account_view");
            Assert.AreEqual(0, _ctx.Root.StackDepth);
            Assert.IsNull(Visible("link_reminder"));
            _ctx.Root.Open("settings?tab=support");
            yield return null;
            Assert.IsNull(Visible("settings.tab.account"));
            Assert.IsNull(Visible("settings.support.report_bug.open"));
            _ctx.Root.CloseAllScreens();
            var child = FakeIsland.CreateGrowth(_ctx.Now).Dragon(FakeIsland.GrowthChildId);
            _ctx.State.Dragons.Add(child);
            _ctx.State.NotifyChanged();
            _ctx.Root.Open("dragon_growth?id=" + child.Id);
            yield return null;
            Assert.IsNotNull(Visible("growth.stage"));
            Assert.IsNull(Visible("growth.next"));
            Assert.AreEqual(0, _ctx.DemoGrowthDeadline(child.Id));
            Assert.AreEqual(AgeStage.Baby, child.Age);
        }

        [UnityTest]
        public IEnumerator Demo_pair_suggests_eligible_parents_and_rechecks_confirmation()
        {
            var state = _ctx.State;
            state.Dragon("DRG_A2").BreedReadyAt = _ctx.Now + 60;
            state.Dragon("DRG_A1").BreedReadyAt = _ctx.Now + 60;
            _ctx.Root.Open("breed?a=DRG_A4");
            yield return null;
            Assert.IsFalse(Visible("breed.confirm").GetComponent<UiButton>().Interactable);
            Press("breed.match");
            yield return null;
            Assert.IsNotNull(Visible("breed.trait"));
            Assert.IsNotNull(Visible("breed.stage").GetComponentInChildren<UnityEngine.UI.RawImage>());
            Assert.IsNotNull(Visible("breed.disclaimer"));
            Assert.IsEmpty(state.Jobs);
            Press("breed.confirm");
            yield return null;
            Assert.IsNotNull(Visible("breed_confirm.parents"));
            long gold = state.Balance("gold");
            long food = state.Balance("food");
            state.Dragon("DRG_A6").BreedReadyAt = _ctx.Now + 60;
            Press("breed_confirm.primary");
            Assert.IsEmpty(state.Pending, "A stale quote must never reach CommandBus.");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsEmpty(state.Jobs);
            Assert.AreEqual(gold, state.Balance("gold"));
            Assert.AreEqual(food, state.Balance("food"));
            Assert.IsFalse(Visible("breed.confirm").GetComponent<UiButton>().Interactable);
        }

        [UnityTest]
        public IEnumerator Demo_pair_fast_forward_preserves_selection_and_never_auto_claims()
        {
            _ctx.Clock = new ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, _clock.NowSeconds);
            _ctx.BreedingDemo = true;
            var state = _ctx.State;
            int before = state.Dragons.Count;
            _ctx.Root.Open("breed?a=DRG_A4");
            yield return null;
            Press("breed.match");
            yield return null;
            _ctx.Root.RebuildAll();
            yield return null;
            Assert.IsNotNull(_ctx.Root.Stack[_ctx.Root.StackDepth - 1].Arg("b"));
            Press("breed.confirm");
            yield return null;
            Press("breed_confirm.primary");
            yield return new WaitForSecondsRealtime(.2f);
            var job = state.Jobs.Find(j => j.Kind == JobKind.Breed);
            Assert.IsNotNull(job);
            state.Online = false;
            _ctx.SkipDemoJob(job.Id);
            Assert.Less(_ctx.Now, job.EndAt);
            state.Online = true;
            Press("breed.skip");
            yield return null;
            Assert.IsNotNull(state.Egg(job.EggId));
            Press("breed.open_egg");
            yield return null;
            Press("hatch.start");
            yield return new WaitForSecondsRealtime(.2f);
            Press("hatch.skip");
            yield return null;
            Assert.AreEqual(before, state.Dragons.Count);
            Press("hatch.claim");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(before + 1, state.Dragons.Count);
            Press("reveal.again");
            yield return null;
            long end = _ctx.DemoRestDeadline;
            Assert.Greater(end, _ctx.Now);
            long gold = state.Balance("gold");
            Press("breed.rest_skip");
            yield return null;
            Assert.GreaterOrEqual(_ctx.Now, end);
            Assert.AreEqual(0, _ctx.DemoRestDeadline);
            Assert.IsEmpty(state.Jobs);
            Assert.AreEqual(gold, state.Balance("gold"));
            Press("breed.match");
            yield return null;
            Assert.IsTrue(Visible("breed.confirm").GetComponent<UiButton>().Interactable);
        }

        [UnityTest]
        public IEnumerator Demo_pair_opens_the_exact_egg_and_reveals_its_family_after_claim()
        {
            var state = _ctx.State;
            int count = state.Dragons.Count;
            _ctx.Root.Open("breed?a=DRG_A4&b=DRG_A6");
            yield return null;
            Press("breed.confirm");
            yield return null;
            Press("breed_confirm.primary");
            yield return new WaitForSecondsRealtime(.2f);
            var job = state.Jobs.Find(j => j.Kind == JobKind.Breed);
            Assert.IsNotNull(job);
            Assert.IsNotNull(Visible("breed.running.parents"));
            Assert.IsNull(Visible("breed.skip"));
            Assert.IsNull(Visible("breed.open_egg"));
            Finish(job);
            var egg = state.Egg(job.EggId);
            Assert.IsNotNull(egg);
            Assert.IsNull(egg.SpeciesId);
            // The most recent egg is deliberately not the one chosen on the pair screen.
            state.Eggs.Add(new EggState
            {
                Id = "EGG_NEWER", SpeciesId = "DRG_005", Source = "quest", ReceivedAt = _ctx.Now + 1,
            });
            state.NotifyChanged();
            yield return null;
            Press("breed.open_egg");
            yield return null;
            Assert.IsNotNull(Visible("hatch.preview.parents"));
            Assert.IsNotNull(Visible("hatch.breed"));
            Assert.IsNull(Visible("reveal.trait"));
            Press("hatch.start");
            yield return new WaitForSecondsRealtime(.2f);
            var nest = state.Jobs.Find(j => j.Kind == JobKind.Incubate);
            Assert.IsNotNull(nest);
            Assert.AreEqual(job.EggId, nest.EggId);
            Assert.IsNotNull(Visible("hatch.slot.parents"));
            Assert.IsNull(Visible("hatch.skip"));
            Assert.IsNull(Visible("hatch.claim"));
            Finish(nest);
            yield return null;
            Assert.AreEqual(count, state.Dragons.Count);
            Assert.IsNull(Visible("reveal.parents"));
            Press("hatch.claim");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(count + 1, state.Dragons.Count);
            Assert.IsNotNull(Visible("reveal.parents"));
            Assert.IsNotNull(Visible("reveal.trait"));
            Assert.IsNotNull(Visible("reveal.growth"));
            Assert.IsNotNull(Visible("reveal.portrait").GetComponentInChildren<UnityEngine.UI.RawImage>());
            Assert.IsNull(Visible("reveal.skip"), "Reduced motion goes directly to the settled pose.");
            Press("reveal.genes");
            yield return null;
            var profile = _ctx.Root.Stack[_ctx.Root.StackDepth - 1];
            Assert.AreEqual("dragon_profile", profile.ScreenId);
            Assert.AreEqual("genes", profile.Arg("tab"));
            CollectionAssert.AreEqual(job.ParentIds, state.Dragon(profile.Arg("id")).ParentIds);
        }

        DragonState OpenGrowth()
        {
            // Keep the island already observed by the Canvas and the command bus.
            var fixture = FakeIsland.CreateGrowth(_ctx.Now);
            var child = fixture.Dragon(FakeIsland.GrowthChildId);
            _ctx.State.Dragons.Add(child);
            _ctx.State.CodexSpecies.Add(child.SpeciesId);
            _ctx.State.Inventory["ITM_021"] = fixture.Inventory["ITM_021"];
            _ctx.Clock = new ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, _ctx.Now);
            _ctx.BreedingDemo = true;
            _ctx.State.NotifyChanged();
            _ctx.Root.Open("dragon_growth?id=" + child.Id);
            return child;
        }

        [UnityTest]
        public IEnumerator Growth_meals_and_milestones_require_a_current_online_dragon()
        {
            var d = OpenGrowth();
            yield return null;
            Assert.IsNotNull(Visible("growth.stage").GetComponentInChildren<UnityEngine.UI.RawImage>());
            Assert.IsFalse(Visible("growth.pve").GetComponent<UiButton>().Interactable);
            Press("growth.pet");
            long deadline = _ctx.DemoGrowthDeadline(d.Id);
            Assert.Greater(deadline, _ctx.Now);
            _ctx.State.Online = false;
            _ctx.SkipDemoGrowth(d.Id, deadline);
            Assert.AreEqual(AgeStage.Baby, d.Age);
            _ctx.State.Online = true;
            Press("growth.next");
            Press("growth.next");
            yield return null;
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            long food = _ctx.State.Balance("food"), price = 2L * (100 - d.Satiety);
            Assert.Greater(price, 0);
            Press("growth.feed");
            Assert.AreEqual(0, _ctx.DemoGrowthDeadline(d.Id));
            yield return new WaitForSecondsRealtime(.55f);
            Assert.AreEqual(100, d.Satiety);
            Assert.AreEqual(food - price, _ctx.State.Balance("food"));
            Press("growth.next");
            yield return null;
            Assert.AreEqual(AgeStage.Adult, d.Age);
            Assert.AreEqual(0, _ctx.DemoGrowthDeadline(d.Id));
        }

        [UnityTest]
        public IEnumerator Growth_training_consumes_one_scroll_and_only_equips_after_review()
        {
            var d = OpenGrowth();
            yield return null;
            Press("growth.next");
            yield return null;
            Press("growth.skills");
            yield return null;
            long books = _ctx.State.Inventory["ITM_001"];
            Press("skills.learn_slot");
            Press("skills.learn.confirm:ITM_021");
            yield return null;
            Press("skills_review.secondary");
            yield return null;
            Assert.AreEqual(1, _ctx.State.Inventory["ITM_021"]);
            Assert.IsFalse(d.Skills.Exists(s => s.Id == "SKL_001"));
            Press("skills.learn_slot");
            Press("skills.learn.confirm:ITM_021");
            yield return null;
            Press("skills_review.primary");
            yield return new WaitForSecondsRealtime(.2f);
            var learned = d.Skills.Find(s => s.Id == "SKL_001");
            Assert.IsNotNull(learned);
            Assert.AreEqual(0, learned.Slot);
            _ctx.State.Inventory.TryGetValue("ITM_021", out var scrolls);
            Assert.AreEqual(0, scrolls);
            Press("skills.equip");
            Assert.AreEqual(0, learned.Slot);
            Press("skills_review.primary");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(2, learned.Slot);
            Press("skills.upgrade");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(2, learned.Level);
            Assert.AreEqual(books - 1, _ctx.State.Inventory["ITM_001"]);
            Press("skills.growth");
            yield return null;
            Assert.IsNotNull(Visible("growth.equipped"));
            Assert.AreEqual(d.Id, _ctx.Root.Stack[_ctx.Root.StackDepth - 1].Arg("id"));
        }

        [UnityTest]
        public IEnumerator Campaign_history_replays_the_selected_battle_without_claiming_or_starting_another()
        {
            _ctx.Campaign = true;
            _ctx.Root.RebuildAll();
            yield return null;
            Press("island.campaign");
            yield return null;
            Press("campaign.battle_history");
            yield return null;
            Assert.IsNotNull(Visible("history.empty"));
            Press("history.map");
            yield return null;
            Assert.IsNotNull(Visible("pve.history"));

            var state = _ctx.State;
            var lineup = new[] { null, null, null, "DRG_A4", null };
            var payload = PvePresenter.Payload("PVE_001", lineup, "strongest", _ctx.Rules);
            var receipt = _server.Resolve("history-selection", PvePresenter.ResolveEndpoint, "PVE_001", payload);
            Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
            var last = _ctx.LastBattle = new BattleOutcome();
            var recent = IslandSnapshotCodec.DecodeReceipt(IslandSnapshotCodec.EncodeReceipt(receipt)).Battle;
            recent.Log.Clear();
            state.Pve.History.Add(new BattleRecord { Sequence = 8, PlayedAt = _ctx.Now, Tactics = "nearest", Outcome = recent });
            state.Pve.History.Add(new BattleRecord { Sequence = 7, PlayedAt = _ctx.Now - 120, Tactics = "strongest", Outcome = receipt.Battle });
            long gold = state.Balance("gold"), xp = state.Dragon("DRG_A4").Exp;
            int repeat = state.Pve.RepeatUsed;
            Press("pve.history");
            yield return null;
            Assert.IsNotNull(Visible("history.summary"));
            Assert.IsNull(Visible("history.play"));
            Press("history.record.7");
            yield return null;
            Assert.IsNotNull(Visible("history.slot.4"));
            Assert.IsNotNull(Visible("history.hp.4"));
            _ctx.Root.RebuildAll();
            yield return null;
            Press("history.play");
            yield return null;
            Assert.IsNotNull(Visible("replay.arena"));
            Press("replay.pause");
            Press("replay.restart");
            yield return null;
            string Timer() => Visible("replay.timer").GetComponent<UnityEngine.UI.Text>().text;
            StringAssert.StartsWith("0:00 / ", Timer());
            Press("replay.forward");
            yield return null;
            Assert.IsFalse(Timer().StartsWith("0:00 / "));
            Press("replay.rewind");
            yield return null;
            StringAssert.StartsWith("0:00 / ", Timer());
            Press("replay.skip");
            yield return null;
            Assert.IsNotNull(Visible("history.hp.4"));
            Assert.IsNull(Visible("result.replay"));
            Press("history.prepare");
            yield return null;
            Assert.IsNotNull(Visible("prep.record"));
            Assert.AreEqual("7", _ctx.Root.Stack[_ctx.Root.StackDepth - 1].Arg("record"));
            Assert.AreSame(last, _ctx.LastBattle);
            Assert.AreEqual(gold, state.Balance("gold"));
            Assert.AreEqual(xp, state.Dragon("DRG_A4").Exp);
            Assert.AreEqual(repeat, state.Pve.RepeatUsed);
            Assert.IsEmpty(state.Pending);
        }

        [UnityTest]
        public IEnumerator Growth_family_team_replays_one_result_and_returns_to_the_same_dragon()
        {
            var d = OpenGrowth();
            yield return null;
            Press("growth.next");
            yield return null;
            Press("growth.pve");
            yield return null;
            Assert.IsNotNull(Visible("prep.family"));
            Assert.IsNotNull(Visible("prep.skills:" + d.Id));
            Assert.IsNull(_ctx.LastBattle);
            Press("prep.fight");
            yield return new WaitForSecondsRealtime(.2f);
            yield return null;
            var result = _ctx.LastBattle;
            Assert.IsNotNull(result);
            Assert.IsTrue(result.Win);
            Assert.Greater(result.Log.Count, 0);
            Assert.AreEqual(0, result.Portraits.Get("DRG_A4").Slot);
            Assert.AreEqual(3, result.Portraits.Get(d.Id).Slot);
            Assert.Greater(result.Progress[d.Id].xp, 0);
            long xp = d.Exp, gold = _ctx.State.Balance("gold");
            Assert.IsNotNull(Visible("replay.arena"));
            // Damage numbers are created with the screen and reused, never spawned mid-battle.
            UxId[] Floats() => _ctx.Root.GetComponentsInChildren<UxId>(true).Where(v => v.Value == "replay.float").ToArray();
            var pool = Floats();
            Assert.IsNotEmpty(pool);
            Press("replay.speed.4");
            for (float wait = 0; wait < 5 && !pool.Any(v => v.gameObject.activeSelf); wait += Time.unscaledDeltaTime) yield return null;
            Assert.IsTrue(pool.Any(v => v.gameObject.activeSelf), "a number is showing");
            CollectionAssert.AreEquivalent(pool, Floats());
            Press("replay.pause");
            Press("replay.skip");
            yield return null;
            Assert.IsNotNull(Visible("result.progress:" + d.Id));
            Press("result.replay");
            yield return null;
            Press("replay.skip");
            yield return null;
            Assert.AreSame(result, _ctx.LastBattle);
            Assert.AreEqual(gold, _ctx.State.Balance("gold"));
            Assert.AreEqual(xp, d.Exp);
            Press("result.growth:" + d.Id);
            yield return null;
            Assert.IsNotNull(Visible("growth.stage"));
            Assert.AreEqual(d.Id, _ctx.Root.Stack[_ctx.Root.StackDepth - 1].Arg("id"));
        }
    }
}
#endif
