using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using NUnit.Framework;

namespace Dravio.Tests
{
    /// <summary>S01 boot (UX08 A1): thanh tải theo bước thật không lùi, mẹo ≤ 80 ký tự, Thử lại khi lỗi hoặc chậm.</summary>
    public class BootTests
    {
        [Test]
        public void Progress_follows_real_steps_and_never_goes_back()
        {
            Assert.AreEqual(0f, BootPresenter.ProgressAt(BootStep.Version));
            Assert.AreEqual(0.2f, BootPresenter.ProgressAt(BootStep.Session));
            Assert.AreEqual(0.4f, BootPresenter.ProgressAt(BootStep.Bootstrap));
            Assert.AreEqual(0.6f, BootPresenter.ProgressAt(BootStep.Island));
            Assert.AreEqual(1f, BootPresenter.ProgressAt(BootStep.Done));
            float last = -1;
            for (var s = BootStep.Version; s <= BootStep.Done; s++)
            {
                Assert.GreaterOrEqual(BootPresenter.ProgressAt(s), last);
                last = BootPresenter.ProgressAt(s);
            }
        }

        [Test]
        public void Tips_fit_eighty_characters_in_both_languages()
        {
            for (int i = 0; i < BootPresenter.TipCount; i++)
                foreach (var lang in new[] { Lang.Vi, Lang.En })
                {
                    var tip = BootPresenter.Tip(i, lang);
                    Assert.IsFalse(tip.StartsWith("ui."), tip);
                    Assert.LessOrEqual(tip.Length, BootPresenter.TipMaxChars, tip);
                }
            Assert.AreEqual(BootPresenter.Tip(0, Lang.Vi), BootPresenter.Tip(BootPresenter.TipCount, Lang.Vi));
            Assert.AreEqual(BootPresenter.Tip(BootPresenter.TipCount - 1, Lang.Vi), BootPresenter.Tip(-1, Lang.Vi));
        }

        [Test]
        public void Retry_shows_on_network_error_or_after_ten_seconds()
        {
            var ok = BootPresenter.View(BootStep.Session, false, 2, 0, "0.1.0", "fake-uid-1234567890", Lang.Vi);
            Assert.IsFalse(ok.ShowRetry);
            Assert.IsNull(ok.StatusText);
            Assert.AreEqual("Bản 0.1.0 · fake-uid…7890", ok.VersionText);

            var slow = BootPresenter.View(BootStep.Bootstrap, false, 10.5, 0, "0.1.0", "u", Lang.En);
            Assert.IsTrue(slow.ShowRetry);
            Assert.AreEqual("Slow connection, retrying…", slow.StatusText);

            var failed = BootPresenter.View(BootStep.Session, true, 0.4, 0, "0.1.0", "u", Lang.Vi);
            Assert.IsTrue(failed.ShowRetry);
            StringAssert.Contains("Thử lại", failed.StatusText.Replace("thử lại", "Thử lại"));
        }
    }
}
