using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class BagTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Catalog_has_p1_items_only()
        {
            Assert.AreEqual(73, R.Items.All.Count);
            Assert.AreEqual(300, R.Items.Get("ITM_003").Seconds);
            Assert.IsNull(R.Items.Get("ITM_020"), "mỹ phẩm P2 không vào túi");
        }

        [Test]
        public void Grid_groups_scrolls_and_marks_new()
        {
            var s = FakeIsland.Create(Now);
            var vm = BagPresenter.Screen(s, "all", null, "type", null, Now, Lang.Vi, R);
            var group = vm.Cells.Single(c => c.IsGroup);
            Assert.AreEqual("3 loại", group.QtyText);
            Assert.IsTrue(group.New);
            Assert.IsFalse(vm.Cells.Any(c => !c.IsGroup && c.Category == "skill_scroll"), "cuộn chỉ hiện trong nhóm");
            Assert.AreEqual("ITM_002", vm.Cells[0].ItemId, "sắp theo loại: tăng tốc trước");
            Assert.AreEqual("×1.500", vm.Cells.Single(c => c.ItemId == "ITM_088").QtyText, "H08 kiểu Quantity: rút gọn từ 10.000");
            Assert.IsTrue(BagPresenter.HasNew(s, R.Items));

            var inGroup = BagPresenter.Screen(s, "skill", BagPresenter.ScrollGroup, "type", null, Now, Lang.Vi, R);
            Assert.AreEqual(3, inGroup.Cells.Count);
            var byQty = BagPresenter.Screen(s, "all", null, "qty", null, Now, Lang.Vi, R);
            Assert.AreEqual("ITM_088", byQty.Cells[0].ItemId);
        }

        [Test]
        public void Detail_actions_follow_use_action()
        {
            var s = FakeIsland.Create(Now);
            var speed = BagPresenter.Detail(s, "ITM_003", Now, Lang.Vi, R);
            Assert.IsTrue(speed.OpensUseDialog);
            Assert.IsTrue(speed.Action.Enabled, "có việc Nhà chính đang chạy");
            Assert.AreEqual("Nhiệm vụ tuần", speed.Sources[0].Text);
            Assert.AreEqual("quest?tab=weekly", speed.Sources[0].Target);
            var book = BagPresenter.Detail(s, "ITM_001", Now, Lang.Vi, R);
            Assert.AreEqual("Dùng cho rồng", book.Action.LabelText);
            Assert.AreEqual(3, book.Sources.Count);
            Assert.IsNotNull(book.MoreSourcesText);
            var ore = BagPresenter.Detail(s, "ITM_010", Now, Lang.Vi, R);
            Assert.IsFalse(ore.Action.Enabled);
            Assert.IsNotNull(ore.Action.DisabledReasonText);
            s.Jobs.Clear();
            Assert.AreEqual("Không có việc xây đang chạy", BagPresenter.Detail(s, "ITM_003", Now, Lang.Vi, R).Action.DisabledReasonText);
        }

        [Test]
        public void Speedup_preview_warns_on_waste_and_server_shortens_job()
        {
            var s = FakeIsland.Create(Now);
            var job = s.Jobs.Single(j => j.Id == "JOB_1");
            long remain = job.EndAt - Now; // 4 giờ 12 phút
            var vm = BagPresenter.Use(s, "ITM_002", 3, null, Now, Lang.Vi, R);
            Assert.AreEqual("JOB_1", vm.TargetId);
            Assert.IsNull(vm.WasteText);
            Assert.AreEqual(5, vm.MaxQty);

            job.EndAt = Now + 150; // còn 2 phút 30
            vm = BagPresenter.Use(s, "ITM_002", 5, null, Now, Lang.Vi, R);
            Assert.AreEqual(3, vm.EnoughQty);
            Assert.IsNotNull(vm.WasteText, "dùng quá số cần thì cảnh báo");
            job.EndAt = Now + remain;

            var server = new FakeServer(s, R, () => Now);
            vm = BagPresenter.Use(s, "ITM_003", 2, "JOB_1", Now, Lang.Vi, R);
            var r = server.Resolve("use", BagPresenter.UseEndpoint, vm.Use.TargetId, vm.Use.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            FakeServer.Apply(s, r);
            Assert.AreEqual(Now + remain - 600, job.EndAt);
            Assert.AreEqual(0, s.Inventory["ITM_003"]);
            Assert.AreEqual("ITEM_MISSING", server.Resolve("again", BagPresenter.UseEndpoint, "ITM_003", vm.Use.Payload).ErrorCode);
        }
    }
}
