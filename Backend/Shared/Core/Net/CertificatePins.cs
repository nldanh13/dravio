using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace WingsToLight.Core.Net
{
    // SPKI pinning with rotation. A pin set must hold at least two distinct
    // SHA-256 SPKI pins (the live key and a backup key kept offline), so a
    // certificate renewal or an emergency key change never locks every player
    // out. Pins are checked in addition to, never instead of, normal chain
    // validation. After `expiresUtc` the set stops pinning (system trust only)
    // so an old build that was never updated still connects.
    public sealed class CertificatePins
    {
        readonly HashSet<string> _pins;
        readonly DateTime _expiresUtc;

        public CertificatePins(IEnumerable<string> pins, DateTime expiresUtc)
        {
            if (pins == null || expiresUtc.Kind != DateTimeKind.Utc) throw new ArgumentException("Invalid pin set");
            _pins = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pin in pins)
            {
                byte[] raw;
                try { raw = Convert.FromBase64String(pin ?? ""); }
                catch (FormatException) { throw new ArgumentException("Invalid pin"); }
                if (raw.Length != 32) throw new ArgumentException("Invalid pin");
                _pins.Add(pin);
            }
            if (_pins.Count < 2) throw new ArgumentException("A backup pin is required");
            _expiresUtc = expiresUtc;
        }

        // WINGS_REALM_PINS="pinA,pinB", WINGS_REALM_PINS_EXPIRE="2027-06-30".
        // A mobile build bakes the same two values in at build time.
        public static CertificatePins Parse(string pins, string expires)
        {
            if (string.IsNullOrEmpty(pins)) return null;
            if (!DateTime.TryParseExact(expires, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at))
                throw new ArgumentException("Pin set needs an expiry date");
            return new CertificatePins(pins.Split(','), DateTime.SpecifyKind(at, DateTimeKind.Utc));
        }

        public static CertificatePins FromEnvironment() => Parse(
            Environment.GetEnvironmentVariable("WINGS_REALM_PINS"),
            Environment.GetEnvironmentVariable("WINGS_REALM_PINS_EXPIRE"));

        public bool Active(DateTime nowUtc) => nowUtc < _expiresUtc;

        public bool Validate(X509Certificate2 leaf, X509Chain chain, SslPolicyErrors errors, DateTime nowUtc)
        {
            if (errors != SslPolicyErrors.None || leaf == null) return false;
            if (!Active(nowUtc)) return true;
            if (Matches(leaf)) return true;
            if (chain != null)
                foreach (var element in chain.ChainElements)
                    if (Matches(element.Certificate)) return true;
            return false;
        }

        // Callback shape for HttpClientHandler and ClientWebSocketOptions.
        public bool Callback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            var leaf = certificate as X509Certificate2 ?? (certificate == null ? null : new X509Certificate2(certificate));
            return Validate(leaf, chain, errors, DateTime.UtcNow);
        }

        bool Matches(X509Certificate2 certificate)
        {
            var spki = SubjectPublicKeyInfo(certificate.RawData);
            if (spki == null) return false;
            using (var sha = SHA256.Create()) return _pins.Contains(Convert.ToBase64String(sha.ComputeHash(spki)));
        }

        public static string PinOf(X509Certificate2 certificate)
        {
            var spki = SubjectPublicKeyInfo(certificate.RawData) ?? throw new ArgumentException("No SPKI");
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(spki));
        }

        // Certificate ::= SEQUENCE { tbsCertificate SEQUENCE { [0] version OPTIONAL,
        // serial, signature, issuer, validity, subject, subjectPublicKeyInfo, ... } }
        // netstandard2.1 has no ExportSubjectPublicKeyInfo, so walk the DER.
        static byte[] SubjectPublicKeyInfo(byte[] der)
        {
            int pos = 0;
            if (!Enter(der, ref pos, 0x30, out _) || !Enter(der, ref pos, 0x30, out _)) return null;
            if (pos < der.Length && der[pos] == 0xA0 && !Skip(der, ref pos)) return null;
            for (int i = 0; i < 5; i++) if (!Skip(der, ref pos)) return null;
            int start = pos;
            if (!Enter(der, ref pos, 0x30, out int length)) return null;
            int end = pos + length;
            if (end > der.Length) return null;
            var spki = new byte[end - start];
            Buffer.BlockCopy(der, start, spki, 0, spki.Length);
            return spki;
        }

        static bool Header(byte[] der, ref int pos, out int length)
        {
            length = 0;
            if (pos + 2 > der.Length) return false;
            pos++;
            int first = der[pos++];
            if (first < 0x80) { length = first; return true; }
            int count = first & 0x7F;
            if (count < 1 || count > 3 || pos + count > der.Length) return false;
            for (int i = 0; i < count; i++) length = (length << 8) | der[pos++];
            return true;
        }

        static bool Enter(byte[] der, ref int pos, byte tag, out int length)
        {
            length = 0;
            return pos < der.Length && der[pos] == tag && Header(der, ref pos, out length) && pos + length <= der.Length;
        }

        static bool Skip(byte[] der, ref int pos)
        {
            if (!Header(der, ref pos, out int length) || pos + length > der.Length) return false;
            pos += length;
            return true;
        }
    }
}
