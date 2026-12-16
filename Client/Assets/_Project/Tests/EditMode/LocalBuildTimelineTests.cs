using System;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    public sealed class LocalBuildTimelineTests
    {
        LocalBuildTimeline _timeline;
        SliceSnapshot _read;
        LocalActionReceipt _receipt;
        SliceSnapshot.JobRow _job;

        [SetUp]
        public void Prepare()
        {
            _read = BattleTestData.Snapshot(12, 3);
            _read.Buildings = Array.Empty<SliceSnapshot.BuildingRow>();
            _job = new SliceSnapshot.JobRow { Id = "job", TargetId = "site", State = "started", Kind = "build",
                HasEndAt = true, EndAtMilliseconds = 61000 };
            _read.Jobs = new[] { _job };
            _receipt = new LocalActionReceipt { RequestId = Guid.NewGuid().ToString("D"), Uid = _read.Uid,
                Epoch = _read.Epoch, Revision = _read.Revision, ConfigVersion = _read.ConfigVersion,
                Endpoint = "building.create", Committed = true,
                Build = new LocalBuildConfirmation { BuildingId = "site", JobId = "job", CreatedDefinition = "BLD_005",
                    ConfirmedAt = 1000, DueAt = 61000 } };
            _timeline = new LocalBuildTimeline();
        }

        [Test]
        public void Receipt_interval_tracks_the_same_server_job_without_creating_a_structure()
        {
            Assert.IsFalse(_timeline.Observe(_read, null));
            Assert.AreEqual("Công trình mới", _timeline.Target(_read, _job, Lang.Vi));
            Assert.IsFalse(_timeline.TryFill(_job, 31000, out _));
            Assert.IsTrue(_timeline.Observe(_read, _receipt));
            Assert.AreEqual("Xưởng gỗ", _timeline.Target(_read, _job, Lang.Vi));
            Assert.IsFalse(_timeline.Observe(_read, _receipt));
            _receipt.Build.ConfirmedAt = 8300;
            _read.Revision++;
            _timeline.Observe(_read, null);
            Assert.IsFalse(_timeline.TryFill(_job, null, out _));
            Assert.IsFalse(_timeline.TryFill(_job, 999, out _));
            Assert.IsTrue(_timeline.TryFill(_job, 31000, out var halfway));
            Assert.AreEqual(.5f, halfway);
            Assert.IsFalse(_timeline.TryFill(_job, 61000, out _));
            Assert.AreEqual("started", _job.State);
            Assert.IsEmpty(_read.Buildings);
        }

        [Test]
        public void Upgrade_window_does_not_survive_removal_or_rebinding()
        {
            _receipt.Endpoint = "building.upgrade";
            _receipt.Build.CreatedDefinition = null;
            _read.Buildings = new[] { new SliceSnapshot.BuildingRow { Id = "site", DefinitionId = "BLD_004", Level = 1 } };
            Assert.IsTrue(_timeline.Observe(_read, _receipt));
            Assert.AreEqual("Nông trại", _timeline.Target(_read, _job, Lang.Vi));
            Assert.IsTrue(_timeline.TryFill(_job, 54000, out _));
            _read.Jobs = Array.Empty<SliceSnapshot.JobRow>();
            _timeline.Observe(_read, null);
            Assert.IsFalse(_timeline.TryFill(_job, 54000, out _));
            _read.Jobs = new[] { _job };
            Assert.IsTrue(_timeline.Observe(_read, _receipt));
            _read.Epoch++;
            Assert.IsFalse(_timeline.Observe(_read, _receipt));
            Assert.IsFalse(_timeline.TryFill(_job, 54000, out _));
        }

        [TestCase("deadline")]
        [TestCase("job")]
        [TestCase("target")]
        [TestCase("config")]
        [TestCase("rejected")]
        [TestCase("missing")]
        [TestCase("epoch")]
        [TestCase("queued")]
        [TestCase("clock")]
        public void No_meter_without_corresponding_evidence(string problem)
        {
            switch (problem)
            {
                case "deadline": _job.EndAtMilliseconds--; break;
                case "job": _job.Id = "other"; break;
                case "target": _job.TargetId = "other"; break;
                case "config": _read.ConfigVersion++; break;
                case "rejected": _receipt.Committed = false; _receipt.ErrorCode = "NO_BUILDER"; break;
                case "missing": _receipt.Build = null; break;
                case "epoch": _read.Epoch++; break;
                case "queued": _job.State = "queued"; break;
                case "clock": _receipt.Build.ConfirmedAt = _job.EndAtMilliseconds; break;
            }
            Assert.IsFalse(_timeline.Observe(_read, _receipt));
            Assert.IsFalse(_timeline.TryFill(_job, 53000, out _));
        }
    }
}
