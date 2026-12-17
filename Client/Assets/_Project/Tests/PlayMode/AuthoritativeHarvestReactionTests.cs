#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Dravio.Core.Network;
using Dravio.UI.Theme;
using Dravio.UI.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        IEnumerator StartNearbyHarvest()
        {
            var farm = _transport.Current.Buildings.Single(b => b.Id == Farm);
            farm.X = 0;
            farm.Y = -6;
            yield return StartReady();
            var world = _host.GetComponentInChildren<IslandWorld>();
            world.Camera.MoveTo(world.CenterOf(Farm).Value, IslandCamera.MidDistance, instant: true);
            DisplaySettings.ReducedMotion = false;
            yield return Settle();
            yield return Tap("auth.map.collect:" + Farm, twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        LocalTransportFrame HarvestFrame(int satiety)
        {
            var read = NewRead();
            var farm = read.Buildings.Single(b => b.Id == Farm);
            long amount = farm.BufferAmount;
            farm.BufferAmount = 0;
            read.Wallet.Single(w => w.Id == "food").Amount += amount;
            read.ActiveDragons.Single().SatietyMilli = satiety;
            var frame = Ready(read);
            frame.ActionReceipt = Receipt("building.collect", read);
            frame.Rewards = Reward(read, "building.collect", "food", amount);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            return frame;
        }

        [UnityTest]
        public IEnumerator Canvas_nearby_dragon_celebrates_verified_harvest_once()
        {
            yield return StartNearbyHarvest();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            Assert.IsFalse(actor.Happy, "Submitting the tap is insufficient");
            var frame = HarvestFrame(100000);
            CompleteCommand(frame);
            for (int i = 0; i < 120 && !actor.Happy; i++) yield return null;
            Assert.IsTrue(actor.Happy);
            Assert.IsFalse(actor.Eating);
            Assert.IsFalse(actor.Moving);
            var position = actor.transform.localPosition;
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(position, actor.transform.localPosition);
            var towards = world.CenterOf(Farm).Value - position;
            Assert.Less(Vector3.Angle(towards, actor.transform.localRotation * Vector3.forward), 1f);
            Assert.IsEmpty(world.GetComponentsInChildren<Hearts>());
            Assert.AreEqual(1200, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(100000, _ctx.GameState.Snapshot.ActiveDragons.Single().SatietyMilli);
            DisplaySettings.ReducedMotion = true;
            yield return Settle();
            Assert.IsFalse(actor.Happy);
            DisplaySettings.ReducedMotion = false;
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            Assert.IsFalse(actor.Happy, "A repeated receipt must not replay the turn");
            Assert.AreEqual(1, _transport.Commands.Count);
        }

        [UnityTest]
        public IEnumerator Canvas_harvest_respects_new_dragon_needs_and_feed_animation()
        {
            yield return StartNearbyHarvest();
            var world = _host.GetComponentInChildren<IslandWorld>();
            var actor = world.GetComponentsInChildren<WorldDragon>().Single();
            CompleteCommand(HarvestFrame(24000));
            yield return Idle();
            Assert.IsFalse(actor.Happy, "Use the new hungry state, not the healthy actor from the previous frame");
            Assert.IsFalse(actor.Eating);
            Assert.AreEqual(1200, Amount(_ctx.GameState.Snapshot, "food"));

            var next = NewRead();
            next.ActiveDragons.Single().SatietyMilli = 100000;
            next.Buildings.Single(b => b.Id == Farm).BufferAmount = 5;
            Assert.IsTrue(_ctx.GameState.Apply(Ready(next)));
            yield return Settle();
            yield return Tap("auth.map.collect:" + Farm);
            actor.Fed(IslandWorld.Fed_HappySeconds);
            Assert.IsTrue(actor.Eating);
            var facing = actor.transform.localRotation;
            CompleteCommand(HarvestFrame(100000));
            yield return Idle();
            Assert.Less(Quaternion.Angle(facing, actor.transform.localRotation), 1f);
            Assert.IsTrue(actor.Eating || actor.Happy);
            Assert.AreEqual(1205, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(2, _transport.Commands.Count);
        }
    }
}
#endif
