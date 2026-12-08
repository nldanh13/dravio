using System;
using System.Collections.Generic;

namespace Dravio.Core.Navigation
{
    /// <summary>Chuỗi điều hướng nội bộ <c>screen_id?k=v&amp;k2=v2</c> (UX01 §3.2, H01 §6).</summary>
    public sealed class DeepLink
    {
        public string ScreenId { get; }
        public IReadOnlyDictionary<string, string> Args { get; }

        public DeepLink(string screenId, IReadOnlyDictionary<string, string> args = null)
        {
            if (string.IsNullOrEmpty(screenId)) throw new ArgumentException("screen_id rỗng", nameof(screenId));
            ScreenId = screenId;
            Args = args ?? new Dictionary<string, string>();
        }

        public string Arg(string key) => Args.TryGetValue(key, out var v) ? v : null;

        public static DeepLink Parse(string link)
        {
            if (string.IsNullOrWhiteSpace(link)) throw new ArgumentException("deeplink rỗng", nameof(link));
            int q = link.IndexOf('?');
            string id = q < 0 ? link : link.Substring(0, q);
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            if (q >= 0)
            {
                foreach (var pair in link.Substring(q + 1).Split('&'))
                {
                    if (pair.Length == 0) continue;
                    int eq = pair.IndexOf('=');
                    if (eq < 0) args[Uri.UnescapeDataString(pair)] = "";
                    else args[Uri.UnescapeDataString(pair.Substring(0, eq))] = Uri.UnescapeDataString(pair.Substring(eq + 1));
                }
            }
            return new DeepLink(id, args);
        }

        public override string ToString()
        {
            if (Args.Count == 0) return ScreenId;
            var parts = new List<string>();
            foreach (var kv in Args) parts.Add(Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value));
            return ScreenId + "?" + string.Join("&", parts);
        }
    }
}
