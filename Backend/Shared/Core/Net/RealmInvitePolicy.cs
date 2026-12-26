using System;

namespace WingsToLight.Core.Net
{
    // Only the operator-configured Realm origins may receive an invite. An
    // absent/invalid invite on a configured Realm must not create a local island.
    public enum RealmLaunchMode { Local, Prompt, Ready, Invalid }

    public static class RealmInvitePolicy
    {
        public static bool ValidToken(string token)
        {
            if (token?.Length != 64) return false;
            foreach (char c in token)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return false;
            return true;
        }

        public static Uri Origin(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
                (endpoint.Scheme != Uri.UriSchemeHttps &&
                    !(endpoint.Scheme == Uri.UriSchemeHttp &&
                      (endpoint.Host == "127.0.0.1" || endpoint.Host == "[::1]"))) ||
                endpoint.Host.Length == 0 || endpoint.Port <= 0 || endpoint.AbsolutePath != "/" || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 ||
                endpoint.UserInfo.Length != 0)
                throw new ArgumentException("Invalid Realm origin");
            return endpoint;
        }

        public static EndpointList Endpoints(string url) => EndpointList.Parse(url, Origin);


        // The separate Alpha staging channel never admits loopback HTTP, even
        // on Editor. Only operator-configured HTTPS origins receive an invite.
        public static EndpointList StagingEndpoints(string value) => EndpointList.Parse(value, origin =>
        {
            var uri = Origin(origin);
            if (uri.Scheme != Uri.UriSchemeHttps || uri.IsLoopback || uri.HostNameType != UriHostNameType.Dns ||
                uri.Port != 443 || !uri.IdnHost.Contains(".") || uri.IdnHost.EndsWith(".", StringComparison.Ordinal) ||
                uri.IdnHost.EndsWith(".local", StringComparison.OrdinalIgnoreCase) ||
                uri.IdnHost.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Invalid staging HTTPS origin");
            return uri;
        });

        public static RealmLaunchMode Select(string url, string token)
        {
            if (string.IsNullOrEmpty(url))
                return string.IsNullOrEmpty(token) ? RealmLaunchMode.Local : RealmLaunchMode.Invalid;
            try { Endpoints(url); }
            catch (ArgumentException) { return RealmLaunchMode.Invalid; }
            catch (UriFormatException) { return RealmLaunchMode.Invalid; }
            return ValidToken(token) ? RealmLaunchMode.Ready : RealmLaunchMode.Prompt;
        }
    }
}
