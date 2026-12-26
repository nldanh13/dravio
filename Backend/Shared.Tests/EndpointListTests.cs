using System;
using System.Linq;
using WingsToLight.Core.Net;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class EndpointListTests
    {
        static Uri Https(string value)
        {
            var uri = new Uri(value, UriKind.Absolute);
            if (uri.Scheme != Uri.UriSchemeHttps) throw new ArgumentException("https only");
            return uri;
        }

        [Test]
        public void ParsesPrimaryAndFallbackInOrder()
        {
            var list = EndpointList.Parse(" https://a.example/ , https://b.example/,https://a.example/", Https);
            Assert.AreEqual(2, list.Count, "duplicates are dropped");
            CollectionAssert.AreEqual(new[] { "a.example", "b.example" }, list.Ordered().Select(u => u.Host).ToArray());
        }

        [Test]
        public void LastGoodOriginIsTriedFirst()
        {
            var list = EndpointList.Parse("https://a.example/,https://b.example/,https://c.example/", Https);
            list.MarkGood(new Uri("https://b.example/"));
            CollectionAssert.AreEqual(new[] { "b.example", "c.example", "a.example" },
                list.Ordered().Select(u => u.Host).ToArray());
            list.MarkGood(new Uri("https://unknown.example/"));
            Assert.AreEqual("b.example", list.Ordered().First().Host, "an unknown origin changes nothing");
        }

        [Test]
        public void RejectsInvalidOrTooManyOrigins()
        {
            Assert.Throws<ArgumentException>(() => EndpointList.Parse("", Https));
            Assert.Throws<ArgumentException>(() => EndpointList.Parse("https://a.example/,http://b.example/", Https));
            Assert.Throws<ArgumentException>(() => EndpointList.Parse(
                "https://a.example/,https://b.example/,https://c.example/,https://d.example/,https://e.example/", Https));
        }
    }
}
