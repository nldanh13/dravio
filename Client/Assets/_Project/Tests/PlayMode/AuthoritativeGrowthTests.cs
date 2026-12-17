#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.UI.Kit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        void GrowthTeam(int others)
        {
            _transport.BattleServed = true;
            var read = _transport.Current;
            read.ActiveDragons.Single().Age = "juvenile";
            read.ActiveDragons = read.ActiveDragons.Concat(Enumerable.Range(1, others).Select(i =>
                new SliceSnapshot.DragonRow
                {
                    Id = "grown-" + i, SpeciesId = "DRG_002", Age = "juvenile", Activity = "idle",
                    Level = i, SatietyMilli = 90000, EnergyMilli = 100000, HealthMilli = 40000,
                    EquippedSkillIds = Array.Empty<string>()
                })).ToArray();
            read.OwnedCount += others;
        }

        [UnityTest]
        public IEnumerator Canvas_growth_refreshes_a_baby_before_preparing_its_first_fight()
        {
            _transport.BattleServed = true;
            yield return StartReady();
            Assert.IsTrue(_view.OpenSelection("dragon", Dragon));
            yield return Settle();
            Assert.IsFalse(Node("auth.growth.party").GetComponent<UiButton>().Interactable);
            Assert.IsNull(Find("growth.next"), "Only Demo has a skip control");
            var next = NewRead();
            next.ActiveDragons.Single().Age = "juvenile";
            _transport.Current = next;
            yield return Tap("auth.growth.refresh");
            yield return Idle();
            Assert.AreEqual(1, _transport.Operations.Count(op => op == LocalOperation.Refresh));
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.growth.party", twice: true);
            Assert.IsFalse(_view.SceneInputEnabled);
            Assert.IsEmpty(_transport.Fights);
            yield return Tap("auth.pve.fight", twice: true);
            Assert.AreEqual(Dragon, _transport.Fights.Single().Team.Single().DragonId);
        }

        [UnityTest]
        public IEnumerator Canvas_growth_keeps_existing_positions_and_only_adds_the_selected_dragon()
        {
            GrowthTeam(2);
            yield return StartReady();
            yield return Tap("island.main.pve");
            yield return Tap("auth.pve.dragon:" + Dragon);
            yield return Tap("auth.pve.slot:3");
            yield return Tap("auth.pve.priority:strongest");
            yield return Tap("auth.pve.exit");
            for (int visit = 0; visit < 2; visit++)
            {
                Assert.IsTrue(_view.OpenSelection("dragon", "grown-2"));
                yield return Settle();
                yield return Tap("auth.growth.party");
                Assert.IsEmpty(_transport.Fights);
                if (visit == 0) yield return Tap("auth.pve.exit");
            }
            yield return Tap("auth.pve.fight");
            var team = _transport.Fights.Single().Team;
            Assert.AreEqual(2, team.Length);
            Assert.AreEqual("grown-2", team.Single(m => m.Position == 0).DragonId);
            Assert.AreEqual(Dragon, team.Single(m => m.Position == 3).DragonId);
            Assert.AreEqual("strongest", team.Single(m => m.Position == 3).TargetPriority);
        }

        [UnityTest]
        public IEnumerator Canvas_growth_rejects_stale_profile_taps_and_requires_a_slot_when_full()
        {
            GrowthTeam(5);
            yield return StartReady();
            Assert.IsTrue(_view.OpenSelection("dragon", "grown-5"));
            yield return Settle();
            var stale = Node("auth.growth.party");
            var next = NewRead();
            next.ActiveDragons.Last().HealthMilli = 39999;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            DispatchClick(stale.gameObject, Center((RectTransform)stale.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.pve.fight"));
            Assert.IsFalse(Node("auth.growth.party").GetComponent<UiButton>().Interactable);
            next = NewRead();
            next.ActiveDragons.Last().HealthMilli = 40000;
            _transport.Current = next;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            _view.HandleBack();
            yield return Settle();
            yield return Tap("island.main.pve");
            yield return Tap("auth.pve.dragon:" + Dragon);
            for (int i = 1; i <= 4; i++) yield return Tap("auth.pve.dragon:grown-" + i);
            yield return Tap("auth.pve.exit");
            Assert.IsTrue(_view.OpenSelection("dragon", "grown-5"));
            yield return Settle();
            yield return Tap("auth.growth.party");
            Assert.IsFalse(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.pve.replace:2", twice: true);
            Assert.IsEmpty(_transport.Fights);
            yield return Tap("auth.pve.fight");
            CollectionAssert.AreEqual(new[] { Dragon, "grown-1", "grown-5", "grown-3", "grown-4" },
                _transport.Fights.Single().Team.OrderBy(m => m.Position).Select(m => m.DragonId));
        }
    }
}
#endif
