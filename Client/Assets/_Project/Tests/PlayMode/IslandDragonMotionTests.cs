using System.Collections;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    [Category("Gameplay")]
    public sealed class IslandDragonMotionTests
    {
        [UnityTest]
        public IEnumerator Playful_dragon_takes_a_break_to_hop_inside_its_own_wander_radius()
        {
            var root = new GameObject("DragonWander");
            bool reduced = DisplaySettings.ReducedMotion;
            float night = NightBorder.Level;
            float? forced = DayNightLight.Forced;
            try
            {
                DayNightLight.Forced = NightBorder.Level = 0;
                DisplaySettings.ReducedMotion = false;
                var model = new SceneDragonVM { DragonId = "hops", FamilyId = "FAM_001", ElementId = "wood",
                    Size = AgeSize.Large, X = 32, Z = 25, IdleStyle = DragonIdleStyle.Playful };
                var dragon = WorldDragon.Create(root.transform, model);
                dragon.Bind(model, false);
                // Allow the longest first idle interval and a complete walk.
                float end = Time.realtimeSinceStartup + 16f;
                while (!dragon.Playing && Time.realtimeSinceStartup < end)
                {
                    yield return null;
                    Assert.LessOrEqual(Vector3.Distance(dragon.Home, dragon.transform.localPosition),
                        WorldDragon.WanderRadius + .0001f);
                }
                Assert.IsTrue(dragon.Playing);
                Assert.IsFalse(dragon.Moving);
                Assert.IsFalse(dragon.Eating);
                DisplaySettings.ReducedMotion = true;
                yield return null;
                Assert.IsFalse(dragon.Playing);
                Assert.AreEqual(Vector3.zero, dragon.transform.Find("Model").localPosition);
                Assert.AreEqual(dragon.Home, dragon.transform.localPosition);
            }
            finally
            {
                DisplaySettings.ReducedMotion = reduced;
                DayNightLight.Forced = forced;
                NightBorder.Level = night;
                Object.Destroy(root);
            }
        }

        [UnityTest]
        public IEnumerator Rest_hunger_and_play_cannot_start_or_replay_a_feed()
        {
            var root = new GameObject("IslandDragonMotionTests");
            bool reduced = DisplaySettings.ReducedMotion;
            float night = NightBorder.Level;
            float? forced = DayNightLight.Forced;
            try
            {
                DayNightLight.Forced = NightBorder.Level = 0;
                DisplaySettings.ReducedMotion = false;
                var model = new SceneDragonVM { DragonId = "local", FamilyId = "FAM_001", ElementId = "wood",
                    Size = AgeSize.Medium, X = 30, Z = 26, IdleStyle = DragonIdleStyle.Hungry };
                var dragon = WorldDragon.Create(root.transform, model);
                dragon.Bind(model, true);
                dragon.Petted(dragon.Home + Vector3.forward, .65f);
                yield return null;
                Assert.IsFalse(dragon.Eating);
                Assert.IsFalse(dragon.Happy);
                Assert.IsFalse(dragon.Moving);
                model.IdleStyle = DragonIdleStyle.Playful;
                dragon.Bind(model, true);
                Assert.IsFalse(dragon.Eating, "Changing a snapshot is not receiving a feed confirmation");
                dragon.Fed(IslandWorld.Fed_HappySeconds);
                Assert.IsTrue(dragon.Eating);
                Assert.IsFalse(dragon.Happy);
                dragon.Bind(model, false);
                Assert.IsTrue(dragon.Eating, "Rebinding the same actor should not interrupt the bite");
                yield return new WaitForSeconds(.85f);
                Assert.IsFalse(dragon.Eating);
                Assert.IsTrue(dragon.Happy);
                root.SetActive(false);
                root.SetActive(true);
                Assert.IsFalse(dragon.Happy);
                Assert.IsFalse(dragon.Eating);
                dragon.Fed(IslandWorld.Fed_HappySeconds);
                Assert.IsTrue(dragon.Eating);
                DisplaySettings.ReducedMotion = true;
                model.IdleStyle = DragonIdleStyle.Rest;
                dragon.Bind(model, false);
                yield return null;
                dragon.Fed(IslandWorld.Fed_HappySeconds);
                Assert.IsFalse(dragon.Eating);
                Assert.IsFalse(dragon.Happy);
                Assert.IsFalse(dragon.Moving);
                Assert.AreEqual(1f, dragon.Sleep);
                Assert.AreEqual(dragon.Home, dragon.transform.localPosition);
                var jaw = dragon.transform.Find("Model/Head/Jaw");
                if (jaw != null) Assert.AreEqual(Quaternion.identity, jaw.localRotation);
            }
            finally
            {
                DisplaySettings.ReducedMotion = reduced;
                DayNightLight.Forced = forced;
                NightBorder.Level = night;
                Object.Destroy(root);
            }
        }
    }
}
