#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dravio.Tests
{
    public sealed partial class AuthoritativeCanvasTests
    {
        const string SecondFarm = "server-second-farm";
        const string HarvestAll = "auth.jobs.collect_all";

        static void AddSecondFarm(SliceSnapshot read)
        {
            read.Buildings = read.Buildings.Append(new SliceSnapshot.BuildingRow
            {
                Id = SecondFarm, DefinitionId = "BLD_004", Level = 2, X = 0, Y = 6,
                BufferResource = "food", BufferAmount = 1780
            }).ToArray();
        }

        static LocalTransportFrame BulkReady(SliceSnapshot read)
        {
            var frame = Ready(read);
            frame.SupportsCollectAll = true;
            return frame;
        }

        [UnityTest]
        public IEnumerator Canvas_harvest_cards_sort_fullness_and_open_the_selected_producer()
        {
            AddSecondFarm(_transport.Current);
            _transport.Current.Jobs = new[] { new SliceSnapshot.JobRow
            {
                Id = "upgrade-farm", Kind = "build", TargetId = Farm, State = "started",
                HasEndAt = true, EndAtMilliseconds = InitialTime + 90000
            } };
            yield return StartReady();
            yield return Tap("island.main.todo");
            Assert.IsNull(Find(HarvestAll), "Older servers must retain only single-site harvests");
            const string first = "auth.jobs.production:" + Farm;
            const string second = "auth.jobs.production:" + SecondFarm;
            Assert.Less(Node(second).transform.GetSiblingIndex(), Node(first).transform.GetSiblingIndex());
            Assert.IsNotNull(Find(second + ".full"));
            Assert.IsNull(Find(first + ".full"));
            Assert.IsNotNull(Find(first + ".upgrading"));
            StringAssert.Contains("(0, 6)", Node(second + ".name").GetComponent<Text>().text);
            StringAssert.Contains("(6, 0)", Node(first + ".name").GetComponent<Text>().text);
            StringAssert.Contains("180", Node(first + ".rate").GetComponent<Text>().text);
            StringAssert.Contains("212", Node(second + ".rate").GetComponent<Text>().text);
            Assert.IsTrue(Node("auth.jobs.collect:" + Farm).GetComponent<UiButton>().Interactable);
            Assert.IsNotNull(Find("auth.select.job:upgrade-farm"));
            _transport.Current = NewRead();
            _transport.Current.Buildings.Single(b => b.Id == Farm).BufferAmount = 203;
            yield return Tap("auth.jobs.refresh");
            yield return Idle();
            Assert.AreEqual(LocalOperation.Refresh, _transport.Operations.Last());
            StringAssert.Contains("203", Node(first + ".amount").GetComponent<Text>().text);
            Assert.IsEmpty(_transport.Commands);

            var failures = new List<string>();
            foreach (var lang in new[] { Lang.Vi, Lang.En })
            {
                Loc.SetLang(lang);
                DisplaySettings.TextScale = lang == Lang.Vi ? 2f : 1f;
                yield return Settle();
                Measure("harvest cards", failures);
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
            yield return Tap("auth.jobs.view:" + SecondFarm);
            StringAssert.Contains("212", Node("auth.building.production.rate").GetComponent<Text>().text);
            Assert.IsNotNull(Find("auth.work.open"));
            Assert.IsEmpty(_transport.Commands);
        }

        [UnityTest]
        public IEnumerator Canvas_collect_all_submits_once_and_presents_verified_grants()
        {
            yield return StartReady();
            var before = NewRead();
            AddSecondFarm(before);
            Assert.IsTrue(_ctx.GameState.Apply(BulkReady(before)));
            yield return Settle();
            DisplaySettings.ReducedMotion = false;
            yield return Tap("island.main.todo");
            Assert.AreEqual(Loc.Get("ui.todo.harvest_all"), Node(HarvestAll).GetComponent<UiButton>().Label.text);
            yield return Tap(HarvestAll, twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            var sent = _transport.Commands.Single();
            AssertCommand(sent, LocalP1Action.CollectAll, before);
            Assert.AreEqual("building.collect_all", sent.Endpoint);
            Assert.IsTrue(string.IsNullOrEmpty(sent.TargetId));
            Assert.IsTrue(_ctx.Bus.LocalBusy);
            Assert.AreEqual(1000, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.AreEqual(1780, _ctx.GameState.Snapshot.Buildings.Single(b => b.Id == SecondFarm).BufferAmount);

            var read = NewRead();
            foreach (var row in read.Buildings.Where(b => b.BufferResource == "food")) row.BufferAmount = 0;
            // The wallet comes from the read, never from summing prior amounts or grant rows.
            read.Wallet.Single(w => w.Id == "food").Amount = 3091;
            var frame = BulkReady(read);
            frame.ActionReceipt = Receipt("building.collect_all", read);
            frame.Rewards = Reward(read, "building.collect_all", "food", 203);
            frame.Rewards.RequestId = frame.ActionReceipt.RequestId;
            frame.Rewards.Entries[0].BuildingId = Farm;
            frame.Rewards.Entries = frame.Rewards.Entries.Append(new RewardReceipt.Entry
            {
                Kind = "resource", Id = "food", Amount = 1780, BuildingId = SecondFarm
            }).ToArray();
            CompleteCommand(frame);
            yield return Idle();
            Assert.AreEqual(AuthoritativeSurface.Modal, _view.VisibleSurface);
            Assert.AreEqual("+1,983", Node("local.system.reward.grant:0").transform.Find("Amount").GetComponent<Text>().text);
            Assert.IsNull(Find("local.system.reward.grant:1"), "The modal combines farms yielding the same resource");
            StringAssert.Contains("2", Node("local.system.reward.sources").GetComponent<Text>().text);
            yield return Tap("local.system.reward.dismiss", twice: true);
            Assert.IsTrue(_ctx.GameState.Apply(frame));
            yield return Settle();
            Assert.AreEqual(AuthoritativeSurface.Island, _view.VisibleSurface);
            Assert.AreEqual(1, _transport.Commands.Count);
            Assert.AreEqual(3091, Amount(_ctx.GameState.Snapshot, "food"));
            Assert.IsNull(Find(HarvestAll));
            Assert.IsNull(Find("auth.jobs.collect:" + Farm));
            Assert.IsNull(Find("auth.jobs.collect:" + SecondFarm));
            Assert.IsNotNull(Find("auth.jobs.empty"));
        }

        [UnityTest]
        public IEnumerator Canvas_collect_all_rejects_stale_and_withdrawn_capabilities()
        {
            yield return StartReady();
            yield return Tap("island.main.todo");
            Assert.IsNull(Find(HarvestAll));
            Assert.IsTrue(_ctx.GameState.Apply(BulkReady(_ctx.GameState.Snapshot)));
            yield return Settle();
            var stale = Node(HarvestAll).GetComponent<UiButton>();
            var read = NewRead();
            Assert.IsTrue(_ctx.GameState.Apply(BulkReady(read)));
            stale.SimulateClick();
            Assert.IsEmpty(_transport.Commands, "An old revision must not harvest the new read");
            yield return Settle();
            var revoked = Node(HarvestAll).GetComponent<UiButton>();
            Assert.IsTrue(_ctx.GameState.Apply(Ready(read)));
            revoked.SimulateClick();
            Assert.IsEmpty(_transport.Commands, "The capability changed before the Canvas was rebuilt");
            yield return Settle();
            Assert.IsNull(Find(HarvestAll));
            yield return Tap("auth.jobs.collect:" + Farm, twice: true);
            Assert.AreEqual(1, _transport.Commands.Count);
            AssertCommand(_transport.Commands[0], LocalP1Action.CollectBuilding, read);
            Assert.AreEqual(Farm, _transport.Commands[0].TargetId);
            CompleteCommand(Ready(NewRead()));
            yield return Idle();
        }
    }
}
#endif
