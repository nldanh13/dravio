using System.Collections.Generic;
using WingsToLight.Core;
using WingsToLight.Domain.Presenters;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    /// <summary>Canvas Expand, vùng chạm, rung và nhịp hoạt ảnh (đợt rủi ro 7).</summary>
    public class MobileFeelTests
    {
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
