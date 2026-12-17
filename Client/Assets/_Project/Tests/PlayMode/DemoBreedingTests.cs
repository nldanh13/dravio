#if UNITY_EDITOR
using System.Collections;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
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
            Assert.IsNotNull(Visible("reveal.portrait").GetComponentInChildren<UnityEngine.UI.RawImage>());
            Assert.IsNull(Visible("reveal.skip"), "Reduced motion goes directly to the settled pose.");
            Press("reveal.genes");
            yield return null;
            var profile = _ctx.Root.Stack[_ctx.Root.StackDepth - 1];
            Assert.AreEqual("dragon_profile", profile.ScreenId);
            Assert.AreEqual("genes", profile.Arg("tab"));
            CollectionAssert.AreEqual(job.ParentIds, state.Dragon(profile.Arg("id")).ParentIds);
        }
    }
}
#endif
