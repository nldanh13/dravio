using System;
using System.Text.RegularExpressions;

namespace Dravio.Core.Navigation
{
    /// <summary>
    /// Friend invite routed to one realm (STOREFRONT-CPP-CSL.md §3). The code is a routing token,
    /// not a credential: it never signs in, never grants items and is single-use on the server.
    /// Format: <c>realm_id.secret</c>, where realm_id matches the Realm host's DRAVIO_REALM_ID and
    /// secret is 26 lowercase base32 characters (130 random bits).
    /// </summary>
    public sealed class InviteLink
    {
        static readonly Regex Code = new Regex("^([a-z0-9][a-z0-9_-]{0,47})\\.([a-z2-7]{26})$", RegexOptions.CultureInvariant);
        public const string Scheme = "dravio";
        public const string ReferrerKey = "dravio_invite";

        public string RealmId { get; }
        public string Value { get; }

        InviteLink(string realm, string value) { RealmId = realm; Value = value; }

        public static bool TryCode(string raw, out InviteLink invite)
        {
            invite = null;
            if (raw == null) return false;
            var code = raw.Trim().ToLowerInvariant();
            var m = Code.Match(code);
            if (!m.Success) return false;
            invite = new InviteLink(m.Groups[1].Value, code);
            return true;
        }

        /// <summary>
        /// Accepts <c>https://{approvedHost}/i/{code}</c> (Universal Link / App Link) and
        /// <c>dravio://invite?code={code}</c>. Any other host, scheme, port or credentials is rejected.
        /// </summary>
        public static bool TryUrl(string url, string approvedHost, out InviteLink invite)
        {
            invite = null;
            if (string.IsNullOrEmpty(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.UserInfo.Length != 0)
                return false;
            if (uri.Scheme == Uri.UriSchemeHttps)
            {
                if (string.IsNullOrEmpty(approvedHost) || !uri.IsDefaultPort ||
                    !string.Equals(uri.Host, approvedHost, StringComparison.OrdinalIgnoreCase)) return false;
                var path = uri.AbsolutePath;
                if (!path.StartsWith("/i/", StringComparison.Ordinal)) return false;
                var tail = path.Substring(3).TrimEnd('/');
                return tail.IndexOf('/') < 0 && TryCode(Uri.UnescapeDataString(tail), out invite);
            }
            if (uri.Scheme == Scheme && uri.Host == "invite")
                return TryQuery(uri.Query, "code", out invite);
            return false;
        }

        /// <summary>Google Play Install Referrer string, e.g. <c>utm_source=invite&amp;dravio_invite=s1.abc…</c>.</summary>
        public static bool TryReferrer(string referrer, out InviteLink invite) => TryQuery(referrer, ReferrerKey, out invite);

        static bool TryQuery(string query, string key, out InviteLink invite)
        {
            invite = null;
            if (string.IsNullOrEmpty(query)) return false;
            if (query.StartsWith("?", StringComparison.Ordinal)) query = query.Substring(1);
            InviteLink found = null;
            foreach (var pair in query.Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string k, v;
                try { k = Uri.UnescapeDataString(pair.Substring(0, eq)); v = Uri.UnescapeDataString(pair.Substring(eq + 1)); }
                catch (UriFormatException) { return false; }
                if (k != key) continue;
                // Two different codes in one link is ambiguous: ignore both.
                if (found != null || !TryCode(v, out found)) return false;
            }
            invite = found;
            return found != null;
        }

        public string Url(string host) => "https://" + host + "/i/" + Value;

        public override string ToString() => Value;
    }
}
