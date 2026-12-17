#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        [UnityTest]
        public IEnumerator Canvas_work_preview_returns_home_and_never_assigns_or_spends()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            yield return Tap("island.main.dragons");
            yield return Tap("auth.select.dragon:" + Dragon);
            yield return Tap("auth.work.open");
            Assert.IsNotNull(Find("auth.work.site:" + Farm));
            yield return Tap("auth.work.map:" + Farm);
            var focus = world.Camera.Focus;
            float distance = world.Camera.Distance;
            var failures = new List<string>();
            foreach (var language in new[] { Lang.Vi, Lang.En })
            foreach (var scale in new[] { 2f, 1f })
            {
                Loc.SetLang(language);
                DisplaySettings.TextScale = scale;
                yield return Settle();
                StringAssert.Contains("+15%", Node("auth.work.potential").GetComponent<Text>().text);
                StringAssert.Contains("180", Node("auth.building.production.rate").GetComponent<Text>().text);
                Measure("work preview", failures);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return Tap("auth.work.start", twice: true);
            Assert.IsTrue(world.WorkPreviewOnSite, "Reduced motion places the actor directly at the destination");
            Assert.IsFalse(actor.Working, "Preview must not become a server job");
            Assert.AreNotEqual(actor.Home, actor.transform.localPosition);
            yield return Tap("auth.work.stop");
            Assert.IsFalse(world.WorkPreviewActive);
            Assert.AreEqual(actor.Home, actor.transform.localPosition);
            Assert.That((world.Camera.Focus - focus).magnitude, Is.LessThan(.01f));
            Assert.AreEqual(distance, world.Camera.Distance, .01f);
            DisplaySettings.ReducedMotion = false;
            yield return Tap("auth.work.start");
            Assert.IsTrue(world.WorkPreviewActive);
            _view.HandleBack();
            yield return Settle();
            Assert.IsFalse(world.WorkPreviewActive);
            Assert.IsNotNull(Find("auth.work.site:" + Farm));
            _view.HandleBack();
            yield return Settle();
            Assert.IsNotNull(Find("auth.care.review"));
            var current = _ctx.GameState.Snapshot;
            Assert.AreEqual(100000, current.ActiveDragons.Single().EnergyMilli);
            Assert.AreEqual("idle", current.ActiveDragons.Single().Activity);
            Assert.AreEqual(200, current.Buildings.Single(b => b.Id == Farm).BufferAmount);
            Assert.AreEqual(1000, Amount(current, "food"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_work_picker_cancels_on_new_read_and_collects_only_after_explicit_tap()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            yield return TapPlain("island.hud.avatar");
            yield return Tap("auth.select.building:" + Farm);
            yield return Tap("auth.work.open");
            yield return Tap("auth.work.dragon:" + Dragon);
            yield return Tap("auth.work.start");
            Assert.IsTrue(world.WorkPreviewActive);
            var retiredCollect = Node("auth.work.collect");
            var full = NewRead();
            full.Buildings.Single(b => b.Id == Farm).BufferAmount = 1440;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(full)));
            DispatchClick(retiredCollect.gameObject, Center((RectTransform)retiredCollect.transform));
            yield return Settle();
            Assert.IsFalse(world.WorkPreviewActive);
            Assert.IsNull(Find("auth.work.start"));
            Assert.AreEqual(Loc.Get("ui.work.block.Full"), Node("auth.work.block").GetComponent<Text>().text);
            Assert.IsEmpty(_transport.Commands);
            yield return Tap("auth.work.collect", twice: true);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.CollectBuilding, full);
            Assert.AreEqual(Farm, sent.TargetId);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));

            var read = NewRead();
            read.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            read.Wallet.Single(w => w.Id == "food").Amount = 2440;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("building.collect", read);
            frame.Rewards = Reward(read, "building.collect", "food", 1440);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            yield return Idle();
            yield return Tap("local.system.reward.dismiss");
            Assert.AreEqual(2440, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(100000, _ctx.GameState.Snapshot.ActiveDragons.Single().EnergyMilli);
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_hungry_dragon_can_open_care_without_starting_a_visit()
        {
            _transport.Current.ActiveDragons.Single().SatietyMilli = 24999;
            yield return StartReady();
            Assert.IsTrue(_view.OpenSelection("building", Farm));
            yield return Settle();
            yield return Tap("auth.work.open");
            yield return Tap("auth.work.dragon:" + Dragon);
            Assert.IsNull(Find("auth.work.start"));
            StringAssert.Contains("25%", Node("auth.work.block").GetComponent<Text>().text);
            yield return Tap("auth.work.care");
            Assert.IsNotNull(Find("auth.care.review"));
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
