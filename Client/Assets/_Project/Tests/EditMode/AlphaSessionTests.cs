using System;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.State;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class AlphaSessionTests
    {
        [Test]
        public void AggregatesForegroundTimeWithoutInventingCompletedTutorialSteps()
        {
            var s = new AlphaSession();
            s.Start(1); // region already accepted before opening the island
            s.Frame(.02); s.Frame(.04);
            s.ObserveTutorial(3);
            s.Frame(.10);
            s.Frame(double.NaN); s.Frame(-1);
            s.Summarize();
            Assert.AreEqual(1, s.tutorialAtStart);
            Assert.AreEqual(3, s.tutorialCompleted);
            Assert.AreEqual(0, s.tutorialSeconds[0]);
            Assert.AreEqual(.06, s.tutorialSeconds[1], .00001);
            Assert.AreEqual(.10, s.tutorialSeconds[2], .00001);
            Assert.AreEqual(.16, s.activeSeconds, .00001);
            Assert.AreEqual(3 / .16, s.meanFps, .00001);
            Assert.AreEqual(10, s.minFps, .00001);
        }
        [Test]
        public void DistinguishesResultsUnconfirmedAndSkippedReplay()
        {
            var s = new AlphaSession();
            Assert.AreEqual(-1, AlphaSession.Stage("PVE_021"));
            Assert.AreEqual(-1, AlphaSession.Stage("PLAYER_TOKEN"));
            int stage = AlphaSession.Stage("PVE_020");
            s.Battle(stage, true); s.Battle(stage, false);
            s.Unconfirmed(stage); s.SkipReplay(stage);
            Assert.AreEqual(1, s.pveWins[19]); Assert.AreEqual(1, s.pveLosses[19]);
            Assert.AreEqual(1, s.pveUnconfirmed[19]); Assert.AreEqual(1, s.replaySkipped[19]);
            Assert.AreEqual(0, s.pveWins[0]);
        }
        [Test]
        public void NumericSchemaAndPerformanceMetricsAreBounded()
        {
            var s = new AlphaSession();
            s.Memory(400, 800); s.Memory(200, 500);
            s.Resolution(1, 1); s.Resolution(.9, 1); s.Resolution(.85, 1); s.Resolution(.75, 1);
            s.ExceptionCategory(0); s.ExceptionCategory(5); s.ExceptionCategory(999);
            Assert.AreEqual(400, s.peakUnityReservedBytes);
            Assert.AreEqual(800, s.peakProcessWorkingSetBytes);
            Assert.AreEqual(.75, s.minRenderScale);
            Assert.AreEqual(3, s.resolutionChanges);
            CollectionAssert.AreEqual(new[] {1d,1d,1d,1d}, s.resolutionSeconds);
            Assert.AreEqual(2, s.exceptions.Sum());
            foreach (var field in typeof(AlphaSession).GetFields())
            {
                var t = field.FieldType;
                if (t.IsArray) t = t.GetElementType();
                Assert.IsTrue(t == typeof(int) || t == typeof(long) || t == typeof(double) || t == typeof(bool), field.Name);
            }
        }
        [Test]
        public void FrozenPveCopyHasBothLocalesAndNoRawKeys()
        {
            var rules = P1Rules.Default;
            foreach (var stage in rules.Pve.Stages)
            {
                string name = "ui.arena." + stage.Id, desc = "ui.arena.desc." + stage.Id;
                Assert.IsTrue(Loc.Has(name)); Assert.IsTrue(Loc.Has(desc));
                Assert.AreEqual(stage.Name, Loc.Get(name, Lang.Vi)); Assert.AreEqual(stage.Description, Loc.Get(desc, Lang.Vi));
                Assert.AreNotEqual(Loc.Get(name, Lang.Vi), Loc.Get(name, Lang.En));
                Assert.AreNotEqual(Loc.Get(desc, Lang.Vi), Loc.Get(desc, Lang.En));
            }
            foreach (var enemy in rules.Pve.Enemies.Values)
            {
                string key = "ui.arena." + enemy.Id;
                Assert.IsTrue(Loc.Has(key)); Assert.AreEqual(enemy.Name, Loc.Get(key, Lang.Vi));
                Assert.AreNotEqual(Loc.Get(key, Lang.Vi), Loc.Get(key, Lang.En));
            }
            Assert.AreEqual("Sách rồng", Loc.Get("ui.codex.title", Lang.Vi));
        }
    }
}
