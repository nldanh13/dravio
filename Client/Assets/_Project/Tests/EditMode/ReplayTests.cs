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
            // Reuse a recorded crit fixture across independent replay engines.
            using var server = new FakeServer(s, R, () => Now, replaySeed: 4137097213u);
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
            var b = Fight(FakeIsland.Create(Now), "different-request", "PVE_004", "DRG_A2", "DRG_A3");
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
        public void Warmed_replay_matches_full_fold_at_4x_and_after_seek()
        {
            var s = FakeIsland.Create(Now);
            var o = Fight(s, "interval", "PVE_004", "DRG_A2", "DRG_A3");
            var reuse = new ReplayFrameVM();
            ReplayPresenter.Warm(s, o, Lang.Vi, R, reuse);
            int end = ReplayPresenter.EndTick(o), previous = -1;
            foreach (int tick in new[] { 0, 4, 8, 8, end, 1, 5, 9, end })
            {
                var actual = ReplayPresenter.Frame(s, o, previous, tick, Lang.Vi, R, reuse);
                var expected = ReplayPresenter.Frame(s, o, previous, tick, Lang.Vi, R);
                Assert.AreEqual(expected.EnemyHp01, actual.EnemyHp01);
                CollectionAssert.AreEqual(expected.Cards.Select(c => c.Hp01), actual.Cards.Select(c => c.Hp01));
                CollectionAssert.AreEqual(expected.Floats.Select(f => f.Label), actual.Floats.Select(f => f.Label));
                previous = tick;
            }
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
        public void Float_label_joins_skill_amount_and_tag()
        {
            var o = Fight(FakeIsland.Create(Now), "label", "PVE_004", "DRG_A2", "DRG_A3");
            var vm = ReplayPresenter.Frame(FakeIsland.Create(Now), o, -1, ReplayPresenter.EndTick(o), Lang.Vi, R);
            Assert.IsTrue(vm.Floats.Any(f => f.Tag != null), "trận mẫu phải có chí mạng hoặc khắc chế");
            foreach (var f in vm.Floats)
            {
                string line = f.Tag != null ? f.Text + " " + f.Tag : f.Text;
                Assert.AreEqual(f.Skill == null ? line : line == "" ? f.Skill : f.Skill + "  " + line, f.Label);
            }
        }

        [Test]
        public void Warmed_replay_reuses_every_line_and_clock()
        {
            var s = FakeIsland.Create(Now);
            var o = Fight(s, "warm", "PVE_004", "DRG_A2", "DRG_A3");
            var vm = new ReplayFrameVM { ClockSuffix = " / " + ReplayPresenter.Clock(ReplayPresenter.EndTick(o)) };
            ReplayPresenter.Warm(s, o, Lang.Vi, R, vm);
            Assert.IsEmpty(vm.Floats, "mở màn không phát trước số nào");
            int end = ReplayPresenter.EndTick(o);
            var first = ReplayPresenter.Frame(s, o, -1, end, Lang.Vi, R, vm).Floats.ToArray();
            string clock = vm.TimerText;
            Assert.AreEqual(o.Log.Count, first.Length);
            StringAssert.EndsWith(" / " + ReplayPresenter.Clock(end), clock);
            ReplayPresenter.Frame(s, o, end, 0, Lang.Vi, R, vm);
            var again = ReplayPresenter.Frame(s, o, -1, end, Lang.Vi, R, vm).Floats.ToArray();
            for (int i = 0; i < first.Length; i++) Assert.AreSame(first[i], again[i]);
            Assert.AreSame(clock, vm.TimerText);
        }

#if !UNITY_5_3_OR_NEWER // Bộ đếm theo luồng của .NET; trong Unity dùng cảnh pve_battle_4x của Playtester.
        [Test]
        public void Warmed_replay_allocates_nothing_while_playing()
        {
            var s = FakeIsland.Create(Now);
            var warmup = Fight(s, "gc", "PVE_004", "DRG_A2", "DRG_A3");
            Played(s, warmup); // Lượt đầu để JIT biên dịch.
            Assert.AreEqual(0, Played(s, warmup));
        }

        [Test]
        public void Demo_server_second_without_completions_does_not_allocate()
        {
            var server = new FakeServer(FakeIsland.Create(Now), R, () => Now);
            server.AdvanceTo(Now);
            Assert.IsEmpty(server.AdvanceTo(Now + 1));
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int t = 2; t < 60; t++) server.AdvanceTo(Now + t);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
        }

        static long Played(IslandState s, BattleOutcome o)
        {
            var vm = new ReplayFrameVM();
            ReplayPresenter.Warm(s, o, Lang.Vi, R, vm);
            var play = DemoReplay.Playback(o, R);
            var events = new System.Collections.Generic.List<Dravio.Core.Network.BattleReplayV1.Event>(64);
            int end = ReplayPresenter.EndTick(o), shown = 0;
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t <= end; t++)
            {
                events.Clear();
                play.AdvanceTo(t, events);
                shown += ReplayPresenter.Frame(s, o, t - 1, t, Lang.Vi, R, vm).Floats.Count;
            }
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(o.Log.Count, shown);
            return bytes;
        }
#endif

        [Test]
        public void Speed_cycles()
        {
            Assert.AreEqual(2, ReplayPresenter.NextSpeed(1));
            Assert.AreEqual(1, ReplayPresenter.NextSpeed(4));
            Assert.AreEqual("1:42", ReplayPresenter.Clock(1020));
        }
    }
}
