using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class BuildingCancelTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Running_job_offers_cancel_with_half_refund()
        {
            var s = FakeIsland.Create(Now);
            var panel = BuildingPresenter.Panel(s, "B_HQ", Now, Lang.Vi, R.Buildings);
            Assert.IsNotNull(panel.Cancel);
            Assert.AreEqual("JOB_1", panel.Cancel.TargetId);

            var vm = BuildingPresenter.CancelConfirm(s, "JOB_1", Lang.Vi, R.Buildings);
            Assert.AreEqual("Hủy nâng cấp Nhà chính?", vm.TitleText);
            Assert.AreEqual("Không thể hoàn tác", vm.WarningText);
            Assert.AreEqual("Hủy nâng cấp", vm.Confirm.LabelText);
            var cost = BuildingPresenter.JobCost(s, s.Jobs.Find(j => j.Id == "JOB_1"), R.Buildings);
            Assert.Greater(cost.Count, 0);
            Assert.AreEqual(cost[0].amount / 2, vm.Refund[0].Need, "hoàn 50% làm tròn xuống");
        }

        [Test]
        public void Cancel_receipt_refunds_and_frees_builder()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, R, () => Now);
            var vm = BuildingPresenter.CancelConfirm(s, "JOB_1", Lang.Vi, R.Buildings);
            string res = vm.Refund[0].ResourceId;
            long before = s.Balance(res);
            var r = server.Resolve("x1", vm.Confirm.Endpoint, null, vm.Confirm.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(before, s.Balance(res), "chưa áp biên nhận");
            FakeServer.Apply(s, r);
            Assert.AreEqual(before + vm.Refund[0].Need, s.Balance(res));
            Assert.IsNull(s.Jobs.Find(j => j.Id == "JOB_1"));
            Assert.AreEqual("NOT_OWNED", server.Resolve("x2", vm.Confirm.Endpoint, null, vm.Confirm.Payload).ErrorCode);
        }

        [Test]
        public void Finished_job_cannot_be_cancelled()
        {
            var s = FakeIsland.Create(Now);
            var j = s.Jobs.Find(x => x.Id == "JOB_1");
            var server = new FakeServer(s, R, () => j.EndAt);
            Assert.AreEqual("JOB_FINISHED", server.Resolve("f1", BuildingPresenter.CancelEndpoint, null, "job_id=JOB_1&preview_id=local").ErrorCode);
            Assert.IsNull(BuildingPresenter.Panel(s, "B_HQ", j.EndAt, Lang.Vi, R.Buildings).Cancel);
        }
    }
}
