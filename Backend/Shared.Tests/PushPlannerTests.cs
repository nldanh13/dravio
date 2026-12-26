using System;
using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class PushPlannerTests
    {
        // Múi giờ cố định UTC+7 để giờ địa phương dễ đọc; DST kiểm riêng.
        static readonly TimeZoneInfo Hcm = TimeZoneInfo.CreateCustomTimeZone("test+7", TimeSpan.FromHours(7), "test+7", "test+7");

        static DateTime Local(int day, int hour, int minute = 0)
            => new DateTime(2027, 3, day, hour, minute, 0, DateTimeKind.Utc).AddHours(-7);

        static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Hcm);

        [Test]
        public void Settings_show_critical_toggles_off_by_default_and_locked_with_master()
        {
            var v = new SettingsValues();
            var rows = SettingsPresenter.Screen(v, "notify", FakeIsland.Create(1_800_000_000), "uid", "1", "1", false, Lang.Vi).Rows;
            var attack = rows.Single(r => r.Key == "push.attack");
            var rally = rows.Single(r => r.Key == "push.rally");
            Assert.IsFalse(attack.On);
            Assert.IsFalse(rally.On);
            Assert.IsNotNull(attack.DescText);
            Assert.IsTrue(SettingsPresenter.Apply(v, "push.attack").PushAttack);
            Assert.IsTrue(SettingsPresenter.Apply(v, "push.rally").PushRally);
            var off = SettingsPresenter.Apply(v, "push_master");
            rows = SettingsPresenter.Screen(off, "notify", FakeIsland.Create(1_800_000_000), "uid", "1", "1", false, Lang.Vi).Rows;
            Assert.IsFalse(rows.Single(r => r.Key == "push.attack").Enabled);
        }
    }
}
