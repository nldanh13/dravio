using System.Linq;
using System.Text.RegularExpressions;
using Dravio.Core.Text;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class LocTests
    {
        [Test]
        public void Every_key_has_vi_and_en_with_same_placeholders()
        {
            var ph = new Regex(@"\{[a-z_]+\}");
            foreach (var key in Loc.Keys)
            {
                string vi = Loc.Get(key, Lang.Vi), en = Loc.Get(key, Lang.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(vi), key + " thiếu vi");
                Assert.IsFalse(string.IsNullOrWhiteSpace(en), key + " thiếu en");
                var a = ph.Matches(vi).Cast<Match>().Select(m => m.Value).OrderBy(x => x);
                var b = ph.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(x => x);
                CollectionAssert.AreEqual(a.ToArray(), b.ToArray(), key + ": tham số vi/en khác nhau");
            }
        }

        [Test]
        public void Missing_key_returns_key_itself()
        {
            Assert.AreEqual("ui.khong_co", Loc.Get("ui.khong_co", Lang.Vi));
        }
    }
}
