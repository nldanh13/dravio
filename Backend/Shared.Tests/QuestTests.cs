using System;
using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class QuestTests
    {
        const long Now = 1_800_000_000; // thứ Sáu 2027-01-15 08:00 UTC
        static readonly P1Rules R = P1Rules.Default;
        static QuestCatalog Cat => R.Quests;

        [Test]
        public void Catalog_copies_gamedata()
        {
            Assert.AreEqual(100, Cat.Main.Count);
            Assert.AreEqual(5, Cat.Daily.Count);
            Assert.AreEqual(6, Cat.Weekly.Count);
            Assert.AreEqual(3, Cat.DailyChestDef.Threshold);
            var q2 = Cat.Get("QST_002");
            Assert.AreEqual("QST_001", q2.Previous);
            Assert.AreEqual("hq_level", q2.Event);
            Assert.AreEqual("A New Egg — Snow Dragon", q2.Name.Value.Get(Lang.En));
            Assert.IsTrue(q2.Rewards.Any(r => r.Type == QuestReward.Kind.Egg && r.Id == "DRG_022"));
        }

        [Test]
        public void Reset_times_follow_utc_day_and_monday()
        {
            var day = DateTimeOffset.FromUnixTimeSeconds(QuestProgress.NextDayAt(Now));
            Assert.AreEqual(new DateTimeOffset(2027, 1, 16, 0, 0, 0, TimeSpan.Zero), day);
            var week = DateTimeOffset.FromUnixTimeSeconds(QuestProgress.NextWeekAt(Now));
            Assert.AreEqual(DayOfWeek.Monday, week.DayOfWeek);
            Assert.AreEqual(new DateTimeOffset(2027, 1, 18, 0, 0, 0, TimeSpan.Zero), week);
        }

        [Test]
        public void Main_tab_orders_claimable_active_claimed_and_caps_active()
        {
            var s = FakeIsland.Create(Now);
            var vm = QuestPresenter.Screen(s, QuestTab.Main, Now, Lang.Vi, R);
            var ids = vm.Rows.Select(r => r.QuestId).ToArray();
            CollectionAssert.AreEqual(new[] { "QST_003", "QST_023", "QST_012", "QST_062", "QST_031", "QST_011" }, ids);
            Assert.AreEqual(QuestRowState.Claimed, vm.Rows.Last().State);
            Assert.AreEqual(QuestPresenter.MainActiveMax, vm.Rows.Count(r => r.State == QuestRowState.Active));
            Assert.AreEqual("Nhận tất cả (2)", vm.ClaimAll.LabelText);
            Assert.AreEqual("180/200", vm.Rows[2].ProgressText);
            Assert.AreEqual("building?id=B_GOLD", vm.Rows[2].Go.Target);
            Assert.IsNull(vm.ResetText, "tab Chính không làm mới");
            Assert.AreEqual(5, QuestPresenter.ClaimableCount(s, Cat), "huy hiệu HUD = mọi tab");
            Assert.IsTrue(vm.Tabs.All(t => t.Dot));
        }

        [Test]
        public void Locked_until_tutorial_done()
        {
            var s = FakeIsland.Create(Now);
            s.Account.TutorialDone = false;
            var vm = QuestPresenter.Screen(s, QuestTab.Main, Now, Lang.Vi, R);
            Assert.IsTrue(vm.Rows.Where(r => r.State != QuestRowState.Claimed).All(r => r.State == QuestRowState.Locked && r.LockText != null));
            Assert.IsNull(vm.ClaimAll);
        }

        [Test]
        public void Claim_grants_rewards_once_and_advances_chain()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            long gold = s.Balance("gold"), xp = s.Account.LeaderExp;
            int eggs = s.StoredEggs;
            var r = server.Resolve("req1", QuestCatalog.ClaimEndpoint, "QST_003", "period_id=");
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(gold + 100, s.Balance("gold"));
            Assert.AreEqual(xp + 50, s.Account.LeaderExp);
            Assert.AreEqual(eggs + 1, s.StoredEggs);
            Assert.AreSame(r, server.Resolve("req1", QuestCatalog.ClaimEndpoint, "QST_003", "period_id="), "cùng request_id cùng biên nhận");
            Assert.AreEqual("ALREADY_CLAIMED", server.Resolve("req2", QuestCatalog.ClaimEndpoint, "QST_003", "period_id=").ErrorCode);
            Assert.AreEqual("NOT_READY", server.Resolve("req3", QuestCatalog.ClaimEndpoint, "QST_004", "period_id=").ErrorCode, "Nhà chính 4 < 5");

            var vm = QuestPresenter.Screen(s, QuestTab.Main, Now, Lang.Vi, R);
            Assert.IsTrue(vm.Rows.Any(x => x.QuestId == "QST_003" && x.State == QuestRowState.Claimed));
            Assert.IsTrue(vm.Rows.Any(x => x.QuestId == "QST_004" && x.State == QuestRowState.Active), "chuỗi sang nhiệm vụ kế");
        }

        [Test]
        public void Daily_three_claims_open_chest_and_count_a_completed_day()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            string period = "period_id=d" + s.Quests.DayId;
            Assert.AreEqual("NOT_READY", server.Resolve("old", QuestCatalog.ClaimEndpoint, "DLY_01", "period_id=d1").ErrorCode, "kỳ cũ");
            foreach (var id in new[] { "DLY_01", "DLY_05" })
            {
                var r = server.Resolve("r" + id, QuestCatalog.ClaimEndpoint, id, period);
                Assert.IsTrue(r.Accepted, r.ErrorCode);
                FakeServer.Apply(s, r);
            }
            var daily = QuestPresenter.Screen(s, QuestTab.Daily, Now, Lang.Vi, R);
            Assert.AreEqual(QuestRowState.Claimable, daily.Points.ChestState);
            Assert.IsTrue(daily.Points.Chest.Enabled);
            Assert.AreEqual(3, s.Quests.Weekly["daily_complete"]);
            var weekly = QuestPresenter.Screen(s, QuestTab.Weekly, Now, Lang.Vi, R);
            Assert.AreEqual(QuestRowState.Claimable, weekly.Rows.Single(x => x.QuestId == "WEEKLY_MATERIALS").State);
            StringAssert.StartsWith("Làm mới sau", weekly.ResetText);
            Assert.AreEqual("+3", weekly.Rows.Single(x => x.QuestId == "WEEKLY_MATERIALS").MoreRewardsText);
        }
    }
}
