using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class DragonPanelTests
    {
        const long Now = 1_800_000_000;
        static readonly P1Rules R = P1Rules.Default;

        [Test]
        public void Scene_places_working_dragon_by_its_building_and_resting_ones_off_buildings()
        {
            var s = FakeIsland.Create(Now);
            var vms = DragonPresenter.Scene(s, Now, Lang.Vi, R);
            Assert.AreEqual(s.Dragons.Count, vms.Count);

            var worker = vms.Single(v => v.DragonId == "DRG_A1");
            var hq = s.Building("B_HQ");
            int f = R.Buildings.Get(hq.TypeId).Footprint;
            Assert.IsTrue(worker.Working);
            Assert.AreEqual(hq.X + f + 0.6f, worker.X, 0.001f, "đứng cạnh công trình của việc");

            foreach (var v in vms.Where(v => !v.Working))
                foreach (var b in s.Buildings)
                {
                    int bf = R.Buildings.Get(b.TypeId).Footprint;
                    bool inside = v.X > b.X && v.X < b.X + bf && v.Z > b.Y && v.Z < b.Y + bf;
                    Assert.IsFalse(inside, v.DragonId + " không đứng trên " + b.Id);
                }

            Assert.AreEqual(DragonBadge.Hungry, vms.Single(v => v.DragonId == "DRG_A2").Badge);
            Assert.AreEqual("Đói", vms.Single(v => v.DragonId == "DRG_A2").BadgeText);
            Assert.IsNull(vms.Single(v => v.DragonId == "DRG_A5").BadgeText, "rồng khỏe không có huy hiệu");
            Assert.AreEqual(AgeSize.Small, vms.Single(v => v.DragonId == "DRG_A5").Size);
        }

        [Test]
        public void Panel_shows_bio_task_and_locked_assign_with_reason()
        {
            var s = FakeIsland.Create(Now);
            var busy = DragonPresenter.Panel(s, "DRG_A1", Now, Lang.Vi, R);
            Assert.AreEqual(3, busy.Bio.Count);
            StringAssert.Contains("Lá Non", busy.TitleText);
            Assert.AreEqual("dragon_profile?id=DRG_A1", busy.Profile.Target);
            Assert.IsFalse(busy.Assign.Enabled);
            Assert.AreEqual("Đang bận", busy.Assign.DisabledReasonText);
            Assert.AreEqual("UI_dragon_profile_feed", busy.Feed.Endpoint);
            Assert.AreEqual("DRG_A1", busy.Feed.TargetId);

            var hungry = DragonPresenter.Panel(s, "DRG_A2", Now, Lang.Vi, R);
            Assert.AreEqual("Đang đói", hungry.Assign.DisabledReasonText, "đói thì không nhận việc mới");

            var full = DragonPresenter.Panel(s, "DRG_A5", Now, Lang.Vi, R);
            Assert.IsFalse(full.Feed.Enabled);
            Assert.AreEqual("Đã no", full.Feed.DisabledReasonText);
            Assert.IsNotNull(full.Assign.DisabledReasonText, "chưa có lệnh giao việc vẫn phải nói lý do");

            Assert.IsNull(DragonPresenter.Panel(s, "NOPE", Now, Lang.Vi, R));
        }
    }
}
