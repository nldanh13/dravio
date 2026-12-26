using System;
using WingsToLight.Core.Net;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class SessionSealTests
    {
        static readonly string Token = new string('0', 64), Nonce = "1111111111111111111111111111111111111111111111111111111111111111";

        [Test]
        public void Matches_server_vector_and_numbers_each_frame()
        {
            using var seal = new SessionSeal(Token, Nonce);
            // Same vector as Backend/Realm/test/defense.test.mjs.
            Assert.AreEqual("4ce2601ad41dce1196532165135d60df.{\"seq\":1,\"op\":\"refresh\"}", seal.Seal("{\"op\":\"refresh\"}"));
            StringAssert.EndsWith(".{\"seq\":2}", seal.Seal("{}"));
            StringAssert.Contains("{\"seq\":3,\"op\":\"watch\",\"x\":1", seal.Seal("{\"op\":\"watch\",\"x\":1,\"y\":2}"));
            Assert.AreEqual(3, seal.Sequence);
        }

        [Test]
        public void Different_nonce_gives_a_different_mac()
        {
            using var a = new SessionSeal(Token, Nonce);
            using var b = new SessionSeal(Token, Nonce.Replace('1', '2'));
            Assert.AreNotEqual(a.Seal("{\"op\":\"refresh\"}"), b.Seal("{\"op\":\"refresh\"}"));
        }

        [Test]
        public void Reads_only_the_exact_announcement()
        {
            Assert.IsTrue(SessionSeal.TryReadAnnouncement("{\"op\":\"seal\",\"nonce\":\"" + Nonce + "\"}", out var nonce));
            Assert.AreEqual(Nonce, nonce);
            Assert.IsFalse(SessionSeal.TryReadAnnouncement("{\"op\":\"state\",\"nonce\":\"" + Nonce + "\"}", out _));
            Assert.IsFalse(SessionSeal.TryReadAnnouncement("{\"op\":\"seal\",\"nonce\":\"" + Nonce.Substring(0, 63) + "A" + "\"}", out _));
            Assert.IsFalse(SessionSeal.TryReadAnnouncement("{\"op\":\"seal\",\"nonce\":\"" + Nonce + "\",\"x\":1}", out _));
            Assert.IsFalse(SessionSeal.TryReadAnnouncement(null, out _));
        }

        [Test]
        public void Rejects_bad_input()
        {
            Assert.Throws<ArgumentException>(() => new SessionSeal("xyz", Nonce));
            Assert.Throws<ArgumentException>(() => new SessionSeal(Token, "short"));
            using var seal = new SessionSeal(Token, Nonce);
            Assert.Throws<ArgumentException>(() => seal.Seal("[1]"));
        }
    }
}
