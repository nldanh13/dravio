using System;
using System.Security.Cryptography;
using System.Text;

namespace Dravio.Core.Network
{
    /// <summary>Non-secret, separately supplied Android configuration. This is
    /// an origin restriction, NOT proof a server is approved/deployed.
    /// Never parse Editor descriptors or auth keys from this class.</summary>
    public sealed class AndroidTransportConfiguration
    {
        public Uri ApiOrigin { get; }
        public Uri AuthOrigin { get; }
        public long ProtocolVersion => 1;
        public string VaultRealm
        {
            get
            {
                using var sha = SHA256.Create();
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(
                    "dravio:android:pending-v1:" + ApiOrigin.AbsoluteUri + "|" + AuthOrigin.AbsoluteUri)))
                    .Replace("-", "").ToLowerInvariant();
            }
        }
        AndroidTransportConfiguration(Uri api, Uri auth) { ApiOrigin = api; AuthOrigin = auth; }

        static Uri PublicHttpsOrigin(string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.HostNameType != UriHostNameType.Dns ||
                uri.IsLoopback || uri.UserInfo.Length != 0 || uri.Query.Length != 0 ||
                uri.Fragment.Length != 0 || uri.AbsolutePath != "/" || uri.Port != 443 ||
                !uri.IdnHost.Contains("."))
                throw new ArgumentException("Approved HTTPS origin required");
            string host = uri.IdnHost.TrimEnd('.').ToLowerInvariant();
            if (host.EndsWith(".local") || host.EndsWith(".localhost") || host.EndsWith(".internal") ||
                host.EndsWith(".invalid") || host.EndsWith(".test") || host.EndsWith(".example") ||
                host.EndsWith(".home.arpa") || host.Contains("fixture") || uri.IdnHost.EndsWith("."))
                throw new ArgumentException("Local/fixture origin not permitted");
            return uri;
        }

        public static AndroidTransportConfiguration FromApprovedOrigins(string apiOrigin, string authOrigin) =>
            new AndroidTransportConfiguration(PublicHttpsOrigin(apiOrigin), PublicHttpsOrigin(authOrigin));
    }
}
