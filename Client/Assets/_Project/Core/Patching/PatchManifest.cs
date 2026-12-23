using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Dravio.Core.Patching
{
    // Field-only envelope for Unity JsonUtility (see MOBILE-PATCHING-LIFECYCLE.md §2).
    // A manifest is data from the CDN, never trusted until Validate passes.
    [Serializable]
    public sealed class PatchManifest
    {
        public int schema;
        public string content_version;
        public string base_url;
        public PatchBundle[] bundles;
    }

    [Serializable]
    public sealed class PatchBundle
    {
        public string name;
        public long size;
        public string sha256;
        /// <summary>"boot": needed before the first island screen. "background": fetched while the tutorial plays.</summary>
        public string group;
        /// <summary>Bytes Unity's bundle cache may need after download (recompression/decompression). 0 when stored as-is.</summary>
        public long unpacked_size;
    }

    public static class PatchGroups
    {
        public const string Boot = "boot", Background = "background";
    }

    public sealed class PatchManifestError : Exception
    {
        public PatchManifestError(string message) : base(message) { }
    }

    public static class PatchManifestRules
    {
        public const int Schema = 1;
        public const int MaxBundles = 512;
        public const long MaxBundleBytes = 512L * 1024 * 1024;
        public const long MaxTotalBytes = 4L * 1024 * 1024 * 1024;
        static readonly Regex Name = new Regex("^[a-z0-9][a-z0-9_.-]{0,95}$", RegexOptions.CultureInvariant);
        static readonly Regex Sha = new Regex("^[a-f0-9]{64}$", RegexOptions.CultureInvariant);
        static readonly Regex Version = new Regex("^[a-z0-9][a-z0-9_.-]{0,47}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Fail closed: HTTPS only, the exact approved host, no path traversal, unique names,
        /// bounded sizes and SHA-256 for every file. Throws <see cref="PatchManifestError"/>.
        /// </summary>
        public static void Validate(PatchManifest m, string approvedHost)
        {
            if (m == null) throw new PatchManifestError("manifest missing");
            if (m.schema != Schema) throw new PatchManifestError("unsupported schema " + m.schema);
            if (m.content_version == null || !Version.IsMatch(m.content_version)) throw new PatchManifestError("content_version");
            if (string.IsNullOrEmpty(approvedHost)) throw new PatchManifestError("no approved host");
            if (!Uri.TryCreate(m.base_url, UriKind.Absolute, out var root) || root.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(root.Host, approvedHost, StringComparison.OrdinalIgnoreCase) ||
                !root.IsDefaultPort || root.UserInfo.Length != 0 || root.Query.Length != 0 || root.Fragment.Length != 0 ||
                !root.AbsolutePath.EndsWith("/", StringComparison.Ordinal))
                throw new PatchManifestError("base_url");
            if (m.bundles == null || m.bundles.Length == 0 || m.bundles.Length > MaxBundles) throw new PatchManifestError("bundles");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var b in m.bundles)
            {
                if (b == null || b.name == null || !Name.IsMatch(b.name) || b.name.Contains("..") || b.name.EndsWith(".part", StringComparison.Ordinal))
                    throw new PatchManifestError("bundle name");
                if (!seen.Add(b.name)) throw new PatchManifestError("duplicate " + b.name);
                if (b.size <= 0 || b.size > MaxBundleBytes) throw new PatchManifestError("size " + b.name);
                if (b.unpacked_size < 0 || b.unpacked_size > MaxBundleBytes * 2) throw new PatchManifestError("unpacked_size " + b.name);
                if (b.sha256 == null || !Sha.IsMatch(b.sha256)) throw new PatchManifestError("sha256 " + b.name);
                if (b.group != PatchGroups.Boot && b.group != PatchGroups.Background) throw new PatchManifestError("group " + b.name);
                total += b.size;
                if (total > MaxTotalBytes) throw new PatchManifestError("total size");
            }
        }

        /// <summary>Immutable, content-addressed URL. Caches never serve one version's bytes for another.</summary>
        public static string Url(PatchManifest m, PatchBundle b) => m.base_url + m.content_version + "/" + b.name;
    }
}
