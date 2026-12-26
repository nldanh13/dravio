using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class ResolutionPolicyTests
    {
        const double Budget = 1000.0 / 30;

        [Test]
        public void AutoPerformanceSettingDefaultsOnAndToggles()
        {
            var v = new SettingsValues();
            Assert.IsTrue(v.AutoPerformance);
            Assert.IsFalse(SettingsPresenter.Apply(v, "auto_performance").AutoPerformance);
        }
    }
}
