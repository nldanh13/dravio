using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WingsToLight.Core.Net
{
    // Client half of Backend/Realm/seal.mjs. After `auth` the server announces
    // a per-connection nonce; every later command carries seq = previous + 1
    // and a 16-byte HMAC over its exact UTF-8 JSON, so a captured frame cannot
    // be replayed, reordered or edited. The key is derived, never transmitted.
    public sealed class SessionSeal : IDisposable
    {
        const string Label = "wings-seal-v1|";
        const int MacBytes = 16;
        readonly HMACSHA256 _mac;
        long _seq;

        public SessionSeal(string tokenHex, string nonce)
        {
            if (!IsHex(tokenHex, 64) || !IsHex(nonce, 64)) throw new ArgumentException("Invalid seal input");
            using (var derive = new HMACSHA256(FromHex(tokenHex)))
                _mac = new HMACSHA256(derive.ComputeHash(Encoding.UTF8.GetBytes(Label + nonce)));
        }

        public long Sequence => _seq;

        // `json` is one JSON object without a seq member, e.g. {"op":"refresh"}.
        // Not thread-safe: callers already serialize sends on one socket.
        public string Seal(string json)
        {
            if (json == null || json.Length < 2 || json[0] != '{' || json[json.Length - 1] != '}')
                throw new ArgumentException("Seal expects a JSON object");
            string seq = (++_seq).ToString(CultureInfo.InvariantCulture);
            string body = json.Length == 2 ? "{\"seq\":" + seq + "}" : "{\"seq\":" + seq + "," + json.Substring(1);
            return Hex(_mac.ComputeHash(Encoding.UTF8.GetBytes(body))) + "." + body;
        }

        // Server announcement, exactly as JSON.stringify({op:'seal',nonce}) writes it.
        public static bool TryReadAnnouncement(string line, out string nonce)
        {
            const string head = "{\"op\":\"seal\",\"nonce\":\"";
            nonce = null;
            if (line == null || line.Length != head.Length + 64 + 2 || !line.StartsWith(head, StringComparison.Ordinal) ||
                !line.EndsWith("\"}", StringComparison.Ordinal)) return false;
            string value = line.Substring(head.Length, 64);
            if (!IsHex(value, 64)) return false;
            nonce = value;
            return true;
        }

        public void Dispose() => _mac.Dispose();

        static bool IsHex(string s, int length)
        {
            if (s == null || s.Length != length) return false;
            foreach (char c in s)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }

        static byte[] FromHex(string s)
        {
            var bytes = new byte[s.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                bytes[i] = byte.Parse(s.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return bytes;
        }

        static string Hex(byte[] hash)
        {
            var text = new StringBuilder(MacBytes * 2);
            for (int i = 0; i < MacBytes; i++) text.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            return text.ToString();
        }
    }
}
