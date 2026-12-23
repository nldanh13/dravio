using Dravio.Core.Media;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class MediaTests
    {
        [Test]
        public void Scheduler_clamps_budget_to_one_or_two_per_frame()
        {
            Assert.AreEqual(1, new PortraitScheduler<string>(0).PerFrame);
            Assert.AreEqual(2, new PortraitScheduler<string>(5).PerFrame);
        }

        [Test]
        public void Scheduler_dedupes_and_respects_budget()
        {
            var s = new PortraitScheduler<string>(2);
            s.Request("a");
            s.Request("b");
            s.Request("a");
            s.Request("c");
            Assert.AreEqual(3, s.Pending);
            CollectionAssert.AreEqual(new[] { "a", "b" }, s.Tick());
            CollectionAssert.AreEqual(new[] { "c" }, s.Tick());
            Assert.IsEmpty(s.Tick());
        }

        [Test]
        public void Scheduler_urgent_jumps_queue_and_cancel_removes()
        {
            var s = new PortraitScheduler<string>(1);
            s.Request("a");
            s.Request("b");
            s.Request("c");
            s.Request("c", urgent: true);
            Assert.IsTrue(s.Cancel("a"));
            CollectionAssert.AreEqual(new[] { "c" }, s.Tick());
            CollectionAssert.AreEqual(new[] { "b" }, s.Tick());
        }

#if !UNITY_5_3_OR_NEWER // Bộ đếm theo luồng của .NET; trong Unity dùng Playtester.
        [Test]
        public void Scheduler_tick_does_not_allocate()
        {
            // Chạy mỗi khung ở mọi màn, gần như luôn không có ảnh chờ.
            var s = new PortraitScheduler<string>(2);
            s.Tick();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) s.Tick();
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
        }
#endif

        [Test]
        public void Lru_evicts_least_recently_used_by_bytes()
        {
            var lru = new LruIndex(100);
            lru.Put("a", 40);
            lru.Put("b", 40);
            lru.Touch("a");
            var evicted = lru.Put("c", 40);
            CollectionAssert.AreEqual(new[] { "b" }, evicted);
            Assert.AreEqual(80, lru.UsedBytes);
            Assert.IsTrue(lru.Contains("a"));
        }

        [Test]
        public void Lru_rejects_item_bigger_than_capacity()
        {
            var lru = new LruIndex(10);
            CollectionAssert.AreEqual(new[] { "big" }, lru.Put("big", 11));
            Assert.AreEqual(0, lru.Count);
        }

        [Test]
        public void Lru_serialize_round_trip_keeps_order()
        {
            var lru = new LruIndex(100);
            lru.Put("a", 10);
            lru.Put("b", 20);
            lru.Touch("a");
            var copy = new LruIndex(100);
            copy.Load(lru.Serialize() + "broken-line\n");
            Assert.AreEqual(lru.Serialize(), copy.Serialize());
            // Thu nhỏ dung lượng: mục ít dùng nhất ("b") bị loại trước.
            var small = new LruIndex(15);
            CollectionAssert.AreEqual(new[] { "b" }, small.Load(lru.Serialize()));
        }
    }
}
