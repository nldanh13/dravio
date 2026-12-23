using System;
using Dravio.Core.Media;
using NUnit.Framework;

namespace Dravio.Tests.EditMode
{
    public class HatchRevealPlanTests
    {
        [Test]
        public void Egg_shakes_exactly_twice_then_the_shell_breaks()
        {
            int knocks = 0;
            bool moving = false;
            for (float t = 0; t < HatchRevealPlan.Settled; t += 0.005f)
            {
                bool now = false;
                // Một nhịp có lúc đi qua 0, nên nhìn trong một khoảng ngắn.
                for (float d = 0; d < 0.05f; d += 0.01f) now |= Math.Abs(HatchRevealPlan.Tilt(t + d)) > 0.05f;
                if (now && !moving) knocks++;
                moving = now;
            }
            Assert.AreEqual(2, knocks);
            Assert.AreEqual(0, HatchRevealPlan.Tilt(HatchRevealPlan.Burst), "vỏ vỡ khi trứng đã đứng yên");
        }

        [Test]
        public void Beats_are_ordered_and_end_on_a_clean_result()
        {
            Assert.That(HatchRevealPlan.Settled, Is.InRange(2f, 3f), "S36: không quá 3 giây");
            Assert.Less(HatchRevealPlan.SecondKnock + HatchRevealPlan.KnockSeconds, HatchRevealPlan.Burst);
            Assert.Less(HatchRevealPlan.Burst, HatchRevealPlan.Portrait);
            Assert.Less(HatchRevealPlan.Portrait, HatchRevealPlan.Info);
            Assert.Less(HatchRevealPlan.Info, HatchRevealPlan.Actions);
            Assert.AreEqual(1f, HatchRevealPlan.EggAlpha(0), 0.001f);
            Assert.AreEqual(0f, HatchRevealPlan.PortraitAlpha(HatchRevealPlan.Burst), 0.001f, "chưa vỡ vỏ thì chưa lộ rồng");
            float end = HatchRevealPlan.Settled;
            Assert.AreEqual(0f, HatchRevealPlan.EggAlpha(end), 0.001f);
            Assert.AreEqual(0f, HatchRevealPlan.Wash(end), 0.001f);
            Assert.AreEqual(1f, HatchRevealPlan.PortraitAlpha(end), 0.001f);
            Assert.AreEqual(1f, HatchRevealPlan.PortraitScale(end), 0.001f);
            Assert.AreEqual(1f, HatchRevealPlan.Slide(end), 0.001f);
            Assert.That(HatchRevealPlan.Glow(end), Is.InRange(0.5f, 0.9f));
            for (float t = 0; t <= end; t += 0.01f) Assert.LessOrEqual(HatchRevealPlan.Wash(t), 0.4f, "không chớp trắng màn");
        }
    }
}
