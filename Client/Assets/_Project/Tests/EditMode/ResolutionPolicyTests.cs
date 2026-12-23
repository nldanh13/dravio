using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class ResolutionPolicyTests
    {
        const double Budget = 1000.0 / 30;

        [Test]
        public void SlowFramesStepDownOneStepEveryTenSeconds()
        {
            var p = new ResolutionPolicy();
            Assert.IsTrue(p.Tick(0, 50, Budget, float.NaN, true));
            Assert.AreEqual(0.9f, p.Scale);
            for (int t = 1; t < 10; t++) Assert.IsFalse(p.Tick(t, 50, Budget, float.NaN, true));
            Assert.IsTrue(p.Tick(10, 50, Budget, float.NaN, true));
            Assert.AreEqual(0.85f, p.Scale);
            p.Tick(20, 50, Budget, float.NaN, true);
            p.Tick(30, 50, Budget, float.NaN, true);
            Assert.AreEqual(0.75f, p.Scale, "Không hạ dưới 75%.");
        }

        [Test]
        public void HeatStepsDownEvenWhenFramesAreOnBudget()
        {
            var p = new ResolutionPolicy();
            Assert.IsTrue(p.Tick(0, Budget, Budget, 0.95f, true));
            Assert.AreEqual(0.9f, p.Scale);
        }

        [Test]
        public void RecoversOnlyAfterTwentyCalmSeconds()
        {
            var p = new ResolutionPolicy();
            p.Tick(0, 50, Budget, float.NaN, true);
            for (int t = 10; t < 30; t++) Assert.IsFalse(p.Tick(t, Budget, Budget, 0.5f, true), "t=" + t);
            Assert.IsTrue(p.Tick(30, Budget, Budget, 0.5f, true));
            Assert.AreEqual(1f, p.Scale);
        }

        [Test]
        public void WarmDeviceDoesNotRecover()
        {
            var p = new ResolutionPolicy();
            p.Tick(0, 50, Budget, float.NaN, true);
            for (int t = 10; t < 60; t++) p.Tick(t, Budget, Budget, 0.8f, true);
            Assert.AreEqual(0.9f, p.Scale);
        }

        [Test]
        public void AutoPerformanceSettingDefaultsOnAndToggles()
        {
            var v = new SettingsValues();
            Assert.IsTrue(v.AutoPerformance);
            Assert.IsFalse(SettingsPresenter.Apply(v, "auto_performance").AutoPerformance);
        }

        [Test]
        public void SuspensionAndResetDoNotUseStaleThermalOrCalmTime()
        {
            var p = new ResolutionPolicy();
            p.Tick(0, 50, Budget, float.NaN, true);
            p.Tick(10, Budget, Budget, .5f, true);
            p.Suspend(90);
            Assert.IsFalse(p.Tick(91, Budget, Budget, .5f, true));
            Assert.AreEqual(.9f, p.Scale);
            Assert.IsFalse(p.Tick(100, Budget, Budget, .5f, true));
            Assert.IsTrue(p.Tick(111, Budget, Budget, .5f, true));
            p.Tick(130, 50, Budget, float.NaN, true);
            p.Reset();
            Assert.AreEqual(1f, p.Scale);
            Assert.IsFalse(p.Tick(140, double.NaN, Budget, .5f, true));
        }

        [Test]
        public void DisabledReturnsToFullResolution()
        {
            var p = new ResolutionPolicy();
            p.Tick(0, 50, Budget, float.NaN, true);
            Assert.IsTrue(p.Tick(1, 50, Budget, float.NaN, false));
            Assert.AreEqual(1f, p.Scale);
            Assert.IsFalse(p.Tick(2, 50, Budget, float.NaN, false));
        }
    }
}
