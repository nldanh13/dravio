using System.Collections;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandCoreEffectsTests
    {
        const long Now = 1800000000;
        GameContext _ctx;
        IslandWorld _world;
        FixedClock _clock;
        bool _motion;
        float _night;

        [SetUp]
        public void SetUp()
        {
            _motion = DisplaySettings.ReducedMotion;
            _night = NightBorder.Level;
            DisplaySettings.ReducedMotion = true;
            _clock = new FixedClock(Now);
            _ctx = new GameContext
            {
                State = FakeIsland.CreateNew(Now), Campaign = true, Clock = _clock, Rules = P1Rules.Default
            };
            _world = IslandWorld.Create();
            _world.Sync(BuildingPresenter.Scene(_ctx.State, Now, Lang.Vi, _ctx.Rules.Buildings), null);
            IslandCoreEffects.Attach(_world, _ctx);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_world != null) Object.Destroy(_world.gameObject);
            yield return null;
            DisplaySettings.ReducedMotion = _motion;
            NightBorder.Level = _night;
            MeshKit.SetNight(_night);
        }

        Transform Rig => _world.transform.Find("IslandCore");
        Mesh Batch(string name) => Rig.Find(name).GetComponent<MeshFilter>().sharedMesh;

        void SetFeature(bool enabled) =>
            typeof(IslandCoreState).GetProperty(nameof(IslandCoreState.Enabled)).SetValue(_ctx.State.Core, enabled);

        [UnityTest]
        public IEnumerator Only_enabled_campaign_restores_grove_from_tutorial_without_changing_save()
        {
            yield return null;
            Assert.IsNull(Rig);
            SetFeature(true);
            _ctx.Campaign = false;
            yield return null;
            Assert.IsNull(Rig);
            _ctx.Campaign = true;
            _ctx.State = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(_ctx.State));
            byte[] before = IslandSnapshotCodec.EncodeView(_ctx.State);
            yield return null;
            Assert.IsNotNull(Rig);
            CollectionAssert.AreEqual(before, IslandSnapshotCodec.EncodeView(_ctx.State));
            Assert.AreEqual(0, Rig.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(5, Rig.GetComponentsInChildren<MeshFilter>(true).Length);
            Assert.IsFalse(Rig.GetComponentInChildren<Light>().enabled);
            var mist = Rig.Find("Mist");
            int dormant = Batch("Roots").vertexCount;
            float last = mist.localScale.x;
            foreach (var step in TutorialPresenter.Steps)
            {
                _ctx.State.Account.TutorialFlags.Add(step.Event);
                yield return null;
                Assert.Greater(mist.localScale.x, last, step.Event);
                last = mist.localScale.x;
                if (step.Event == "egg_hatched")
                {
                    Assert.Greater(Batch("Roots").vertexCount, dormant);
                    Assert.IsTrue(Rig.GetComponentInChildren<Light>().enabled);
                }
            }
            var heart = Rig.Find("Heart");
            var rotation = heart.localRotation;
            var roots = Batch("Roots");
            yield return null;
            Assert.AreEqual(rotation, heart.localRotation);
            Assert.AreSame(roots, Batch("Roots"));
            SetFeature(false);
            yield return null;
            Assert.IsFalse(Rig.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Live_weather_tracks_clock_and_recovery_with_zoom_and_motion_preferences()
        {
            SetFeature(true);
            _ctx.State.Account.TutorialDone = true;
            var core = _ctx.State.Core;
            core.TendEndsAt = Now + IslandCoreState.LeaderSeconds;
            core.StormAt = core.TendEndsAt + IslandCoreState.WarningSeconds;
            core.EndsAt = core.StormAt + IslandCoreState.StormSeconds;
            DisplaySettings.ReducedMotion = false;
            yield return null;
            var snow = Rig.Find("Snow");
            Assert.IsFalse(snow.gameObject.activeSelf);
            _clock.NowSeconds = core.TendEndsAt;
            yield return null;
            Assert.IsTrue(snow.gameObject.activeSelf);
            var flakes = Batch("Snow");
            uint warning = flakes.GetIndexCount(0);
            Assert.Greater(warning, 0u);
            _clock.NowSeconds = core.StormAt;
            yield return null;
            Assert.AreSame(flakes, Batch("Snow"));
            Assert.Greater(flakes.GetIndexCount(0), warning);
            var frostColor = Rig.GetComponentInChildren<Light>().color;
            var cam = _world.Camera;
            cam.MoveTo(cam.Focus, IslandCamera.FarDistance, true);
            yield return null;
            Assert.IsFalse(Rig.gameObject.activeSelf);
            cam.MoveTo(cam.Focus, IslandCamera.MidDistance, true);
            DisplaySettings.ReducedMotion = true;
            yield return null;
            Assert.IsTrue(Rig.gameObject.activeSelf);
            Assert.IsFalse(snow.gameObject.activeSelf);
            Assert.AreEqual(frostColor, Rig.GetComponentInChildren<Light>().color);
            _world.SetSceneVisible(false);
            yield return null;
            Assert.IsFalse(Rig.gameObject.activeSelf);
            core.TendEndsAt = core.StormAt = core.EndsAt = 0;
            core.NextAt = _clock.NowSeconds + IslandCoreState.RecoverySeconds;
            core.LastResult = "won";
            _world.SetSceneVisible(true);
            yield return null;
            var victory = Rig.GetComponentInChildren<Light>().color;
            Assert.AreNotEqual(frostColor, victory);
            _clock.NowSeconds = core.NextAt;
            yield return null;
            Assert.AreNotEqual(victory, Rig.GetComponentInChildren<Light>().color);
            Assert.IsFalse(snow.gameObject.activeSelf);
        }
    }
}
