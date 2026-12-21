using System.Linq;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class WorldMapTests
    {
        const long Now = 1_800_000_000;
        static readonly WorldCatalog W = WorldCatalog.P2Preview;

        [Test]
        public void Catalog_matches_gamedata_grid()
        {
            Assert.AreEqual(24, W.Pois.Count);
            Assert.AreEqual(26, W.Routes.Count);
            Assert.AreEqual(32, WorldCatalog.Width);
            Assert.AreEqual(24, WorldCatalog.Height);
            Assert.IsTrue(W.Pois.All(p => p.X >= 0 && p.X < WorldCatalog.Width && p.Y >= 0 && p.Y < WorldCatalog.Height), "S72 §13: không điểm nào ngoài lưới");
            Assert.IsTrue(W.Routes.All(r => W.Get(r.From) != null && W.Get(r.To) != null));
            Assert.AreEqual("home_anchor", W.Get(WorldMapPresenter.HomeId).Type);
        }

        [Test]
        public void Every_poi_reachable_from_home_harbour()
        {
            Assert.AreEqual(0, WorldMapPresenter.DistanceFromHome(W, WorldMapPresenter.HomeId));
            Assert.AreEqual(2, WorldMapPresenter.DistanceFromHome(W, "POI_001"), 0.001);
            foreach (var p in W.Pois) Assert.GreaterOrEqual(WorldMapPresenter.DistanceFromHome(W, p.Id), 0, p.Id);
        }

        [Test]
        public void Map_locks_by_hq_and_never_sends()
        {
            var s = FakeIsland.Create(Now);
            s.Account.HqLevel = 4;
            var vm = WorldMapPresenter.Screen(s, W, null, Lang.Vi);
            Assert.AreEqual("Quần đảo Mầm Xanh", vm.TitleText);
            Assert.AreEqual(WorldMapPresenter.HomeId, vm.Detail.Id, "mặc định chọn bến nhà");
            Assert.IsTrue(vm.Nodes.Single(n => n.Id == WorldMapPresenter.HomeId).Selected);
            Assert.IsFalse(vm.Nodes.Single(n => n.Id == "POI_005").Locked, "NC 4 đủ");
            var far = vm.Nodes.Single(n => n.Id == "POI_024");
            Assert.IsTrue(far.Locked);
            Assert.AreEqual("NC 22", far.LockText);
            Assert.AreEqual("res.food", vm.Nodes.Single(n => n.Id == "POI_001").Kind);
            Assert.LessOrEqual(vm.Rows, 10, "chỉ vẽ các hàng có điểm");
            Assert.IsTrue(vm.Nodes.All(n => n.X >= 0 && n.X < vm.Columns && n.Y >= 0 && n.Y < vm.Rows));

            var mine = WorldMapPresenter.Screen(s, W, "POI_001", Lang.Vi).Detail;
            Assert.AreEqual("Mỏ Thức ăn · bậc 1", mine.KindText);
            CollectionAssert.Contains(mine.Lines, "Trữ lượng 1.200");
            CollectionAssert.Contains(mine.Lines, "Cách bến 2 ô");
            Assert.IsFalse(mine.Send.Enabled);
            Assert.AreEqual("Viễn chinh mở ở giai đoạn P2", mine.Send.DisabledReasonText);
            CollectionAssert.Contains(WorldMapPresenter.Screen(s, W, "POI_024", Lang.Vi).Detail.Lines, "Cần Nhà chính 22");
        }

        [Test]
        public void Hud_world_button_only_in_dev_preview()
        {
            var s = FakeIsland.Create(Now);
            bool before = WorldCatalog.PreviewEnabled;
            try
            {
                WorldCatalog.PreviewEnabled = false;
                var off = IslandPresenter.Hud(s, Now, Lang.Vi, P1Rules.Default).Main.Single(b => b.UxId == "island.main.world");
                Assert.IsFalse(off.Visible, "bản phát hành: cổng P2 tắt nên ẩn");
                WorldCatalog.PreviewEnabled = true;
                var on = IslandPresenter.Hud(s, Now, Lang.Vi, P1Rules.Default).Main.Single(b => b.UxId == "island.main.world");
                Assert.AreEqual(s.Account.TutorialDone, on.Visible);
                Assert.AreEqual("world_map", on.Target);
            }
            finally { WorldCatalog.PreviewEnabled = before; }
        }

        static IslandState WithWorld()
        {
            var state = FakeIsland.Create(Now);
            typeof(WorldState).GetProperty(nameof(WorldState.Enabled)).SetValue(state.World, true);
            return state;
        }

        [Test]
        public void Server_permission_still_requires_tutorial_and_hq()
        {
            var s = WithWorld();
            s.Account.HqLevel = WorldCatalog.HqMin - 1;
            Assert.IsFalse(WorldMapPresenter.Available(s));
            s.Account.HqLevel = WorldCatalog.HqMin;
            s.Account.TutorialDone = false;
            Assert.IsFalse(WorldMapPresenter.Available(s));
            s.Account.TutorialDone = true;
            Assert.IsTrue(WorldMapPresenter.Available(s));
            var button = IslandPresenter.Hud(s, Now, Lang.Vi, P1Rules.Default).Main.Single(b => b.UxId == "island.main.world");
            Assert.IsTrue(button.Visible);
            Assert.AreEqual("world_map", button.Target);
        }

        [Test]
        public void Uncharted_view_hides_resource_and_only_offers_scout()
        {
            var s = WithWorld();
            var point = W.Get("POI_001");
            var map = WorldMapPresenter.Screen(s, W, point.Id, Lang.En, Now);
            var n = map.Nodes.Single(x => x.Id == point.Id);
            Assert.AreEqual("fog", n.Kind);
            Assert.AreEqual("?", n.Glyph);
            Assert.AreNotEqual(point.NameVi, map.Detail.NameText);
            Assert.IsFalse(map.Detail.Lines.Any(l => l.Contains("1,200")));
            Assert.AreEqual("scout", WorldMapPresenter.MissionType(s, point));
            Assert.IsNull(WorldMapPresenter.MissionType(s, W.Get("POI_024")));
            s.World.Discovered.Add(point.Id);
            var after = WorldMapPresenter.Screen(s, W, point.Id, Lang.Vi, Now);
            Assert.AreEqual("res.food", after.Nodes.Single(x => x.Id == point.Id).Kind);
            CollectionAssert.Contains(after.Detail.Lines, "Trữ lượng 1.200");
            Assert.AreEqual("gather", WorldMapPresenter.MissionType(s, point));
            s.World.Discovered.Add("POI_020");
            Assert.AreEqual("combat", WorldMapPresenter.MissionType(s, W.Get("POI_020")));
            s.Account.HqLevel = 25;
            s.World.Discovered.Add("POI_009");
            Assert.IsNull(WorldMapPresenter.MissionType(s, W.Get("POI_009")), "Research required");
        }

        [Test]
        public void Flight_samples_use_distance_along_pinned_segments()
        {
            var path = new WorldFlightPath(W, new[] { "POI_019", "POI_004", "POI_020", "POI_005" });
            Assert.AreEqual((1f, 4f), path.Sample(-1f));
            var corner = path.Sample(7f / (7f + 2.236f));
            Assert.AreEqual(8f, corner.x, .001f);
            Assert.AreEqual(4f, corner.y, .001f);
            var midLeg = path.Sample((7f + 1.118f) / (7f + 2.236f));
            Assert.AreEqual(8.5f, midLeg.x, .001f);
            Assert.AreEqual(3f, midLeg.y, .001f);
            Assert.AreEqual((9f, 2f), path.Sample(1.5f));
            Assert.IsFalse(path.Uses(W.Routes.Single(r => r.Id == "RTE_001")));
            Assert.IsTrue(path.Uses(W.Routes.Single(r => r.Id == "RTE_004")));
            Assert.Throws<System.ArgumentException>(() => new WorldFlightPath(W, new[] { "POI_019", "POI_005" }));
        }

        [Test]
        public void Dragon_is_away_until_server_removes_task_even_when_countdown_has_ended()
        {
            var state = WithWorld();
            var dragon = state.Dragon("DRG_A2");
            dragon.Task = new DragonTask { Kind = "expedition", EndAt = Now + 10 };
            Assert.IsFalse(DragonPresenter.Scene(state, Now + 12, Lang.Vi, P1Rules.Default).Any(x => x.DragonId == dragon.Id));
            StringAssert.Contains("Viễn chinh", DragonPresenter.TaskText(dragon, Now, Lang.Vi));
            dragon.Task = null;
            Assert.IsTrue(DragonPresenter.Scene(state, Now + 12, Lang.Vi, P1Rules.Default).Any(x => x.DragonId == dragon.Id));
        }
    }
}
