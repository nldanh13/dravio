#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.UI.Kit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        const string PairMoss = "roster-moss";

        void PairIsland(bool withMoss = false)
        {
            var read = _transport.Current;
            read.ActiveDragons.Single().Age = "juvenile";
            read.Eggs = Array.Empty<SliceSnapshot.EggRow>();
            read.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            if (!withMoss) return;
            read.ActiveDragons = read.ActiveDragons.Append(new SliceSnapshot.DragonRow {
                Id = PairMoss, SpeciesId = "DRG_002", Age = "baby", Activity = "idle", Level = 1,
                HealthMilli = 100000, EnergyMilli = 100000, SatietyMilli = 30000, EquippedSkillIds = Array.Empty<string>()
            }).ToArray();
            read.OwnedCount++;
        }

        IEnumerator OpenPairRoster()
        {
            yield return StartReady();
            yield return Tap("island.main.dragons");
            yield return Tap("auth.pair.open.dragons");
            Assert.IsFalse(_view.SceneInputEnabled);
            Assert.IsNull(Find("auth.pair.care:" + Dragon), "Opening the list does not choose a parent");
            Assert.IsEmpty(_transport.Commands);
            Assert.IsEmpty(_transport.Fights);
        }

        [UnityTest]
        public IEnumerator Canvas_pair_selects_and_suggests_without_writes_then_returns_to_care()
        {
            PairIsland(withMoss: true);
            yield return OpenPairRoster();
            Assert.IsFalse(_view.OpenSelection("dragon", Dragon));
            yield return Tap("auth.pair.pick:" + Dragon);
            Assert.IsNull(Find("auth.pair.outcomes"));
            yield return Tap("auth.pair.pick:" + PairMoss);
            StringAssert.Contains("50", Node("auth.pair.outcomes").GetComponent<Text>().text);
            yield return Tap("auth.pair.pick:" + Dragon);
            Assert.IsNull(Find("auth.pair.outcomes"));
            Assert.IsNotNull(Find("auth.pair.care:" + PairMoss));
            yield return Tap("auth.pair.clear");
            Assert.IsNull(Find("auth.pair.care:" + PairMoss));
            yield return Tap("auth.pair.suggest");
            Assert.IsNotNull(Find("auth.pair.outcomes"), "A young pair may still compare species");
            yield return Tap("auth.pair.sources");
            yield return Tap("auth.pair.roster");
            yield return Tap("auth.pair.care:" + PairMoss);
            Assert.IsNull(Find("auth.pair.back"));
            Assert.IsNotNull(Find("auth.care.review"));
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
            Assert.IsEmpty(_transport.Fights);
            yield return Tap("auth.pair.open.dragon");
            Assert.IsNotNull(Find("auth.pair.care:" + PairMoss), "The selected profile seeds the first parent");
            Assert.IsNull(Find("auth.pair.care:" + Dragon));
            yield return Tap("auth.pair.back");
            Assert.IsNull(Find("auth.pair.pick:" + PairMoss));
            Assert.IsEmpty(_transport.Commands);
            Assert.AreEqual(2, _ctx.GameState.Snapshot.OwnedCount);
            Assert.IsEmpty(_ctx.GameState.Snapshot.Eggs);
        }

        [UnityTest]
        public IEnumerator Canvas_pair_drops_retired_targets_on_refresh_and_back()
        {
            PairIsland(withMoss: true);
            yield return OpenPairRoster();
            yield return Tap("auth.pair.suggest");
            var care = Node("auth.pair.care:" + PairMoss);
            var next = NewRead();
            next.ActiveDragons = next.ActiveDragons.Where(d => d.Id != PairMoss).ToArray();
            next.PreservedCount++;
            _transport.Current = next;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            DispatchClick(care.gameObject, Center((RectTransform)care.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.care.review"));
            Assert.IsNull(Find("auth.pair.outcomes"));
            Assert.IsNull(Find("auth.pair.pick:" + PairMoss));
            var survivor = Node("auth.pair.care:" + Dragon);
            _view.HandleBack();
            DispatchClick(survivor.gameObject, Center((RectTransform)survivor.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.care.review"));
            Assert.IsNull(Find("auth.pair.back"));
            Assert.IsNotNull(Find("island.main.dragons"));
            Assert.IsEmpty(_transport.Commands);
            Assert.IsEmpty(_transport.Fights);
        }

        [UnityTest]
        public IEnumerator Canvas_pair_source_opens_the_verified_first_stage_and_fights_once()
        {
            PairIsland();
            _transport.Current.HqLevel = 1;
            _transport.Current.Buildings.Single(b => b.DefinitionId == "BLD_001").Level = 1;
            _transport.BattleServed = true;
            yield return OpenPairRoster();
            yield return Tap("auth.pair.pick:" + Dragon);
            yield return Tap("auth.pair.sources");
            StringAssert.DoesNotContain("Moss", Node("auth.pair.stage:PVE_001").GetComponent<UiButton>().Label.text);
            Assert.IsFalse(Node("auth.pair.stage:PVE_003").GetComponent<UiButton>().Interactable, "Requires HQ 2");
            Assert.IsNull(Find("auth.pair.stage:PVE_005"), "The local bridge only serves the first four stages");
            yield return Tap("auth.pair.stage:PVE_001");
            Assert.IsNull(Find("auth.pair.back"));
            Assert.IsFalse(Node("auth.pve.fight").GetComponent<UiButton>().Interactable);
            yield return Tap("auth.pve.dragon:" + Dragon);
            Assert.IsEmpty(_transport.Fights, "Following a collection hint must never submit a team");
            yield return Tap("auth.pve.fight", twice: true);
            var fight = _transport.Fights.Single();
            Assert.AreEqual("PVE_001", fight.StageId);
            Assert.AreEqual(Dragon, fight.Team.Single().DragonId);
            Assert.IsEmpty(_ctx.GameState.Snapshot.Eggs);
            WinBattle(egg: MossEgg());
            yield return Idle();
            Assert.IsNotNull(Find("auth.pve.result"));
            Assert.AreEqual(RewardEgg, _ctx.GameState.Snapshot.Eggs.Single().Id);
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_pair_stored_egg_uses_its_own_hatch_preview()
        {
            PairIsland();
            _transport.SupportsHatch = true;
            _transport.Current.Eggs = new[] { new SliceSnapshot.EggRow { Id = "fern", SpeciesId = "DRG_003" }, MossEgg() };
            yield return OpenPairRoster();
            yield return Tap("auth.pair.sources");
            var oldEgg = Node("auth.pair.egg:fern");
            var next = NewRead();
            next.Eggs = new[] { new SliceSnapshot.EggRow { Id = "replacement", SpeciesId = "DRG_003" }, MossEgg() };
            _transport.Current = next;
            Assert.IsTrue(_ctx.GameState.Apply(NestRead(next)));
            DispatchClick(oldEgg.gameObject, Center((RectTransform)oldEgg.transform));
            yield return Settle();
            Assert.IsNull(Find("auth.pair.egg:fern"));
            Assert.IsNotNull(Find("auth.pair.egg:replacement"));
            Assert.IsEmpty(_transport.Commands, "A retired egg must not open a preview for its replacement");
            yield return Tap("auth.pair.egg:" + RewardEgg, twice: true);
            var request = _transport.Commands.Single();
            Assert.AreEqual(LocalP1Action.HatchPreview, request.Action);
            Assert.AreEqual(RewardEgg, request.TargetId, "Use the chosen egg, not the first one in storage");
            OfferEgg();
            yield return Idle();
            Assert.IsNull(Find("auth.pair.back"));
            StringAssert.Contains("Moss", Node("auth.hatch.selected").GetComponent<Text>().text);
            Assert.IsNotNull(Find("auth.hatch.start"));
            Assert.AreEqual(2, _ctx.GameState.Snapshot.Eggs.Length);
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_pair_quest_opens_the_lifetime_card_without_claiming()
        {
            PairIsland();
            var reward = PartialQuest("QST_001", 2);
            reward.Claimable = true;
            _transport.Current.Quests = new[] { reward };
            yield return OpenPairRoster();
            yield return Tap("auth.pair.sources");
            yield return Tap("auth.pair.quest:QST_001");
            Assert.IsNull(Find("auth.pair.back"));
            Assert.IsNotNull(Find("auth.quest.claim:QST_001:lifetime"));
            Assert.IsNull(Find("auth.confirmation"));
            Assert.IsEmpty(_transport.Commands);
            Assert.IsFalse(_ctx.GameState.Snapshot.Quests.Single().Claimed);
            Assert.IsEmpty(_ctx.GameState.Snapshot.Eggs);
        }
    }
}
#endif
