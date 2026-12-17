using System;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class IslandDragonMoodTests
    {
        [TestCase(DragonBadge.Sick, IslandDragonMood.Sick)]
        [TestCase(DragonBadge.Hungry, IslandDragonMood.Hungry)]
        [TestCase(DragonBadge.Tired, IslandDragonMood.Tired)]
        public void Verified_badges_survive_a_gesture_sleep_and_reduced_motion(DragonBadge badge, IslandDragonMood expected)
        {
            var actor = new SceneDragonVM { IdleStyle = DragonIdleStyle.Rest, Badge = badge };
            Assert.AreEqual(expected, IslandDragonMoods.Resolve(actor, false, true, true, true, false));
            Assert.AreEqual(expected, IslandDragonMoods.Resolve(actor, true, false, false, false, true));
            Assert.AreEqual(DragonPresenter.BadgeKey(badge), IslandDragonMoods.LabelKey(expected));
            Assert.AreEqual(badge, actor.Badge);
        }

        [Test]
        public void Gestures_expire_with_the_actor_without_a_new_snapshot()
        {
            var actor = new SceneDragonVM { IdleStyle = DragonIdleStyle.Playful };
            Assert.AreEqual(IslandDragonMood.Playing, IslandDragonMoods.Resolve(actor, false, false, false, true, false));
            Assert.AreEqual(IslandDragonMood.Eating, IslandDragonMoods.Resolve(actor, false, true, false, false, false));
            Assert.AreEqual(IslandDragonMood.Happy, IslandDragonMoods.Resolve(actor, false, false, true, false, false));
            Assert.AreEqual(IslandDragonMood.None, IslandDragonMoods.Resolve(actor, false, false, false, false, false));
            Assert.AreEqual(IslandDragonMood.Sleeping, IslandDragonMoods.Resolve(actor, true, false, true, false, false));
            Assert.AreEqual(IslandDragonMood.None, IslandDragonMoods.Resolve(actor, false, true, true, true, true));
            actor.IdleStyle = DragonIdleStyle.Rest;
            Assert.AreEqual(IslandDragonMood.Resting, IslandDragonMoods.Resolve(actor, false, false, false, false, true));
            Assert.AreEqual(DragonBadge.None, actor.Badge, "A resting pose is not an exhaustion diagnosis");
        }

        [Test]
        public void Profile_demo_and_working_actors_do_not_acquire_local_moods()
        {
            var actor = new SceneDragonVM { Badge = DragonBadge.Hungry };
            Assert.AreEqual(IslandDragonMood.None, IslandDragonMoods.Resolve(actor, true, true, true, true, false));
            actor.IdleStyle = DragonIdleStyle.Hungry;
            actor.Working = true;
            Assert.AreEqual(IslandDragonMood.None, IslandDragonMoods.Resolve(actor, true, true, true, true, false));
        }

        [Test]
        public void Every_visible_mood_has_a_readable_label_in_both_languages()
        {
            foreach (IslandDragonMood mood in Enum.GetValues(typeof(IslandDragonMood)))
            {
                string key = IslandDragonMoods.LabelKey(mood);
                if (mood == IslandDragonMood.None) { Assert.IsNull(key); continue; }
                Assert.IsTrue(Loc.Has(key), key);
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.Get(key, lang)), key);
            }
        }
    }
}
