using Dravio.Core;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class DeviceTierTests
    {
        [TestCase("Mali-T720")]
        [TestCase("Mali-450 MP")]
        [TestCase("Adreno (TM) 308")]
        [TestCase("Adreno (TM) 405")]
        [TestCase("PowerVR Rogue GE8320")]
        public void Legacy_gpus_prefer_low_tier(string gpu)
        {
            Assert.IsTrue(DeviceTier.IsLegacyGpu(gpu));
            Assert.IsTrue(DeviceTier.PrefersLow(true, 6144, gpu));
        }

        [TestCase("Mali-G52")]
        [TestCase("Mali-G57 MC2")]
        [TestCase("Adreno (TM) 610")]
        [TestCase("Adreno (TM) 730")]
        [TestCase("PowerVR B-Series BXM-8-256")]
        [TestCase("")]
        [TestCase(null)]
        public void Current_gpus_keep_platform_tier(string gpu)
        {
            Assert.IsFalse(DeviceTier.IsLegacyGpu(gpu));
            Assert.IsFalse(DeviceTier.PrefersLow(true, 6144, gpu));
        }

        [Test]
        public void Memory_rule_unchanged_and_desktop_never_forced()
        {
            Assert.IsTrue(DeviceTier.PrefersLow(true, 3072, "Adreno (TM) 610"));
            Assert.IsFalse(DeviceTier.PrefersLow(true, 0, "Adreno (TM) 610"));
            Assert.IsFalse(DeviceTier.PrefersLow(false, 2048, "Mali-T720"));
        }
    }
}
