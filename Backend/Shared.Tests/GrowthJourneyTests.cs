using System;
using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class GrowthJourneyTests
    {
        const long Origin = 1800000000;
        static readonly P1Rules Rules = P1Rules.Default;

        [Test]
        public void Age_transition_does_not_raise_the_price_of_a_submitted_meal()
        {
            long now = Origin;
            var s = FakeIsland.CreateGrowth(now);
            var server = new FakeServer(s, Rules, () => now);
            var d = s.Dragon(FakeIsland.GrowthChildId);
            DemoGrowth.SetSatiety(d, 80);
            var meal = DragonPresenter.Profile(s, d, now, Lang.Vi, Rules).Feed;
            long food = s.Balance("food");
            now = DemoGrowth.NextAt(d);
            var stale = server.Resolve("feed-old", meal.Endpoint, meal.TargetId, meal.Payload);
            FakeServer.Apply(s, stale);
            Assert.AreEqual(AgeStage.Juvenile, d.Age);
            Assert.AreEqual("PREVIEW_EXPIRED", stale.ErrorCode);
            Assert.AreEqual(food, s.Balance("food"));
            long price = DragonPresenter.FoodToFull(d, Rules);
            var fresh = DragonPresenter.Profile(s, d, now, Lang.En, Rules).Feed;
            Assert.AreNotEqual(meal.Payload, fresh.Payload);
            var receipt = server.Resolve("feed-new", fresh.Endpoint, fresh.TargetId, fresh.Payload);
            Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
            FakeServer.Apply(s, receipt);
            FakeServer.Apply(s, receipt);
            Assert.AreEqual(food - price, s.Balance("food"));
            Assert.AreEqual(100, d.Satiety);
        }

        [Test]
        public void Roster_review_survives_pending_notifications_but_not_an_island_change()
        {
            var s = FakeIsland.CreateGrowth(Origin);
            var server = new FakeServer(s, Rules, () => Origin);
            var d = s.Dragon(FakeIsland.GrowthChildId);
            var action = DragonPresenter.Profile(s, d, Origin, Lang.Vi, Rules).RosterMove;
            int events = 0;
            s.Changed += () => events++;
            long revision = s.Revision;
            s.Pending.Add(action.PendingKey);
            s.NotifyPresentationChanged();
            s.Syncing = true;
            s.NotifyPresentationChanged();
            s.Syncing = false;
            s.NotifyPresentationChanged();
            Assert.AreEqual(3, events);
            Assert.AreEqual(revision, s.Revision);
            var saved = server.Resolve("move", action.Endpoint, action.TargetId, action.Payload);
            Assert.IsTrue(saved.Accepted, saved.ErrorCode);
            FakeServer.Apply(s, saved);
            s.Pending.Remove(action.PendingKey);
            s.NotifyChanged();
            Assert.IsTrue(s.IsPreserved(d.Id));
            Assert.AreEqual(0, DemoGrowth.NextAt(d));
            Assert.AreEqual("VERSION_MISMATCH", server.Resolve("stale", action.Endpoint, action.TargetId, action.Payload).ErrorCode);
        }

        [Test]
        public void Parent_and_juvenile_keep_their_slots_and_one_reward_across_battle_retries()
        {
            long now = Origin;
            var s = FakeIsland.CreateGrowth(now);
            var d = s.Dragon(FakeIsland.GrowthChildId);
            var server = new FakeServer(s, Rules, () => now) { BattlePendingPolls = 1 };
            Assert.IsNull(PveSquadDraft.AvailableParent(s, d, now));
            now = DemoGrowth.NextAt(d);
            server.AdvanceTo(now);
            var parent = PveSquadDraft.AvailableParent(s, d, now);
            Assert.IsNotNull(parent);
            var party = new[] { parent.Id, null, null, d.Id, null };
            string payload = PvePresenter.Payload("PVE_001", party, "nearest", Rules);
            FakeReceipt Send(string value) => server.Resolve("first", PvePresenter.ResolveEndpoint, "PVE_001", value);
            long gold = s.Balance("gold");
            Assert.IsTrue(Send(payload).Pending);
            Assert.AreEqual("REQUEST_CONFLICT", Send(payload + "&bad=1").ErrorCode);
            Assert.AreEqual(gold, s.Balance("gold"));
            var receipt = Send(payload);
            Assert.IsTrue(receipt.Accepted, receipt.ErrorCode);
            Assert.IsTrue(receipt.Battle.Win);
            Assert.IsTrue(receipt.Battle.Log.Any());
            FakeServer.Apply(s, receipt);
            Assert.Greater(s.Balance("gold"), gold);
            Assert.Greater(d.Exp, 0);
            Assert.AreEqual(parent.Id, s.Pve.LastLineup[0]);
            Assert.AreEqual(d.Id, s.Pve.LastLineup[3]);
            var result = (s.Balance("gold"), d.Exp, d.Level, s.Pve.RepeatUsed);
            FakeServer.Apply(s, Send(payload));
            Assert.AreEqual(result, (s.Balance("gold"), d.Exp, d.Level, s.Pve.RepeatUsed));
            now = DemoGrowth.NextAt(d);
            server.AdvanceTo(now);
            Assert.AreEqual(AgeStage.Adult, d.Age);
            Assert.AreEqual(AgeStage.Juvenile, receipt.Battle.Portraits.Get(d.Id).Age);
        }
    }
}
