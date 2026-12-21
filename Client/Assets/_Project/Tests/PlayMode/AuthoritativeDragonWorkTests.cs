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
        public IEnumerator Canvas_courier_collects_one_full_farm_and_waits_for_a_verified_reward()
        {
            _transport.Current.Buildings.Single(b => b.Id == Farm).BufferAmount = 1440;
            yield return StartReady();
            var before = _ctx.GameState.Snapshot;
            var world = _host.GetComponentInChildren<IslandWorld>();
            yield return Tap("island.main.todo");
            yield return Tap("auth.jobs.courier:" + Farm);
            yield return Tap("auth.courier.send", twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.CollectBuilding, before);
            Assert.AreEqual(Farm, sent.TargetId);
            Assert.IsTrue(world.CourierOnSite);
            Assert.IsFalse(world.CourierReturning);
            Assert.IsNull(Find("auth.courier.cheer"));
            Assert.IsNull(world.transform.Find("Dragons/CourierTrail"));
            Assert.IsNull(Find("auth.courier.send"));
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            _view.HandleBack();
            yield return Settle();
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            var next = NewRead();
            next.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            next.Wallet.Single(w => w.Id == "food").Amount = 2440;
            var frame = Ready(next);
            frame.ActionReceipt = Receipt("building.collect", next);
            frame.Rewards = Reward(next, "building.collect", "food", 1440);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            yield return Idle();
            Assert.AreEqual(2440, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.IsFalse(world.CourierActive, "Reduced motion returns immediately");
            Assert.IsNull(Find("local.system.reward.dismiss"));
            StringAssert.Contains("+1,440", Node("auth.courier.trip").GetComponent<Dravio.UI.Kit.UiButton>().Label.text);
            Assert.AreEqual(1, _transport.Commands.Count);
            yield return Tap("island.main.todo");
            Assert.IsNotNull(Find("auth.jobs.empty"), "The delivery notice must not eat the next tap");
        }

        [UnityTest]
        public IEnumerator Canvas_courier_map_order_loads_only_after_commit_and_returns_the_same_dragon()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            Assert.IsTrue(_view.OpenSelection("dragon", Dragon));
            world.FocusPoint(world.CenterOf(Farm).Value);
            yield return Settle();
            Assert.IsNull(Find("auth.map.collect:" + Farm));
            DisplaySettings.ReducedMotion = false;
            yield return Tap("auth.map.courier:" + Farm, twice: true);
            Assert.IsTrue(world.CourierActive);
            Assert.IsNull(Find("auth.panel"));
            var basket = actor.transform.Find("Model/CourierBasket");
            Assert.IsNotNull(basket);
            Assert.IsNotNull(world.transform.Find("Dragons/CourierTrail"));
            float timeout = Time.realtimeSinceStartup + 20f;
            while (Find("auth.courier.cheer") == null && Time.realtimeSinceStartup < timeout) yield return null;
            yield return Tap("auth.courier.cheer", twice: true);
            Assert.IsFalse(world.CanCheerCourier);
            Assert.IsEmpty(_transport.Commands, "Cheering is not a collection command");
            while (_transport.Commands.Count == 0 && Time.realtimeSinceStartup < timeout) yield return null;
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.IsTrue(world.CourierOnSite);
            Assert.IsNull(basket.Find("Cargo_food"));
            var next = NewRead();
            next.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            next.Wallet.Single(w => w.Id == "food").Amount = 1203;
            var frame = Ready(next);
            frame.ActionReceipt = Receipt("building.collect", next);
            frame.Rewards = Reward(next, "building.collect", "food", 203);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            yield return Idle();
            Assert.IsTrue(world.CourierReturning);
            Assert.IsNotNull(basket.Find("Cargo_food"));
            StringAssert.Contains("+203", Node("auth.courier.trip").GetComponent<Dravio.UI.Kit.UiButton>().Label.text);
            timeout = Time.realtimeSinceStartup + 20f;
            while (Find("auth.courier.cheer") == null && Time.realtimeSinceStartup < timeout) yield return null;
            yield return Tap("auth.courier.cheer", twice: true);
            Assert.IsFalse(world.CanCheerCourier);
            while (world.CourierActive && Time.realtimeSinceStartup < timeout) yield return null;
            yield return Settle();
            Assert.IsFalse(world.CourierActive);
            Assert.IsNull(world.transform.Find("Dragons/CourierTrail"));
            Assert.AreEqual(actor.Home, actor.transform.localPosition);
            Assert.IsNull(actor.transform.Find("Model/CourierBasket"));
            Assert.IsNull(Find("local.system.reward.dismiss"));
            yield return Tap("auth.courier.next");
            Assert.IsNotNull(Find("auth.care.quantity"));
            Assert.AreEqual(1203, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_blocked_courier_offers_direct_collect_without_moving_dragon()
        {
            // Wall spans the playable grid, with nest and farm on opposite sides.
            var fixture = _transport.Current;
            fixture.Buildings = fixture.Buildings.Concat(Enumerable.Range(0, 16).Select(i =>
                new SliceSnapshot.BuildingRow { Id = "wall" + i, DefinitionId = "BLD_002", Level = 1,
                    X = 4, Y = 2 * i - 16 })).ToArray();
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();

            yield return Tap("island.main.todo");
            yield return Tap("auth.jobs.courier:" + Farm);
            Assert.IsNotNull(Find("auth.courier.direct_hint"));
            Assert.IsNull(Find("auth.courier.send"));
            Assert.IsNull(Find("auth.work.start"));
            Assert.IsEmpty(_transport.Commands);
            Assert.IsFalse(world.CourierActive);

            var retired = Node("auth.work.collect");
            var before = NewRead();
            before.Buildings.Single(b => b.Id == Farm).BufferAmount = 203;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(before)));
            DispatchClick(retired.gameObject, Center((RectTransform)retired.transform));
            yield return Settle();
            Assert.IsEmpty(_transport.Commands, "A retired fallback button cannot harvest");
            StringAssert.Contains(Loc.Get("ui.courier.direct_collect"),
                Node("auth.work.collect").GetComponent<Dravio.UI.Kit.UiButton>().Label.text);
            yield return Tap("auth.work.collect", twice: true);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.CollectBuilding, before);
            Assert.AreEqual(Farm, sent.TargetId);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(actor.Home, actor.transform.localPosition);
            Assert.IsFalse(world.CourierActive);

            var next = NewRead();
            next.Buildings.Single(b => b.Id == Farm).BufferAmount = 0;
            next.Wallet.Single(w => w.Id == "food").Amount = 1203;
            var frame = Ready(next);
            frame.ActionReceipt = Receipt("building.collect", next);
            frame.Rewards = Reward(next, "building.collect", "food", 203);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            CompleteCommand(frame);
            yield return Idle();
            Assert.IsNull(Find("auth.courier.direct_hint"));
            Assert.IsNull(Find("auth.work.collect"));
            Assert.AreEqual(1203, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.IsFalse(world.CourierActive);
        }

        [UnityTest]
        public IEnumerator Canvas_courier_recalls_and_stale_reads_never_harvest()
        {
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            DisplaySettings.ReducedMotion = false;
            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(_view.OpenSelection("dragon", Dragon));
                yield return Settle();
                yield return Tap("auth.work.open");
                yield return Tap("auth.work.site:" + Farm);
                yield return Tap("auth.courier.send");
                Assert.IsTrue(world.CourierActive);
                if (i == 0) yield return Tap("auth.courier.trip");
                else Assert.IsTrue(_ctx.GameState.Apply(Ready(NewRead())));
                yield return Settle();
                Assert.IsFalse(world.CourierActive);
                Assert.IsNull(Find("auth.courier.trip"));
                Assert.IsNull(world.transform.Find("Dragons/CourierTrail"));
                Assert.IsFalse(world.CheerCourier());
                Assert.IsEmpty(_transport.Commands);
            }
        }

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
            Assert.IsNull(Find("auth.courier.send"));
            StringAssert.Contains("25%", Node("auth.work.block").GetComponent<Text>().text);
            yield return Tap("auth.work.care");
            Assert.IsNotNull(Find("auth.care.review"));
            Assert.IsEmpty(_transport.Commands);
        }
    }
}
#endif
