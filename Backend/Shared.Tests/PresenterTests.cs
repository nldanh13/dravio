using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class PresenterTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Badge_priority_sick_over_hungry_over_tired()
        {
            var d = new DragonState { Health = 30, Satiety = 10, Energy = 0 };
            Assert.AreEqual(DragonBadge.Sick, DragonPresenter.Badge(d, Now, R));
            d.Health = 90;
            Assert.AreEqual(DragonBadge.Hungry, DragonPresenter.Badge(d, Now, R));
            d.Satiety = 50;
            Assert.AreEqual(DragonBadge.Tired, DragonPresenter.Badge(d, Now, R));
            d.Energy = 50;
            d.Task = new DragonTask { EndAt = Now };
            Assert.AreEqual(DragonBadge.Done, DragonPresenter.Badge(d, Now, R));
            d.Task = null;
            Assert.AreEqual(DragonBadge.None, DragonPresenter.Badge(d, Now, R));
        }

        [Test]
        public void Feed_action_locks_with_reason_and_offline_shows_waiting()
        {
            var s = FakeIsland.Create(Now);
            var full = s.Dragons.First(d => d.Satiety == 100);
            var vm = DragonPresenter.Profile(s, full, Now, Lang.Vi, R);
            Assert.IsFalse(vm.Feed.Enabled);
            Assert.AreEqual("Đã no", vm.Feed.DisabledReasonText);

            var hungry = s.Dragons.First(d => d.Satiety < 25);
            s.Online = false;
            vm = DragonPresenter.Profile(s, hungry, Now, Lang.Vi, R);
            Assert.IsFalse(vm.Feed.Enabled);
            Assert.AreEqual("Chờ mạng", vm.Feed.LabelText);
        }

        [Test]
        public void Food_to_full_uses_age_multiplier()
        {
            var d = new DragonState { Satiety = 60, Age = AgeStage.Adult };
            Assert.AreEqual(120, DragonPresenter.FoodToFull(d, R));
            d.Age = AgeStage.Baby;
            Assert.AreEqual(40, DragonPresenter.FoodToFull(d, R));
        }

        [Test]
        public void Receipt_is_the_only_balance_writer_and_is_idempotent()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R);
            var hungry = s.Dragons.First(d => d.Satiety < 25);
            long food = s.Balance("food");
            long cost = DragonPresenter.FoodToFull(hungry, R);

            var r1 = server.Resolve("req-1", "UI_dragon_profile_feed", hungry.Id);
            Assert.AreEqual(food, s.Balance("food"), "chưa áp biên nhận thì không đổi số dư");
            FakeServer.Apply(s, r1);
            Assert.AreEqual(food - cost, s.Balance("food"));
            Assert.AreEqual(100, hungry.Satiety);

            var again = server.Resolve("req-1", "UI_dragon_profile_feed", hungry.Id);
            Assert.AreSame(r1, again, "cùng request_id trả cùng biên nhận");
        }

        [Test]
        public void Feed_rejects_with_error_catalog_code_when_food_short()
        {
            var s = FakeIsland.Create(Now);
            s.Balances["food"] = 1;
            var hungry = s.Dragons.First(d => d.Satiety < 25);
            var r = new FakeServer(s, R).Resolve("req-2", "UI_dragon_profile_feed", hungry.Id);
            Assert.IsFalse(r.Accepted);
            Assert.AreEqual("INSUFFICIENT_FOOD", r.ErrorCode);
        }
    }
}
