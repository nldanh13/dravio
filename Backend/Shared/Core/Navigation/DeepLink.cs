using System;
using System.Collections.Generic;

namespace WingsToLight.Core.Navigation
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

        // The colon separates the kind from an opaque instance ID. Preserve
        // reserved characters in the ID when generating the destination.
        public bool TryIslandFocus(out string kind, out string id)
        {
            kind = id = null;
            if (ScreenId != "island") return false;
            var focus = Arg("focus");
            if (string.IsNullOrWhiteSpace(focus)) return false;
            int split = focus.IndexOf(':');
            if (split <= 0 || split == focus.Length - 1) return false;
            var k = focus.Substring(0, split);
            var target = focus.Substring(split + 1);
            if ((k != "building" && k != "job" && k != "dragon") ||
                string.IsNullOrWhiteSpace(target)) return false;
            kind = k; id = target;
            return true;
        }

        public static string IslandFocus(string kind, string id) =>
            new DeepLink("island", new Dictionary<string, string> { { "focus", kind + ":" + id } }).ToString();

        public static string Destination(string screen, string id) =>
            new DeepLink(screen, new Dictionary<string, string> { { "id", id } }).ToString();

        public override string ToString()
        {
            if (Args.Count == 0) return ScreenId;
            var parts = new List<string>();
            foreach (var kv in Args) parts.Add(Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value));
            return ScreenId + "?" + string.Join("&", parts);
        }
    }
}
