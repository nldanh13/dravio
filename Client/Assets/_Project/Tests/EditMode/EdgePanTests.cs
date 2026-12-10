using Dravio.Core.Navigation;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class EdgePanTests
    {
        const float W = 1920, H = 1080, Dp = 2.5f; // 1080 / 432

        [Test]
        public void No_pan_away_from_edges()
        {
            Assert.AreEqual((0f, 0f), EdgePan.Velocity(W / 2, H / 2, W, H, Dp));
            Assert.AreEqual((0f, 0f), EdgePan.Velocity(32 * Dp + 1, H / 2, W, H, Dp), "ngay ngoài dải 32 dp");
        }

        [Test]
        public void Full_speed_at_the_edge_toward_that_edge()
        {
            var (vx, vy) = EdgePan.Velocity(W - 1, H / 2, W, H, Dp);
            Assert.AreEqual(200 * Dp, vx, 0.01f, "sát mép phải: 200 dp/giây sang phải");
            Assert.AreEqual(0f, vy);
            (vx, vy) = EdgePan.Velocity(0, 0, W, H, Dp);
            Assert.AreEqual(-200 * Dp, vx, 0.01f);
            Assert.AreEqual(-200 * Dp, vy, 0.01f, "góc dưới trái: trượt chéo");
            (_, vy) = EdgePan.Velocity(W / 2, H + 50, W, H, Dp);
            Assert.AreEqual(200 * Dp, vy, 0.01f, "ra ngoài màn vẫn giữ tối đa");
        }

        [Test]
        public void Speed_ramps_in_the_outer_half_of_the_band()
        {
            float edge = 32 * Dp;
            var (vx, _) = EdgePan.Velocity(edge - edge * 0.25f, H / 2, W, H, Dp);
            Assert.AreEqual(-100 * Dp, vx, 0.01f, "sâu 1/4 dải: nửa tốc độ");
            (vx, _) = EdgePan.Velocity(edge - edge * 0.75f, H / 2, W, H, Dp);
            Assert.AreEqual(-200 * Dp, vx, 0.01f);
        }

        [Test]
        public void Tiny_or_invalid_screens_never_pan()
        {
            Assert.AreEqual((0f, 0f), EdgePan.Velocity(10, 10, 100, 100, Dp), "dải hai bên chồng nhau");
            Assert.AreEqual((0f, 0f), EdgePan.Velocity(0, 0, 0, 0, Dp));
        }
    }
}
