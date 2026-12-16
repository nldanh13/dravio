using System;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalHarvestPresentationTests
    {
        SliceSnapshot _shown, _current;
        LocalP1Command _sent;
        LocalActionReceipt _action;
        RewardReceipt _reward;

        [SetUp]
        public void SetUp()
        {
            _shown = BattleTestData.Snapshot(10, 3);
            _current = BattleTestData.Snapshot(11, 3);
            foreach (var read in new[] { _shown, _current })
                read.Buildings = new[] {
                    new SliceSnapshot.BuildingRow { Id = "farm", DefinitionId = "BLD_004", Level = 1, BufferResource = "food" }
                };
            _shown.Buildings[0].BufferAmount = 17;
            _current.Wallet[1].Amount = 800;
            _sent = LocalP1Command.At(_shown, LocalP1Action.CollectBuilding, "farm");
            _action = new LocalActionReceipt { Uid = _current.Uid, RequestId = Guid.NewGuid().ToString("D"),
                Epoch = _current.Epoch, ConfigVersion = 1, Revision = 11, Endpoint = "building.collect", Committed = true };
            _reward = new RewardReceipt { Endpoint = _action.Endpoint, RequestId = _action.RequestId, Revision = 11,
                Entries = new[] { new RewardReceipt.Entry { BuildingId = "farm", Kind = "resource", Id = "food", Amount = 19 } } };
        }

        bool Matches() => LocalHarvestPresentation.Matches(_sent, _shown, _current, _action, _reward);

        [TestCase("BLD_004", "food")]
        [TestCase("BLD_005", "wood")]
        [TestCase("BLD_006", "stone")]
        [TestCase("BLD_007", "gold")]
        public void Only_the_grant_supplies_the_flying_amount(string definition, string resource)
        {
            _shown.Buildings[0].DefinitionId = _current.Buildings[0].DefinitionId = definition;
            _shown.Buildings[0].BufferResource = _current.Buildings[0].BufferResource = _reward.Entries[0].Id = resource;
            Assert.IsTrue(Matches());
            Assert.AreEqual(19, _reward.Entries[0].Amount);
            Assert.AreEqual(17, _shown.Buildings[0].BufferAmount);
            Assert.AreEqual(800, _current.Wallet[1].Amount);
        }

        [Test]
        public void Old_session_reconciliation_and_later_reads_do_not_replay_a_flight()
        {
            _action.Epoch--;
            Assert.IsTrue(_action.Matches(_current), "Still valid for the normal receipt dialog");
            Assert.IsFalse(Matches());
            _action.Epoch++;
            _current.Revision++;
            Assert.IsFalse(Matches());
            _current.Revision--;
            _sent.AsOfMilliseconds--;
            Assert.IsFalse(Matches());
        }

        [Test]
        public void A_different_producer_or_receipt_keeps_the_normal_dialog()
        {
            var entry = _reward.Entries[0];
            entry.BuildingId = "other";
            Assert.IsFalse(Matches());
            entry.BuildingId = "farm";
            entry.Id = "wood";
            Assert.IsFalse(Matches());
            entry.Id = "food";
            _reward.RequestId = Guid.NewGuid().ToString("D");
            Assert.IsFalse(Matches());
            _reward.RequestId = _action.RequestId;
            _action.Endpoint = _reward.Endpoint = "quest.claim";
            Assert.IsFalse(Matches());
        }

        [Test]
        public void Hidden_buildings_or_incoherent_reads_have_no_anchor()
        {
            _current.ServerReady = false;
            Assert.IsFalse(Matches());
            _current.ServerReady = true;
            _current.Buildings[0].X++;
            Assert.IsFalse(Matches());
            _current.Buildings = Array.Empty<SliceSnapshot.BuildingRow>();
            Assert.IsFalse(Matches());
        }

        [Test]
        public void Rejects_uncommitted_tutorial_empty_and_multi_entry_rewards()
        {
            _action.Committed = false;
            _action.ErrorCode = "NOT_PRODUCER";
            Assert.IsFalse(Matches());
            _action.Committed = true;
            _action.ErrorCode = null;
            _current.CompletedSteps = new string[9];
            Assert.IsFalse(Matches());
            _current.CompletedSteps = _shown.CompletedSteps;
            var entry = _reward.Entries[0];
            entry.Amount = 0;
            Assert.IsFalse(Matches());
            entry.Amount = 1;
            _reward.Entries = new[] { entry, entry };
            Assert.IsFalse(Matches());
        }
    }
}
