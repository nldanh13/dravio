using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class PresenterTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Hud_hides_crystal_before_hq10_and_keeps_diamond()
        {
            var s = FakeIsland.Create(Now);
            s.Account.HqLevel = 9;
            var ids = IslandPresenter.Hud(s, Now, Lang.Vi, R).Resources.Select(r => r.ResourceId).ToArray();
            CollectionAssert.DoesNotContain(ids, "crystal");
            CollectionAssert.Contains(ids, "diamond");
            s.Account.HqLevel = 10;
            ids = IslandPresenter.Hud(s, Now, Lang.Vi, R).Resources.Select(r => r.ResourceId).ToArray();
            CollectionAssert.Contains(ids, "crystal");
        }

        [Test]
        public void Hud_side_buttons_follow_hq_and_tutorial_gates()
        {
            var s = FakeIsland.Create(Now);
            s.Account.HqLevel = 1;
            s.Account.TutorialDone = false;
            var hud = IslandPresenter.Hud(s, Now, Lang.Vi, R);
            bool Vis(string id) => hud.Side.Concat(hud.Main).First(b => b.UxId == id).Visible;
            Assert.IsFalse(Vis("island.side.quest"));
            Assert.IsFalse(Vis("island.side.mail"));
            Assert.IsFalse(Vis("island.side.codex"));
            Assert.IsFalse(Vis("island.main.pve"));
            Assert.IsFalse(Vis("island.side.settings"), "UX01 §5: bước tân thủ không có nút");
            Assert.IsFalse(Vis("island.main.dragons"));

            s.Account.TutorialDone = true;
            hud = IslandPresenter.Hud(s, Now, Lang.Vi, R);
            Assert.IsTrue(Vis("island.side.quest"));
            Assert.IsFalse(Vis("island.side.mail"), "Túi, Hộp thư từ Nhà chính 2");
            Assert.IsFalse(Vis("island.main.pve"));
            Assert.IsTrue(Vis("island.side.settings"));
            Assert.IsTrue(Vis("island.main.dragons"));
        }

        [Test]
        public void Todo_is_folded_into_the_quest_button()
        {
            var s = FakeIsland.Create(Now);
            s.Account.TutorialDone = true;
            var hud = IslandPresenter.Hud(s, Now, Lang.Vi, R);
            var quest = hud.Side.First(b => b.UxId == "island.side.quest");
            var todo = hud.Main.First(b => b.UxId == "island.main.todo");
            int todoRows = IslandPresenter.Todo(s, Now, Lang.Vi, R).Rows.Count;
            int claimable = QuestPresenter.ClaimableCount(s, R.Quests);
            Assert.IsFalse(todo.Visible, "Việc cần làm không còn biểu tượng riêng trên đảo");
            Assert.AreEqual(claimable + todoRows, quest.BadgeCount);
            Assert.AreEqual(claimable == 0 && todoRows > 0 ? "quest?tab=todo" : "quest", quest.Target);
        }

        [Test]
        public void Builder_slots_show_running_idle_and_locked_with_reason()
        {
            var s = FakeIsland.Create(Now);
            var hud = IslandPresenter.Hud(s, Now, Lang.Vi, R);
            Assert.IsTrue(hud.HasXp);
            Assert.AreEqual(s.Account.LeaderModel, hud.LeaderTemplate);
            Assert.AreEqual("leader_profile", hud.AvatarTarget);
            Assert.AreEqual("resource_ledger", hud.ResourceTarget);
            var slots = hud.Builders;
            Assert.AreEqual(3, slots.Count);
            Assert.AreEqual(SlotState.Running, slots[0].State);
            Assert.IsTrue(slots[0].HasProgress);
            StringAssert.Contains("4g 12p", slots[0].DetailText);
            Assert.AreEqual(SlotState.Idle, slots[1].State);
            Assert.IsFalse(slots[1].HasProgress);
            Assert.AreEqual(SlotState.Locked, slots[2].State);
            Assert.IsFalse(slots[2].HasProgress);
            Assert.AreEqual("Mở thợ ở Nhà chính 4", slots[2].TitleText);
            Assert.AreEqual("island.builder.slot[3]", slots[2].UxId);
        }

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
        public void Todo_rows_follow_table_order_and_empty_state()
        {
            var s = FakeIsland.Create(Now);
            var rows = IslandPresenter.Todo(s, Now, Lang.Vi, R).Rows.Select(r => r.UxId).ToArray();
            CollectionAssert.AreEqual(
                new[] { "todo.row.harvest", "todo.row.feed", "todo.row.claim", "todo.row.builder", "todo.row.mail" }, rows);
            // P1 có 1 ô ấp: trứng đã nở chưa nhận vẫn giữ ô, nên chưa có dòng "Ô ấp trống".
            s.Jobs.RemoveAll(j => j.Kind == JobKind.Incubate);
            rows = IslandPresenter.Todo(s, Now, Lang.Vi, R).Rows.Select(r => r.UxId).ToArray();
            CollectionAssert.AreEqual(
                new[] { "todo.row.harvest", "todo.row.feed", "todo.row.builder", "todo.row.hatch", "todo.row.mail" }, rows);

            var empty = new IslandState();
            empty.Account.HqLevel = 1;
            var vm = IslandPresenter.Todo(empty, Now, Lang.Vi, R);
            Assert.IsEmpty(vm.Rows);
            StringAssert.StartsWith("Đảo đang ổn.", vm.EmptyText);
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
