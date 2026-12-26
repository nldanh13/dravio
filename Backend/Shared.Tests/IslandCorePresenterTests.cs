using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class IslandCorePresenterTests
    {
        const long Now = 1_800_000_000;

        static IslandState Island()
        {
            var s = FakeIsland.Create(Now);
            typeof(IslandCoreState).GetProperty(nameof(IslandCoreState.Enabled)).SetValue(s.Core, true);
            s.Jobs.Clear();
            return s;
        }

        [Test]
        public void Leader_and_dragon_orders_never_substitute_for_each_other()
        {
            var s = Island();
            string Tend(string id) => IslandCorePresenter.Payload(s, Now, "core.tend", id, null);
            Assert.AreEqual("dragon_id=", Tend(null));
            Assert.AreEqual("dragon_id=DRG_A2", Tend("DRG_A2"));
            Assert.IsNull(Tend("gone"));
            Assert.IsNull(Tend("DRG_A5"), "Baby");
            var d = s.Dragon("DRG_A2");
            d.Satiety = 0;
            Assert.IsNull(Tend(d.Id));
            Assert.AreEqual("Cần cho ăn", IslandCorePresenter.Unavailable(d, true, Now, Lang.Vi));
            Assert.IsNull(IslandCorePresenter.Unavailable(d, false, Now, Lang.Vi));
            Assert.AreEqual("dragon_id=", Tend(null));
            s.Jobs.Add(new JobState { TargetId = "B_HQ", Kind = JobKind.Upgrade });
            Assert.IsNull(Tend(null));
        }

        [Test]
        public void Team_order_and_storm_identity_are_bound_to_the_active_window()
        {
            var s = Island();
            s.Core.StormAt = Now;
            s.Core.EndsAt = Now + IslandCoreState.StormSeconds;
            var team = new[] { "DRG_A6", "DRG_A2" };
            string Defend(long at, string[] ids) => IslandCorePresenter.Payload(s, at, "core.defend", null, ids);
            Assert.IsNull(Defend(Now - 1, team));
            Assert.AreEqual("storm_at=1800000000&dragon_ids=DRG_A6,DRG_A2", Defend(Now, team));
            Assert.IsNull(Defend(s.Core.EndsAt, team));
            Assert.IsNull(Defend(Now, new string[0]));
            Assert.IsNull(Defend(Now, new[] { "DRG_A2", "DRG_A2" }));
            Assert.IsNull(Defend(Now, new[] { "DRG_A2", "gone" }));
            Assert.IsNull(Defend(Now, new[] { "DRG_A2", "DRG_A1" }), "Busy dragon");
            Assert.IsNull(IslandCorePresenter.Payload(s, Now, "core.tend", null, null));
            Assert.AreEqual("storm_at=1800000000", IslandCorePresenter.Payload(s, Now, "core.shelter", null, null));
            Assert.IsNull(IslandCorePresenter.Payload(s, s.Core.EndsAt, "core.shelter", null, null));
            s.Pending.Add("other");
            Assert.IsNull(Defend(Now, team));
            s.Pending.Clear();
            s.Online = false;
            Assert.IsNull(Defend(Now, team));
            s.Online = true;
            s.Account.TutorialDone = false;
            Assert.IsNull(Defend(Now, team));
        }

        [Test]
        public void Countdown_is_continuous_across_a_delayed_expiry_snapshot()
        {
            var s = Island();
            var c = s.Core;
            c.TendEndsAt = Now + IslandCoreState.TendSeconds;
            c.StormAt = c.TendEndsAt + IslandCoreState.WarningSeconds;
            c.EndsAt = c.StormAt + IslandCoreState.StormSeconds;
            long Remaining(long t) => IslandCorePresenter.Remaining(c, c.Phase(s, t), t);
            Assert.AreEqual(IslandCoreState.TendSeconds, Remaining(Now));
            Assert.AreEqual(IslandCoreState.WarningSeconds, Remaining(c.TendEndsAt));
            Assert.AreEqual(IslandCoreState.StormSeconds, Remaining(c.StormAt));
            Assert.AreEqual(1, Remaining(c.EndsAt - 1));
            long next = c.EndsAt + IslandCoreState.RecoverySeconds;
            Assert.AreEqual(5, Remaining(next - 5));
            c.EndsAt = c.StormAt = c.TendEndsAt = 0;
            c.NextAt = next;
            Assert.AreEqual(5, Remaining(next - 5));
            Assert.AreEqual(0, Remaining(next));
            Assert.AreEqual("Bão băng", IslandCorePresenter.PhaseText(CorePhase.Storm, Lang.Vi));
            Assert.AreEqual("Ice storm", IslandCorePresenter.PhaseText(CorePhase.Storm, Lang.En));
        }

        [Test]
        public void Expired_summary_or_locked_replay_never_substitutes_another_battle()
        {
            var s = Island();
            var c = s.Core;
            c.LastId = "latest";
            c.LastBattle = new BattleOutcome();
            Assert.IsNull(IslandCorePresenter.Replay(s, c.LastId));
            c.LastBattle.Log.Add(new BattleEvent());
            Assert.IsNull(IslandCorePresenter.Replay(s, "expired"));
            Assert.AreSame(c.LastBattle, IslandCorePresenter.Replay(s, "latest"));
            s.Account.TutorialDone = false;
            Assert.IsNull(IslandCorePresenter.Replay(s, "latest"));
        }
    }
}
