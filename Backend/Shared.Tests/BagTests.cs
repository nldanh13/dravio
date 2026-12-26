using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using NUnit.Framework;

namespace WingsToLight.Tests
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
        public void Search_text_folds_vietnamese_marks()
        {
            Assert.AreEqual("sach ky nang", SearchText.Fold("  Sách   Kỹ NĂNG "));
            Assert.AreEqual("da do", SearchText.Fold("Đá Đỏ"));
            Assert.IsTrue(SearchText.Matches("ky nang sach", "Sách kỹ năng"), "mọi từ, không cần đúng thứ tự");
            Assert.IsFalse(SearchText.Matches("sach vang", "Sách kỹ năng"));
            Assert.IsTrue(SearchText.Matches("   ", "bất kỳ"), "câu tìm trống khớp tất cả");
        }

        [Test]
        public void Search_filters_by_name_and_ungroups_scrolls()
        {
            var s = FakeIsland.Create(Now);
            var all = BagPresenter.Screen(s, "all", null, "type", null, Now, Lang.Vi, R);
            var scrollId = BagPresenter.Screen(s, "skill", BagPresenter.ScrollGroup, "type", null, Now, Lang.Vi, R).Cells[0].ItemId;
            var scroll = R.Items.Get(scrollId);
            string word = SearchText.Fold(scroll.Name.Vi).Split(' ')[0];

            var vm = BagPresenter.Screen(s, "all", null, "type", null, Now, Lang.Vi, R, word);
            Assert.IsTrue(vm.Searching);
            Assert.IsFalse(vm.Cells.Any(c => c.IsGroup), "đang tìm thì không gom nhóm cuộn");
            Assert.IsTrue(vm.Cells.Any(c => c.ItemId == scroll.Id));
            Assert.IsTrue(vm.Cells.All(c => SearchText.Matches(word, R.Items.Get(c.ItemId).Name.Vi, R.Items.Get(c.ItemId).Name.En)));
            Assert.Less(vm.Cells.Count, all.Cells.Count, "lọc bớt so với cả túi");

            var en = BagPresenter.Screen(s, "all", null, "type", null, Now, Lang.Vi, R, scroll.Name.En);
            Assert.IsTrue(en.Cells.Any(c => c.ItemId == scroll.Id), "tìm được bằng tên tiếng Anh");

            var none = BagPresenter.Screen(s, "all", null, "type", null, Now, Lang.Vi, R, "zzzz");
            Assert.AreEqual(0, none.Cells.Count);
            Assert.AreEqual("Không có vật phẩm nào khớp “zzzz”.", none.EmptyText);
            Assert.AreEqual("bag.search.clear", none.EmptyGo.UxId);
            Assert.IsNull(none.EmptyGo.Target);
            Assert.IsNull(none.Detail);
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
            Assert.AreEqual("craft?recipe=REC_002", ore.Action.Target, "nguyên liệu mở màn chế tạo");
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

        [Test]
        public void Speedup_recomputes_remaining_time_when_processed()
        {
            var s = FakeIsland.Create(Now);
            var job = s.Jobs.Single(j => j.Id == "JOB_1");
            long have = s.Inventory["ITM_002"];
            // Preview shown with 4 hours left; by processing time an ally's help
            // left 2 minutes 30 seconds. Only 3 of the 5 items are still needed.
            var vm = BagPresenter.Use(s, "ITM_002", 5, "JOB_1", Now, Lang.Vi, R);
            job.EndAt = Now + 150;
            var server = new FakeServer(s, R, () => Now);
            var r = server.Resolve("late", BagPresenter.UseEndpoint, vm.Use.TargetId, vm.Use.Payload);
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(-3, r.ItemDelta["ITM_002"]);
            FakeServer.Apply(s, r);
            Assert.AreEqual(have - 3, s.Inventory["ITM_002"]);
            Assert.AreEqual(Now, job.EndAt);

            // The job finished before the command arrived: success, nothing charged.
            var done = new FakeServer(s, R, () => Now + 1);
            r = done.Resolve("after", BagPresenter.UseEndpoint, "ITM_002",
                "item_id=ITM_002&quantity=1&target_id=JOB_1&preview_id=local");
            Assert.IsTrue(r.Accepted, r.ErrorCode);
            Assert.AreEqual(0, r.ItemDelta.Count);
        }
    }
}
