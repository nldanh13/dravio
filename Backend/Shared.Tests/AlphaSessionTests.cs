using System;
using System.Linq;
using WingsToLight.Core;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.Presenters;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class AlphaSessionTests
    {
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
