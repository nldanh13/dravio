using System;
using System.IO;
using System.Text.Json;

namespace WingsToLight.IslandServer
{
    // Kill switches chosen by the host (Backend/Realm/killswitch.mjs). The host
    // atomically replaces paused.json in this worker's private directory; the
    // worker re-reads it before every new command. A missing file means no
    // pause. An unreadable file pauses nothing new but keeps the last list, so
    // a torn write can never silently reopen a paused feature.
    internal sealed class FeaturePause
    {
        const int Limit = 4096;
        readonly string _path;
        string[] _prefixes = Array.Empty<string>();
        internal FeaturePause(string directory) => _path = Path.Combine(directory, "paused.json");

        internal bool Blocks(string endpoint)
        {
            Refresh();
            foreach (var p in _prefixes)
                if (endpoint.StartsWith(p, StringComparison.Ordinal)) return true;
            return false;
        }

        void Refresh()
        {
            byte[] bytes;
            try
            {
                var info = new FileInfo(_path);
                if (!info.Exists) { _prefixes = Array.Empty<string>(); return; }
                if (info.Length > Limit) return;
                bytes = File.ReadAllBytes(_path);
            }
            catch (IOException) { return; }
            try
            {
                using var doc = JsonDocument.Parse(bytes);
                var list = doc.RootElement.GetProperty("prefixes");
                var next = new string[list.GetArrayLength()];
                int i = 0;
                foreach (var item in list.EnumerateArray())
                {
                    var s = item.GetString();
                    if (string.IsNullOrEmpty(s)) return;
                    next[i++] = s;
                }
                _prefixes = next;
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException) { }
        }
    }
}
