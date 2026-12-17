using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    public sealed class EditorConnection
    {
        public Uri Api { get; }
        public Uri Auth { get; }
        public long Config { get; }
        internal string Key { get; }
        internal string Email { get; }
        internal string Password { get; }
        public string ApprovedName { get; }
        // Optional, written only by run-local.sh --serve-pve: the loopback stack
        // serves ENGINE_V1 battle.resolve and the fixture replay read.
        public bool PveEngine { get; }
        // Only new loopback fixtures explicitly advertise the atomic harvest.
        public bool SupportsCollectAll { get; }
        public bool SupportsHatch { get; }

        static FormatException Invalid() => new FormatException("Invalid disposable Editor connection");
        static string Text(JsonElement e, string k)
        {
            if (!e.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.String)
                throw Invalid();
            var s = v.GetString()!;
            if (s.Length == 0 || s.Length > 8192) throw Invalid();
            return s;
        }

        internal static Uri Origin(string text, bool auth)
        {
            if (!Uri.TryCreate(text, UriKind.Absolute, out var u) || u.Scheme != "http" ||
                u.UserInfo != "" || u.Query != "" || u.Fragment != "" ||
                u.AbsolutePath != (auth ? "/auth/v1" : "/") ||
                (u.Host != "127.0.0.1" && !(auth && (u.Host == "localhost" || u.Host == "[::1]"))))
                throw Invalid();
            return u;
        }

        internal static bool PublicKey(string key)
        {
            if (key.Length > 8192) return false;
            if (Regex.IsMatch(key, @"\Asb_publishable_[A-Za-z0-9_-]+\z")) return true;
            if (!Regex.IsMatch(key, @"\A[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\z")) return false;
            try
            {
                var part = key.Split('.')[1].Replace('-', '+').Replace('_', '/');
                var json = SliceCodec.Raw(Convert.FromBase64String(part.PadRight((part.Length + 3) / 4 * 4, '=')));
                return Text(json, "role") == "anon";
            }
            catch (FormatException) { return false; }
        }

        EditorConnection(JsonElement e)
        {
            string[] keys = { "scope", "api_base", "auth_base", "auth_public_key", "email",
                "password", "approved_name", "protocol_version", "config_version" };
            bool pve = e.TryGetProperty("pve_engine", out var engine);
            if (pve && (engine.ValueKind != JsonValueKind.String || engine.GetString() != "ENGINE_V1")) throw Invalid();
            bool collectAll = e.TryGetProperty("collect_all", out var harvest);
            if (collectAll && harvest.ValueKind != JsonValueKind.True) throw Invalid();
            bool hatch = e.TryGetProperty("supports_hatch", out var hatchCapability);
            if (hatch && hatchCapability.ValueKind != JsonValueKind.True) throw Invalid();
            if (e.EnumerateObject().Count() != keys.Length + (pve ? 1 : 0) + (collectAll ? 1 : 0) + (hatch ? 1 : 0) ||
                keys.Any(k => !e.TryGetProperty(k, out _)) ||
                Text(e, "scope") != "disposable_editor_only" ||
                !e.GetProperty("protocol_version").TryGetInt64(out var protocol) || protocol != 1 ||
                !e.GetProperty("config_version").TryGetInt64(out var config) || config < 1 ||
                config > Dravio.Core.Network.SessionBarrier.MaxWireInteger) throw Invalid();
            Config = config;
            PveEngine = pve;
            SupportsCollectAll = collectAll;
            SupportsHatch = hatch;
            Api = Origin(Text(e, "api_base"), false);
            Auth = Origin(Text(e, "auth_base"), true);
            Key = Text(e, "auth_public_key");
            Email = Text(e, "email");
            Password = Text(e, "password");
            ApprovedName = Text(e, "approved_name");
            if (!PublicKey(Key) || !Regex.IsMatch(Email, @"\Atutorial-[0-9a-f-]+@example\.invalid\z") ||
                Email.Length > 254 || Password.Length > 256 || ApprovedName.Length > 16)
                throw Invalid();
        }

        public static EditorConnection Parse(byte[] raw) => new EditorConnection(SliceCodec.Raw(raw));

        public static EditorConnection Load(string path, string repository)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) throw Invalid();
            string full = Path.GetFullPath(path);
            string root = Path.GetFullPath(repository).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            // Descriptor is never an asset, a repo file, or a symbolic/reparse alias.
            if (Path.GetFileName(full) != "editor-connection.json" ||
                full.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw Invalid();
            for (string? current = full; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw Invalid();
            using var file = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length <= 0 || file.Length > 32768) throw Invalid();
            var raw = new byte[(int)file.Length];
            try
            {
                int offset = 0;
                while (offset < raw.Length)
                {
                    int n = file.Read(raw, offset, raw.Length - offset);
                    if (n == 0) throw Invalid();
                    offset += n;
                }
                if (file.ReadByte() != -1) throw Invalid();
                return Parse(raw);
            }
            finally { Array.Clear(raw, 0, raw.Length); }
        }
    }
}
