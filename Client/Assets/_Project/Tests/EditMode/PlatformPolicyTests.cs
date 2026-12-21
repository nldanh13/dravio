using System.Globalization;
using System.Threading;
using Dravio.Core;
using Dravio.Core.Text;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class PlatformPolicyTests
    {
        [Test]
        public void Culture_policy_parses_and_cases_the_same_on_comma_and_turkish_devices()
        {
            var thread = Thread.CurrentThread;
            var before = thread.CurrentCulture;
            var beforeUi = thread.CurrentUICulture;
            var beforeDefault = CultureInfo.DefaultThreadCurrentCulture;
            var beforeDefaultUi = CultureInfo.DefaultThreadCurrentUICulture;
            try
            {
                foreach (var device in new[] { "vi-VN", "de-DE", "tr-TR" })
                {
                    thread.CurrentCulture = new CultureInfo(device);
                    CulturePolicy.Apply();
                    Assert.AreEqual(1.5f, float.Parse("1.5"), device);
                    Assert.AreEqual("1.5", 1.5.ToString(), device);
                    Assert.AreEqual("ISLAND", "island".ToUpper(), device);
                    Assert.AreSame(CultureInfo.InvariantCulture, CultureInfo.DefaultThreadCurrentCulture, device);
                }
                // Hiển thị cho người chơi vẫn theo locale của game, không theo văn hóa luồng.
                Assert.AreEqual("12,4K", Fmt.Number(12450, NumberStyle.Hud, Lang.Vi));
            }
            finally
            {
                thread.CurrentCulture = before;
                thread.CurrentUICulture = beforeUi;
                CultureInfo.DefaultThreadCurrentCulture = beforeDefault;
                CultureInfo.DefaultThreadCurrentUICulture = beforeDefaultUi;
            }
        }

        [Test]
        public void Watchdog_releases_a_stuck_block_once_and_rearms_when_it_clears()
        {
            var w = new InputBlockWatchdog(8f);
            Assert.IsFalse(w.Observe(true, 0f, "TUT_004/BLD_FARM"));
            Assert.IsFalse(w.Observe(true, 7.9f, "TUT_004/BLD_FARM"));
            Assert.IsTrue(w.Observe(true, 8f, "TUT_004/BLD_FARM"));
            Assert.IsTrue(w.Released);
            Assert.IsFalse(w.Observe(true, 20f, "TUT_004/BLD_FARM"), "reports only once");
            Assert.IsTrue(w.Released, "stays released while the same block persists");

            Assert.IsFalse(w.Observe(false, 21f, null));
            Assert.IsFalse(w.Released, "a cleared block re-arms the watchdog");
            Assert.IsFalse(w.Observe(true, 22f, "TUT_004/BLD_FARM"));
            Assert.IsFalse(w.Observe(true, 29f, "TUT_004/BLD_FARM"));
        }

        [Test]
        public void Watchdog_restarts_the_clock_when_the_reason_changes()
        {
            var w = new InputBlockWatchdog(8f);
            w.Observe(true, 0f, "TUT_004/A");
            Assert.IsFalse(w.Observe(true, 7f, "TUT_005/B"));
            Assert.IsFalse(w.Observe(true, 14f, "TUT_005/B"));
            Assert.IsTrue(w.Observe(true, 15f, "TUT_005/B"));
        }

        [Test]
        public void Screen_wake_lasts_only_while_requested()
        {
            ScreenWake.Reset();
            try
            {
                Assert.IsFalse(ScreenWake.ShouldKeepAwake(100f), "idle island lets the OS sleep");
                ScreenWake.Request(100f, "battle_replay");
                Assert.IsTrue(ScreenWake.ShouldKeepAwake(101f));
                Assert.AreEqual("battle_replay", ScreenWake.Reason);
                Assert.IsFalse(ScreenWake.ShouldKeepAwake(100f + ScreenWake.GraceSeconds), "a closed screen cannot hold the wake");
                Assert.IsFalse(ScreenWake.ShouldKeepAwake(50f), "clock reset never keeps the screen on");
            }
            finally { ScreenWake.Reset(); }
        }
    }
}
