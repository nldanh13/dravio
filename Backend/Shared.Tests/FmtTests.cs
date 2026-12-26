using WingsToLight.Core.Text;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class FmtTests
    {
        [TestCase(9850, "9.850")]
        [TestCase(9999, "9.999")]
        [TestCase(10000, "10K")]
        [TestCase(12450, "12,4K")]
        [TestCase(12499, "12,4K")]
        [TestCase(999999, "999,9K")]
        [TestCase(1000000, "1M")]
        [TestCase(1240000, "1,2M")]
        [TestCase(0, "0")]
        public void Hud_vi_rounds_down(long v, string expected)
        {
            Assert.AreEqual(expected, Fmt.Number(v, NumberStyle.Hud, Lang.Vi));
        }

        [Test]
        public void Hud_en_uses_english_separators()
        {
            Assert.AreEqual("9,850", Fmt.Number(9850, NumberStyle.Hud, Lang.En));
            Assert.AreEqual("12.4K", Fmt.Number(12450, NumberStyle.Hud, Lang.En));
        }

        [Test]
        public void Full_and_quantity()
        {
            Assert.AreEqual("12.450", Fmt.Number(12450, NumberStyle.Full, Lang.Vi));
            Assert.AreEqual("1.240.000", Fmt.Number(1240000, NumberStyle.Full, Lang.Vi));
            Assert.AreEqual("×12", Fmt.Number(12, NumberStyle.Quantity, Lang.Vi));
            Assert.AreEqual("×12,4K", Fmt.Number(12450, NumberStyle.Quantity, Lang.Vi));
        }

        [TestCase(40.0, "40%")]
        [TestCase(12.5, "12,5%")]
        [TestCase(50.0, "50%")]
        public void Percent_vi(double v, string expected)
        {
            Assert.AreEqual(expected, Fmt.Percent(v, Lang.Vi));
        }

        [TestCase(86400 + 4 * 3600 + 59, "1n 4g")]
        [TestCase(4 * 3600 + 12 * 60, "4g 12p")]
        [TestCase(12 * 60 + 5, "12:05")]
        [TestCase(0, "00:00")]
        [TestCase(-30, "00:00")]
        public void Countdown_vi(long s, string expected)
        {
            Assert.AreEqual(expected, Fmt.Countdown(s, Lang.Vi));
        }

        [Test]
        public void Countdown_en()
        {
            Assert.AreEqual("4h 12m", Fmt.Countdown(4 * 3600 + 12 * 60, Lang.En));
        }
    }
}
