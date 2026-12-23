using Dravio.Tests.Playtester;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class PerfGateBudgetTests
    {
        [Test]
        public void Egg_focus_requires_visible_stable_target_even_when_camera_flag_sticks()
        {
            var f = new TutorialFocus();
            bool Probe(float t, float x, float zoom, bool visible = true, bool moving = true) =>
                f.Ready(t, visible, moving, x, 80, 20, 20, zoom);
            Assert.IsFalse(Probe(0, 80, 40));
            Assert.IsFalse(Probe(.15f, 80.7f, 40));
            Assert.IsFalse(Probe(.3f, 81.4f, 40));
            Assert.IsFalse(Probe(.6f, 81.4f, 41));
            Assert.IsFalse(Probe(.8f, 81.4f, 41, false));
            Assert.IsFalse(Probe(1, 81.4f, 41));
            Assert.IsTrue(Probe(1.3f, 81.4f, 41));
            Assert.IsFalse(Probe(2, 81, 41, false, false));
            Assert.IsTrue(Probe(3, 81, 41, true, false));
        }

        static PerfSample Sample(long draw, long setPass)
        {
            var s = new PerfSample(60) { Count = 60 };
            for (int i = 0; i < s.Count; i++)
            {
                s.Ms[i] = 10;
                s.Draw[i] = draw;
                s.SetPass[i] = setPass;
                s.Gc[i] = 1;
            }
            return s;
        }

        [TestCase("low", 119, Verdict.Pass)]
        [TestCase("medium", 119, Verdict.Pass)]
        [TestCase("low", 120, Verdict.Fail)]
        [TestCase("medium", 120, Verdict.Fail)]
        [TestCase("low", 222, Verdict.Fail)]
        [TestCase("medium", 525, Verdict.Fail)]
        [TestCase("medium", 0, Verdict.Fail)]
        public void Both_island_zoom_tiers_require_real_draw_counter_below_120(string tier, long draw, Verdict verdict)
            => Assert.AreEqual(verdict, PerfGate.Judge("island_zoom", tier, Sample(draw, 40), Sample(0, 0), null).Verdict);

        [Test]
        public void SetPass_round_trips_baseline_and_reports_regression()
        {
            var old = PerfGate.Judge("island_zoom", "low", Sample(100, 40), Sample(0, 0), null);
            var parsed = PerfGate.Parse(PerfGate.CsvHeader + "\n" + PerfGate.Csv(old))["island_zoom/low"];
            Assert.AreEqual(40, parsed.SetPassMax);
            var result = PerfGate.Judge("island_zoom", "low", Sample(100, 50), Sample(0, 0), parsed);
            Assert.AreEqual(Verdict.Warn, result.Verdict);
            Assert.IsTrue(result.Notes.Exists(n => n.Contains("SetPass")));
        }

        [Test]
        public void Pve_medium_retains_existing_budget()
            => Assert.AreEqual(Verdict.Warn, PerfGate.Judge("pve_battle_4x", "medium", Sample(151, 50), Sample(0, 0), null).Verdict);
    }
}
