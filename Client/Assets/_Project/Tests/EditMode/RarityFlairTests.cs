using Dravio.Core.Media;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class RarityFlairTests
    {
        [Test]
        public void Flair_follows_emotional_reward_table()
        {
            foreach (var r in new[] { "Common", "Uncommon", "Rare", "Primordial", null })
                Assert.IsFalse(RarityFlair.For(r, false).Any, r + ": chỉ viền màu");
            Assert.AreEqual(8f, RarityFlair.For("Epic", false).SheenPeriodSeconds);
            Assert.AreEqual(6f, RarityFlair.For("Legendary", false).SheenPeriodSeconds);
            var mythic = RarityFlair.For("Mythic", false);
            Assert.IsTrue(mythic.AnimatedBorder);
            Assert.AreEqual(0f, mythic.SheenPeriodSeconds);
        }

        [Test]
        public void Reduced_motion_turns_every_flair_off()
        {
            foreach (var r in new[] { "Epic", "Legendary", "Mythic" })
                Assert.IsFalse(RarityFlair.For(r, true).Any, r);
        }

        [Test]
        public void Phase_is_stable_and_within_period()
        {
            float a = RarityFlair.Phase("DRG_A6", 6f);
            Assert.AreEqual(a, RarityFlair.Phase("DRG_A6", 6f));
            Assert.That(a, Is.InRange(0f, 6f));
            Assert.AreNotEqual(a, RarityFlair.Phase("DRG_A4", 6f), "hai rồng khác nhau lệch pha");
            Assert.AreEqual(0f, RarityFlair.Phase(null, 6f));
        }
    }
}
