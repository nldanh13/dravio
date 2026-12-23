using System.Collections.Generic;
using Dravio.Core;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>Canvas Expand, vùng chạm, rung và nhịp hoạt ảnh (đợt rủi ro 7).</summary>
    public class MobileFeelTests
    {
        // Landscape pixels and dpi of real devices: 20:9 phone, 22:9 foldable cover, 4:3 tablet, unfolded foldable, 16:9.
        [TestCase(2400, 1080, 400)]
        [TestCase(2316, 904, 402)]
        [TestCase(2048, 1536, 264)]
        [TestCase(2176, 1812, 373)]
        [TestCase(1920, 1080, 440)]
        public void Expand_keeps_the_whole_reference_frame_on_screen(int w, int h, int dpi)
        {
            foreach (var reference in new[] { (768f, 432f), (904f, 508f) })
            {
                float ppu = ScreenFit.PixelsPerUnit(w, h, reference.Item1, reference.Item2);
                Assert.GreaterOrEqual(w / ppu, reference.Item1 - 0.01f, "width cut");
                Assert.GreaterOrEqual(h / ppu, reference.Item2 - 0.01f, "height cut");
            }
        }

        [Test]
        public void Match_weight_follows_the_real_aspect()
        {
            Assert.AreEqual(1f, ScreenFit.MatchWeight(2400, 1080, 768, 432), "long phone keeps height");
            Assert.AreEqual(0f, ScreenFit.MatchWeight(2048, 1536, 768, 432), "4:3 tablet matches width");
            Assert.AreEqual(1f, ScreenFit.MatchWeight(1920, 1080, 768, 432));
        }

        [Test]
        public void Small_buttons_grow_their_hit_area_towards_48_dp_without_taking_the_gap()
        {
            // 20:9 at 400 dpi, reference height 432: 48 units are already 48 dp.
            float phone = ScreenFit.PixelsPerUnit(2400, 1080, 768, 432);
            Assert.AreEqual(48f, ScreenFit.PhysicalDp(48, phone, 400), 0.01f);
            Assert.AreEqual(0f, ScreenFit.TouchSlop(48, phone, 400, 4));

            // Foldable cover screen: 48 units are only ~40 dp; slop is capped at half the 8-unit gap.
            float cover = ScreenFit.PixelsPerUnit(2316, 904, 768, 432);
            Assert.Less(ScreenFit.PhysicalDp(48, cover, 402), 44f);
            Assert.AreEqual(4f, ScreenFit.TouchSlop(48, cover, 402, 4));
            Assert.Greater(ScreenFit.PhysicalDp(48 + 2 * 4, cover, 402), 46f);

            // A 64-unit primary button needs nothing; unknown dpi counts as 160.
            Assert.AreEqual(0f, ScreenFit.TouchSlop(64, cover, 402, 4));
            Assert.AreEqual(0f, ScreenFit.TouchSlop(48, 1f, 0, 4));
        }

        [Test]
        public void Haptics_follow_the_setting_and_space_out_ticks()
        {
            var played = new List<HapticKind>();
            var sink = Haptics.Sink;
            bool enabled = Haptics.Enabled;
            try
            {
                Haptics.ResetForTests();
                Haptics.Sink = played.Add;
                Haptics.Enabled = true;
                Assert.IsTrue(Haptics.Play(HapticKind.Tick, 10.00));
                Assert.IsFalse(Haptics.Play(HapticKind.Tick, 10.03), "batch harvest does not buzz continuously");
                Assert.IsTrue(Haptics.Play(HapticKind.Tick, 10.10));
                Assert.IsTrue(Haptics.Play(HapticKind.Heavy, 10.11), "heavy is never throttled");
                Haptics.Enabled = false;
                Assert.IsFalse(Haptics.Play(HapticKind.Confirm, 20));
                CollectionAssert.AreEqual(new[] { HapticKind.Tick, HapticKind.Tick, HapticKind.Heavy }, played);
                Assert.AreEqual(HapticKind.Heavy, Haptics.ForHatch("Mythic"));
                Assert.AreEqual(HapticKind.Confirm, Haptics.ForHatch("Rare"));
                Haptics.Sink = null;
                Haptics.Enabled = true;
                Assert.IsFalse(Haptics.Play(HapticKind.Confirm, 30), "no platform sink in the Editor");
            }
            finally
            {
                Haptics.Sink = sink;
                Haptics.Enabled = enabled;
                Haptics.ResetForTests();
            }
        }

        [Test]
        public void Far_camera_steps_island_animation_at_15_hz()
        {
            float distance = AnimationLod.CameraDistance;
            try
            {
                AnimationLod.CameraDistance = 64;
                double next = 0;
                Assert.IsTrue(AnimationLod.Due(ref next, 1.000, 0.5f));
                Assert.IsTrue(AnimationLod.Due(ref next, 1.016, 0.5f), "near: every frame");

                AnimationLod.CameraDistance = 200;
                next = 0;
                int updates = 0;
                for (int frame = 0; frame < 60; frame++)
                    if (AnimationLod.Due(ref next, 2.0 + frame / 60.0, 0.25f)) updates++;
                Assert.That(updates, Is.InRange(14, 16), "one second at 60 fps");
            }
            finally { AnimationLod.CameraDistance = distance; }
        }

        [Test]
        public void ZoomLodHysteresisDoesNotThrashAroundFarBoundary()
        {
            float old = AnimationLod.CameraDistance;
            try
            {
                AnimationLod.CameraDistance = 64;
                AnimationLod.CameraDistance = 108;
                Assert.IsFalse(AnimationLod.Far);
                AnimationLod.CameraDistance = 112;
                Assert.IsTrue(AnimationLod.Far);
                for (int i = 0; i < 120; i++)
                {
                    AnimationLod.CameraDistance = i % 2 == 0 ? 108 : 112;
                    Assert.IsTrue(AnimationLod.Far);
                }
                AnimationLod.CameraDistance = 99;
                Assert.IsFalse(AnimationLod.Far);
            }
            finally { AnimationLod.CameraDistance = old; }
        }

        [Test]
        public void Short_network_drops_only_show_the_corner_cue()
        {
            Assert.AreEqual(ConnectionCue.None, SystemPresenter.Cue(true, false, -1, 100));
            Assert.AreEqual(ConnectionCue.Spinner, SystemPresenter.Cue(false, false, 100, 100));
            Assert.AreEqual(ConnectionCue.Spinner, SystemPresenter.Cue(false, false, 100, 102));
            Assert.AreEqual(ConnectionCue.Banner, SystemPresenter.Cue(false, false, 100, 103));
            Assert.AreEqual(ConnectionCue.Banner, SystemPresenter.Cue(false, false, 100, 129));
            Assert.AreEqual(ConnectionCue.None, SystemPresenter.Cue(false, false, 100, 130), "offline_full takes over");
            Assert.IsTrue(SystemPresenter.ShouldShowOffline(false, 100, 130));
        }
    }
}
