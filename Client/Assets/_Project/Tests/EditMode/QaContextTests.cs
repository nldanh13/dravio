using Dravio.Core.Network;
using NUnit.Framework;

namespace Dravio.Tests
{
    public class QaContextTests
    {
        [Test]
        public void RedactHidesTokensAndLongSecrets()
        {
            Assert.AreEqual("connect token=*** ok", QaContext.Redact("connect token=abc123 ok"));
            Assert.AreEqual("Authorization=***", QaContext.Redact("Authorization: Bearer xyz"));
            Assert.AreEqual("seal ***", QaContext.Redact("seal " + new string('A', 44)));
            Assert.AreEqual("call *** done", QaContext.Redact("call bearer abc done"));
        }

        [Test]
        public void RedactKeepsOrdinaryLines()
        {
            const string line = "[Dravio] Harvest BLD_003 done in 120 ms, request 3f2a9c1e";
            Assert.AreEqual(line, QaContext.Redact(line));
            Assert.AreEqual("token expired", QaContext.Redact("token expired"));
            Assert.IsNull(QaContext.Redact(null));
        }
    }
}
