using System;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using WingsToLight.Core.Net;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class CertificatePinsTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);

        static X509Certificate2 Make(string name, bool rsa = false)
        {
            CertificateRequest request;
            if (rsa) request = new CertificateRequest("CN=" + name, RSA.Create(2048), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            else request = new CertificateRequest("CN=" + name, ECDsa.Create(ECCurve.NamedCurves.nistP256), HashAlgorithmName.SHA256);
            return request.CreateSelfSigned(Now.AddDays(-1), Now.AddDays(90));
        }

        static string OfflineBackupPin()
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(new byte[32]));
        }

        [Test]
        public void Pin_is_sha256_of_the_whole_spki()
        {
            foreach (bool rsa in new[] { false, true })
            {
                using var cert = Make("realm.wings.test", rsa);
#if NET5_0_OR_GREATER
                using var sha = SHA256.Create();
                Assert.AreEqual(Convert.ToBase64String(sha.ComputeHash(cert.PublicKey.ExportSubjectPublicKeyInfo())),
                    CertificatePins.PinOf(cert));
#else
                Assert.AreEqual(44, CertificatePins.PinOf(cert).Length);
#endif
            }
        }

        [Test]
        public void Live_or_backup_key_passes_and_a_stranger_fails()
        {
            using var live = Make("live");
            using var backup = Make("backup");
            using var stranger = Make("stranger");
            var pins = new CertificatePins(new[] { CertificatePins.PinOf(live), CertificatePins.PinOf(backup) }, Now.AddDays(180));
            Assert.IsTrue(pins.Validate(live, null, SslPolicyErrors.None, Now));
            Assert.IsTrue(pins.Validate(backup, null, SslPolicyErrors.None, Now), "rotation to the backup key keeps players online");
            Assert.IsFalse(pins.Validate(stranger, null, SslPolicyErrors.None, Now), "a proxy CA such as mitmproxy is refused");
            Assert.IsFalse(pins.Validate(live, null, SslPolicyErrors.RemoteCertificateChainErrors, Now), "pins never relax chain checks");
        }

        [Test]
        public void Expired_pin_set_falls_back_to_system_trust()
        {
            using var live = Make("live");
            using var stranger = Make("stranger");
            var pins = new CertificatePins(new[] { CertificatePins.PinOf(live), OfflineBackupPin() }, Now.AddDays(1));
            Assert.IsFalse(pins.Validate(stranger, null, SslPolicyErrors.None, Now));
            Assert.IsTrue(pins.Validate(stranger, null, SslPolicyErrors.None, Now.AddDays(2)));
            Assert.IsFalse(pins.Validate(stranger, null, SslPolicyErrors.RemoteCertificateNameMismatch, Now.AddDays(2)));
        }

        [Test]
        public void A_backup_pin_and_an_expiry_are_mandatory()
        {
            using var live = Make("live");
            string pin = CertificatePins.PinOf(live);
            Assert.Throws<ArgumentException>(() => new CertificatePins(new[] { pin }, Now));
            Assert.Throws<ArgumentException>(() => new CertificatePins(new[] { pin, pin }, Now), "duplicates do not count as a backup");
            Assert.Throws<ArgumentException>(() => new CertificatePins(new[] { pin, "bm90LWEtcGlu" }, Now));
            Assert.Throws<ArgumentException>(() => CertificatePins.Parse(pin + "," + OfflineBackupPin(), null));
            Assert.IsNull(CertificatePins.Parse(null, null));
            var parsed = CertificatePins.Parse(pin + "," + OfflineBackupPin(), "2027-06-30");
            Assert.IsTrue(parsed.Active(Now));
            Assert.IsFalse(parsed.Active(new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)));
        }
    }
}
