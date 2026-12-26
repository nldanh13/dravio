using WingsToLight.Core.Navigation;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class NavigationTests
    {
        static DeepLink L(string s) => DeepLink.Parse(s);

        [Test]
        public void DeepLink_round_trip()
        {
            var l = DeepLink.Parse("island?focus=building%3ABLD_008");
            Assert.AreEqual("island", l.ScreenId);
            Assert.AreEqual("building:BLD_008", l.Arg("focus"));
            Assert.AreEqual("island?focus=building%3ABLD_008", l.ToString());
        }
    }
}
