using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class LeaderCreateTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Validate_names()
        {
            Assert.IsNull(LeaderCreatePresenter.Validate("Thuận Phát 9"));
            Assert.IsNull(LeaderCreatePresenter.Validate("Lề An"), "tổ hợp dấu chuẩn hóa NFC");
            Assert.AreEqual("length", LeaderCreatePresenter.Validate("Ab"));
            Assert.AreEqual("length", LeaderCreatePresenter.Validate("Abcdefghijklmnopq"));
            Assert.AreEqual("NAME_REJECTED", LeaderCreatePresenter.Validate("An  Bình"));
            Assert.AreEqual("NAME_REJECTED", LeaderCreatePresenter.Validate(" An Bình"));
            Assert.AreEqual("NAME_REJECTED", LeaderCreatePresenter.Validate("An&name=x"));
        }

        [Test]
        public void Confirm_locked_until_model_and_valid_name()
        {
            var s = FakeIsland.Create(Now);
            var vm = LeaderCreatePresenter.View(s, null, "", null, Lang.Vi);
            Assert.AreEqual("Tạo thủ lĩnh", vm.TitleText);
            Assert.AreEqual("leader.model_a", vm.Models[0].UxId);
            Assert.IsFalse(vm.Confirm.Enabled);
            Assert.AreEqual("Chọn một mẫu thủ lĩnh", vm.Confirm.DisabledReasonText);
            Assert.IsNull(vm.ErrorText, "ô trống chưa báo lỗi");

            vm = LeaderCreatePresenter.View(s, "f", "Ab", null, Lang.Vi);
            Assert.IsTrue(vm.Models[1].Selected);
            Assert.AreEqual("Tên cần 3–16 ký tự", vm.ErrorText);
            Assert.IsFalse(vm.Confirm.Enabled);

            vm = LeaderCreatePresenter.View(s, "f", "Bảo Ngọc", null, Lang.Vi);
            Assert.IsTrue(vm.Confirm.Enabled);
            Assert.AreEqual("template=f&name=Bảo Ngọc", vm.Confirm.Payload);
            Assert.AreEqual("leader.create", vm.Confirm.Endpoint);

            vm = LeaderCreatePresenter.View(s, "f", "Bảo Ngọc", "NAME_REJECTED", Lang.En);
            Assert.AreEqual("This name does not meet the naming rules.", vm.ErrorText);
            Assert.IsFalse(vm.Confirm.Enabled);
        }

        [Test]
        public void Receipt_sets_leader_name_and_model()
        {
            var s = FakeIsland.Create(Now);
            s.Account.LeaderName = null;
            var server = new FakeServer(s, R, () => Now);
            var bad = server.Resolve("l0", LeaderCreatePresenter.Endpoint, null, "template=m&name=A");
            Assert.IsFalse(bad.Accepted);
            Assert.AreEqual("NAME_REJECTED", bad.ErrorCode);

            var r = server.Resolve("l1", LeaderCreatePresenter.Endpoint, null, "template=f&name=Bảo Ngọc");
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.IsNull(s.Account.LeaderName, "chưa áp biên nhận");
            FakeServer.Apply(s, r);
            Assert.AreEqual("Bảo Ngọc", s.Account.LeaderName);
            Assert.AreEqual("f", s.Account.LeaderModel);
        }
    }
}
