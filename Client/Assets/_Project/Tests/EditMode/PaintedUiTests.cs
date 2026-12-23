using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using NUnit.Framework;

namespace Dravio.Tests.EditMode
{
    public class PaintedUiTests
    {
        [Test]
        public void Paper_and_wood_are_translucent_grain_that_tiles()
        {
            foreach (var (px, w, h) in new[] { (PaintedUi.Paper(), PaintedUi.PaperSize, PaintedUi.PaperSize),
                (PaintedUi.Wood(), PaintedUi.WoodWidth, PaintedUi.WoodHeight) })
            {
                Assert.AreEqual(w * h * 4, px.Length);
                int most = 0, seam = 0, inside = 0;
                for (int i = 3; i < px.Length; i += 4) most = System.Math.Max(most, px[i]);
                for (int y = 0; y < h; y++)
                {
                    seam += System.Math.Abs(px[y * w * 4 + 3] - px[(y * w + w - 1) * 4 + 3]);
                    inside += System.Math.Abs(px[(y * w + w / 2) * 4 + 3] - px[(y * w + w / 2 - 1) * 4 + 3]);
                }
                Assert.That(most, Is.InRange(8, 90), "vân nhẹ, không át chữ");
                Assert.LessOrEqual(seam, inside * 2 + h, "không lộ đường ghép");
            }
        }

        [Test]
        public void Island_map_is_opaque_repeatable_and_has_sea_sand_and_grass()
        {
            var px = PaintedUi.IslandMap();
            CollectionAssert.AreEqual(px, PaintedUi.IslandMap());
            int sea = 0, sand = 0, grass = 0, total = px.Length / 4;
            for (int i = 0; i < px.Length; i += 4)
            {
                Assert.AreEqual(255, px[i + 3]);
                int r = px[i], g = px[i + 1], b = px[i + 2];
                if (b > r + 15) sea++;
                else if (g > r + 8) grass++;
                else if (r > b + 40) sand++;
            }
            Assert.Greater(sea, total / 10);
            Assert.Greater(sand, total / 10);
            Assert.Greater(grass, total / 4);
        }

        [Test]
        public void Egg_layers_stay_inside_the_shell_and_rays_fade_before_the_edge()
        {
            byte[] shell = PaintedUi.EggShell(), spots = PaintedUi.EggSpots(), crack = PaintedUi.EggCrack();
            int solid = 0, spotted = 0, cracked = 0;
            for (int i = 3; i < shell.Length; i += 4)
            {
                if (shell[i] == 255) solid++;
                if (spots[i] > 0) spotted++;
                if (crack[i] > 0) cracked++;
                if (shell[i] == 0) Assert.AreEqual(0, spots[i] + crack[i]);
            }
            Assert.That(solid / (float)(shell.Length / 4), Is.InRange(0.6f, 0.8f));
            Assert.That(spotted, Is.InRange(solid / 20, solid / 2));
            Assert.That(cracked, Is.InRange(100, solid / 6));
            var rays = PaintedUi.Rays();
            for (int x = 0; x < PaintedUi.RaysSize; x++) Assert.LessOrEqual(rays[x * 4 + 3], 1);
        }

        [Test]
        public void Pve_item_rewards_never_show_their_code()
        {
            foreach (string id in new[] { "ITM_010", "ITM_UNKNOWN" })
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                {
                    string text = QuestPresenter.RewardSummary(new[] { new QuestReward { Type = QuestReward.Kind.Item, Id = id, Qty = 2 } },
                        lang, P1Rules.Default.Quests);
                    StringAssert.DoesNotContain("ITM_", text);
                }
            StringAssert.Contains("Quặng thô", QuestPresenter.RewardSummary(
                new[] { new QuestReward { Type = QuestReward.Kind.Item, Id = "ITM_010", Qty = 2 } }, Lang.Vi, P1Rules.Default.Quests));
        }
    }
}
