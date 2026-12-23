using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class ReplayTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        static BattleOutcome Fight(IslandState s, string req, string stage, params string[] team)
        {
            var server = new FakeServer(s, R, () => Now);
            var r = server.Resolve(req, PvePresenter.ResolveEndpoint, stage, PvePresenter.Payload(stage, team, "nearest", R));
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            return r.Battle;
        }

        [Test]
        public void Win_log_empties_enemy_hp_at_end()
        {
            var s = FakeIsland.Create(Now);
            var o = Fight(s, "b1", "PVE_004", "DRG_A2", "DRG_A3");
            Assert.IsTrue(o.Win);
            Assert.Greater(o.Log.Count, 0);
            var start = ReplayPresenter.Frame(s, o, -1, 0, Lang.Vi, R);
            Assert.AreEqual(1f, start.EnemyHp01);
            Assert.AreEqual("0:00", start.TimerText);
            Assert.AreEqual(2, start.Cards.Count);
            Assert.AreEqual("replay.card[1]", start.Cards[0].UxId);
            Assert.IsFalse(start.Finished);

            int end = ReplayPresenter.EndTick(o);
            var last = ReplayPresenter.Frame(s, o, end - 1, end, Lang.Vi, R);
            Assert.AreEqual(0f, last.EnemyHp01, 0.0001f);
            Assert.IsTrue(last.Finished);
            Assert.IsTrue(last.Cards.All(c => !c.Defeated), "thắng: không rồng nào gục trong bản giả");
            Assert.AreEqual(ReplayPresenter.Clock(o.Seconds * 10), last.TimerText);
        }

        [Test]
        public void Frame_reports_only_new_events_and_is_deterministic()
        {
            var s = FakeIsland.Create(Now);
            var a = Fight(s, "same", "PVE_004", "DRG_A2", "DRG_A3");
            var b = Fight(FakeIsland.Create(Now), "same", "PVE_004", "DRG_A2", "DRG_A3");
            Assert.AreEqual(a.Log.Count, b.Log.Count);
            int all = 0, prev = -1;
            for (int t = 0; t <= ReplayPresenter.EndTick(a); t += 7)
            {
                all += ReplayPresenter.Frame(s, a, prev, t, Lang.Vi, R).Floats.Count;
                prev = t;
            }
            all += ReplayPresenter.Frame(s, a, prev, ReplayPresenter.EndTick(a), Lang.Vi, R).Floats.Count;
            Assert.AreEqual(a.Log.Count, all);
        }

        [Test]
        public void Lose_keeps_enemy_hp()
        {
            var s = FakeIsland.Create(Now);
            s.Pve.FirstWins.Add("PVE_004");
            s.Pve.FirstWins.Add("PVE_005"); // Two opponents outmatch the single juvenile.
            var o = Fight(s, "l1", "PVE_006", "DRG_A3");
            Assert.IsFalse(o.Win);
            int end = ReplayPresenter.EndTick(o);
            var last = ReplayPresenter.Frame(s, o, end - 1, end, Lang.Vi, R);
            Assert.Greater(last.EnemyHp01, 0f);
            if (!o.Timeout) Assert.IsTrue(last.Cards.All(c => c.Defeated), "toàn đội gục");
        }

        [Test]
        public void ReusedFrameMatchesFreshFrameAcrossSeekAndLocale()
        {
            var island = FakeIsland.Create(Now);
            var outcome = Fight(island, "reuse", "PVE_004", "DRG_A2", "DRG_A3");
            var buffer = new ReplayFrameVM();
            int end = ReplayPresenter.EndTick(outcome), previous = -1;
            foreach (int tick in new[] {0, 12, end, 7, 13, end})
                foreach (var lang in new[] {Lang.Vi, Lang.En})
                {
                    var fresh = ReplayPresenter.Frame(island, outcome, previous, tick, lang, R);
                    var reused = ReplayPresenter.Frame(island, outcome, previous, tick, lang, R, buffer);
                    Assert.AreSame(buffer, reused);
                    Assert.AreEqual(fresh.TimerText, reused.TimerText);
                    Assert.AreEqual(fresh.EnemyText, reused.EnemyText);
                    Assert.AreEqual(fresh.EnemyHp01, reused.EnemyHp01);
                    CollectionAssert.AreEqual(fresh.Cards.Select(c => c.Hp01), reused.Cards.Select(c => c.Hp01));
                    CollectionAssert.AreEqual(fresh.Cards.Select(c => c.NameText), reused.Cards.Select(c => c.NameText));
                    CollectionAssert.AreEqual(fresh.Floats.Select(f => f.Text), reused.Floats.Select(f => f.Text));
                    previous = tick;
                }
        }

        [Test]
        public void Speed_cycles()
        {
            Assert.AreEqual(2, ReplayPresenter.NextSpeed(1));
            Assert.AreEqual(1, ReplayPresenter.NextSpeed(4));
            Assert.AreEqual("1:42", ReplayPresenter.Clock(1020));
        }
    }
}
