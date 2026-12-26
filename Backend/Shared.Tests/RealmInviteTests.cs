using System;
using WingsToLight.Core.Net;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public sealed class RealmInviteTests
    {
        static readonly string Token = new string('a', 64);

        [Test]
        public void Launch_selects_local_only_if_no_realm_config()
        {
            Assert.AreEqual(RealmLaunchMode.Local, RealmInvitePolicy.Select(null, null));
            Assert.AreEqual(RealmLaunchMode.Invalid, RealmInvitePolicy.Select(null, Token));
            Assert.AreEqual(RealmLaunchMode.Prompt, RealmInvitePolicy.Select("https://realm.example/", null));
            Assert.AreEqual(RealmLaunchMode.Prompt, RealmInvitePolicy.Select("https://realm.example/", "bad"));
            Assert.AreEqual(RealmLaunchMode.Ready, RealmInvitePolicy.Select("https://realm.example/", Token));
        }

        [TestCase("http://realm.example/")]
        [TestCase("https://user:pass@realm.example/")]
        [TestCase("https://realm.example/login")]
        [TestCase("https://realm.example/?token=wrong")]
        [TestCase("https://realm.example/#fragment")]
        [TestCase("http://127.0.0.1:0/")]
        [TestCase("https://realm.example/,http://bad.example/")]
        [TestCase("https://a.example/,https://b.example/,https://c.example/,https://d.example/,https://e.example/")]
        public void Invalid_origin_never_prompts_or_enters_local(string origin)
        {
            Assert.AreEqual(RealmLaunchMode.Invalid, RealmInvitePolicy.Select(origin, null));
            Assert.AreEqual(RealmLaunchMode.Invalid, RealmInvitePolicy.Select(origin, Token));
        }

        [Test]
        public void Token_accepts_exact_lowercase_hex_and_loopback_is_allowed()
        {
            Assert.IsFalse(RealmInvitePolicy.ValidToken(null));
            Assert.IsFalse(RealmInvitePolicy.ValidToken(Token.ToUpperInvariant()));
            Assert.IsFalse(RealmInvitePolicy.ValidToken(Token + "\n"));
            Assert.IsFalse(RealmInvitePolicy.ValidToken(new string('g', 64)));
            Assert.IsTrue(RealmInvitePolicy.ValidToken(Token));
            Assert.AreEqual(RealmLaunchMode.Prompt, RealmInvitePolicy.Select("http://127.0.0.1:2567/", null));
            Assert.AreEqual(RealmLaunchMode.Ready, RealmInvitePolicy.Select("http://[::1]:2567/,https://realm.example/", Token));
        }
    }
}
