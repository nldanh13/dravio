using System;
using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class PushPlannerTests
    {
        // Múi giờ cố định UTC+7 để giờ địa phương dễ đọc; DST kiểm riêng.
        static readonly TimeZoneInfo Hcm = TimeZoneInfo.CreateCustomTimeZone("test+7", TimeSpan.FromHours(7), "test+7", "test+7");

        static DateTime Local(int day, int hour, int minute = 0)
            => new DateTime(2027, 3, day, hour, minute, 0, DateTimeKind.Utc).AddHours(-7);

        static PushRequest R(string id, PushKind k, DateTime utc) => new PushRequest(id, k, utc);

        static DateTime ToLocal(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(utc, Hcm);

        [Test]
        public void Routine_alerts_in_quiet_hours_move_to_eight_device_time()
        {
            var plan = PushPlanner.Plan(new[] { R("hatch1", PushKind.Hatch, Local(1, 23, 30)) }, new SettingsValues(), Hcm);
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(new DateTime(2027, 3, 2, 8, 0, 0), ToLocal(plan[0].AtUtc));
            Assert.AreEqual("push.body.hatch", plan[0].BodyKey);

            plan = PushPlanner.Plan(new[] { R("q", PushKind.Quest, Local(2, 5, 10)) }, new SettingsValues(), Hcm);
            Assert.AreEqual(new DateTime(2027, 3, 2, 8, 0, 0), ToLocal(plan[0].AtUtc), "sau nửa đêm dời tới 08:00 cùng ngày");

            Assert.IsTrue(PushPlanner.InQuietHours(new DateTime(2027, 1, 1, 22, 0, 0)));
            Assert.IsFalse(PushPlanner.InQuietHours(new DateTime(2027, 1, 1, 8, 0, 0)));
            Assert.IsFalse(PushPlanner.InQuietHours(new DateTime(2027, 1, 1, 21, 59, 0)));
        }

        [Test]
        public void Routine_alerts_within_thirty_minutes_become_one_digest_sent_when_the_last_happens()
        {
            var plan = PushPlanner.Plan(new[]
            {
                R("a", PushKind.Hatch, Local(1, 10, 0)),
                R("b", PushKind.Quest, Local(1, 10, 12)),
                R("c", PushKind.Hatch, Local(1, 10, 25)),
                R("d", PushKind.Evolve, Local(1, 10, 31)),
            }, new SettingsValues(), Hcm);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(3, plan[0].Count);
            Assert.AreEqual(new DateTime(2027, 3, 1, 10, 25, 0), ToLocal(plan[0].AtUtc), "không báo trước khi việc xong");
            Assert.AreEqual("push.body.digest", plan[0].BodyKey);
            CollectionAssert.AreEqual(new[] { PushKind.Hatch, PushKind.Quest }, plan[0].Kinds);
            Assert.AreEqual("push.body.evolve", plan[1].BodyKey);
        }

        [Test]
        public void Morning_backlog_from_the_night_is_one_notification()
        {
            var plan = PushPlanner.Plan(new[]
            {
                R("a", PushKind.Hatch, Local(1, 22, 30)),
                R("b", PushKind.Evolve, Local(2, 1, 0)),
                R("c", PushKind.Quest, Local(2, 6, 0)),
            }, new SettingsValues(), Hcm);
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(3, plan[0].Count);
            Assert.AreEqual(new DateTime(2027, 3, 2, 8, 0, 0), ToLocal(plan[0].AtUtc));
        }

        [Test]
        public void Economy_alerts_at_most_once_per_local_day()
        {
            var plan = PushPlanner.Plan(new[]
            {
                R("farm", PushKind.Economy, Local(1, 9, 0)),
                R("gold", PushKind.Economy, Local(1, 15, 0)),
                R("wood", PushKind.Economy, Local(1, 21, 0)),
                R("farm2", PushKind.Economy, Local(2, 9, 0)),
            }, new SettingsValues(), Hcm);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(new DateTime(2027, 3, 1, 9, 0, 0), ToLocal(plan[0].AtUtc));
            Assert.AreEqual(new DateTime(2027, 3, 2, 9, 0, 0), ToLocal(plan[1].AtUtc));
        }

        [Test]
        public void Critical_alerts_need_opt_in_and_only_they_pass_quiet_hours()
        {
            var night = Local(2, 2, 0);
            var reqs = new[] { R("atk", PushKind.IslandAttacked, night), R("rally", PushKind.AllianceRally, night.AddMinutes(1)), R("h", PushKind.Hatch, night) };
            var off = PushPlanner.Plan(reqs, new SettingsValues(), Hcm);
            Assert.IsTrue(off.All(d => !d.Critical), "mặc định tắt cảnh báo khẩn");
            Assert.AreEqual(1, off.Count);

            var on = new SettingsValues { PushAttack = true, PushRally = true };
            var plan = PushPlanner.Plan(reqs, on, Hcm);
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual(night, plan[0].AtUtc);
            Assert.IsTrue(plan[0].Critical && plan[1].Critical);
            Assert.AreEqual("push.body.attack", plan[0].BodyKey);
            Assert.AreEqual("push.body.rally", plan[1].BodyKey);
            Assert.AreEqual(new DateTime(2027, 3, 2, 8, 0, 0), ToLocal(plan[2].AtUtc), "tin thường vẫn chờ hết giờ yên tĩnh");

            on.PushMaster = false;
            Assert.IsEmpty(PushPlanner.Plan(reqs, on, Hcm), "tắt thông báo tổng thì không gửi gì");
        }

        [Test]
        public void Repeated_attacks_within_ten_minutes_ring_once_and_ids_are_deduplicated()
        {
            var on = new SettingsValues { PushAttack = true };
            var t = Local(1, 12, 0);
            var plan = PushPlanner.Plan(new[]
            {
                R("atk1", PushKind.IslandAttacked, t),
                R("atk1", PushKind.IslandAttacked, t),
                R("atk2", PushKind.IslandAttacked, t.AddMinutes(4)),
                R("atk3", PushKind.IslandAttacked, t.AddMinutes(12)),
            }, on, Hcm);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(2, plan[0].Count);
            Assert.AreEqual(1, plan[1].Count);
        }

        [Test]
        public void Disabled_categories_are_dropped()
        {
            var v = new SettingsValues { PushHatch = false };
            var plan = PushPlanner.Plan(new[] { R("h", PushKind.Hatch, Local(1, 12)), R("r", PushKind.Research, Local(1, 12)) }, v, Hcm);
            Assert.IsEmpty(plan, "tắt ấp và nghiên cứu mặc định tắt");
        }

        [Test]
        public void Quiet_end_respects_daylight_saving_in_device_zone()
        {
            var rules = new[]
            {
                TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2000, 1, 1), new DateTime(2100, 12, 31), TimeSpan.FromHours(1),
                    TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 2, DayOfWeek.Sunday),
                    TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 2, 0, 0), 11, 1, DayOfWeek.Sunday)),
            };
            var ny = TimeZoneInfo.CreateCustomTimeZone("test-us-east", TimeSpan.FromHours(-5), "test-us-east", "std", "dst", rules);
            // 14/03/2027 là Chủ nhật thứ hai của tháng 3: đồng hồ nhảy 02:00 → 03:00 trong đêm.
            var due = new DateTime(2027, 3, 14, 6, 30, 0, DateTimeKind.Utc); // 01:30 EST
            var at = PushPlanner.NextAllowedUtc(due, ny);
            Assert.AreEqual(new DateTime(2027, 3, 14, 8, 0, 0), TimeZoneInfo.ConvertTimeFromUtc(at, ny));
            Assert.AreEqual(new DateTime(2027, 3, 14, 12, 0, 0, DateTimeKind.Utc), at, "08:00 EDT = 12:00 UTC");
        }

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
