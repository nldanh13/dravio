using System;
using System.Collections.Generic;
using System.Globalization;

namespace Dravio.Core.Patching
{
    public enum ResumeAction
    {
        /// <summary>206 with the exact Content-Range: append to the partial file.</summary>
        Append,
        /// <summary>200: the server ignored Range (or If-Range failed). Truncate and write from byte 0.</summary>
        Restart,
        /// <summary>416 for a partial already at full size: go straight to hash verification.</summary>
        Complete,
        /// <summary>Anything else: keep the partial, back off and retry the same range.</summary>
        Retry,
        /// <summary>Content-Range disagrees with the manifest: delete the partial and start over.</summary>
        Discard,
    }

    /// <summary>HTTP Range (RFC 9110 §14) decisions for one immutable patch file.</summary>
    public static class RangeResume
    {
        /// <summary>Headers for the next request. No Range header when nothing has been written yet.</summary>
        public static IReadOnlyDictionary<string, string> Headers(long partialLength, long expectedSize, string validator)
        {
            var headers = new Dictionary<string, string>(StringComparer.Ordinal);
            if (partialLength <= 0 || partialLength > expectedSize) return headers;
            headers["Range"] = "bytes=" + partialLength.ToString(CultureInfo.InvariantCulture) + "-";
            // A strong validator makes a changed object come back as 200 (restart)
            // instead of splicing two versions. Weak ETags are not valid for If-Range.
            if (!string.IsNullOrEmpty(validator) && !validator.StartsWith("W/", StringComparison.Ordinal))
                headers["If-Range"] = validator;
            return headers;
        }

        public static ResumeAction Classify(long status, string contentRange, long partialLength, long expectedSize)
        {
            if (status == 200) return ResumeAction.Restart;
            if (status == 206)
            {
                if (partialLength <= 0) return ResumeAction.Discard;
                if (!TryParse(contentRange, out var first, out var last, out var total)) return ResumeAction.Discard;
                return first == partialLength && last == expectedSize - 1 && total == expectedSize
                    ? ResumeAction.Append : ResumeAction.Discard;
            }
            if (status == 416)
            {
                if (partialLength == expectedSize && TryUnsatisfied(contentRange, out var size) && size == expectedSize)
                    return ResumeAction.Complete;
                return ResumeAction.Discard;
            }
            return ResumeAction.Retry;
        }

        // "bytes 100-199/200"
        public static bool TryParse(string value, out long first, out long last, out long total)
        {
            first = last = total = -1;
            if (value == null || !value.StartsWith("bytes ", StringComparison.Ordinal)) return false;
            var body = value.Substring(6);
            int dash = body.IndexOf('-'), slash = body.IndexOf('/');
            if (dash <= 0 || slash <= dash + 1) return false;
            return long.TryParse(body.Substring(0, dash), NumberStyles.None, CultureInfo.InvariantCulture, out first) &&
                   long.TryParse(body.Substring(dash + 1, slash - dash - 1), NumberStyles.None, CultureInfo.InvariantCulture, out last) &&
                   long.TryParse(body.Substring(slash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out total) &&
                   first <= last && last < total;
        }

        // "bytes */200"
        static bool TryUnsatisfied(string value, out long total)
        {
            total = -1;
            return value != null && value.StartsWith("bytes */", StringComparison.Ordinal) &&
                   long.TryParse(value.Substring(8), NumberStyles.None, CultureInfo.InvariantCulture, out total);
        }
    }

    /// <summary>
    /// Exponential backoff with jitter. A flaky network never resets bytes already on disk;
    /// attempts only count failures that made no progress, so a slow-but-moving link keeps going.
    /// </summary>
    public sealed class PatchRetry
    {
        public const int MaxStalledAttempts = 8;
        static readonly double[] Steps = { 1, 2, 4, 8, 15, 30 };
        readonly Func<double> _random;
        public int Stalled { get; private set; }

        public PatchRetry(Func<double> random01) { _random = random01 ?? (() => 0.5); }

        public bool Exhausted => Stalled >= MaxStalledAttempts;

        /// <summary>Seconds to wait before the next attempt.</summary>
        public double Fail(bool madeProgress)
        {
            Stalled = madeProgress ? 0 : Stalled + 1;
            double baseDelay = Steps[Math.Min(Math.Max(Stalled - 1, 0), Steps.Length - 1)];
            return baseDelay * (0.75 + 0.5 * _random());
        }

        public void Succeeded() => Stalled = 0;
    }

    public readonly struct StorageCheck
    {
        public readonly bool Ok;
        public readonly long Required, Free, Shortfall;
        public StorageCheck(bool ok, long required, long free, long shortfall) { Ok = ok; Required = required; Free = free; Shortfall = shortfall; }
    }

    /// <summary>Free-space test before writing or unpacking. Unknown free space (-1) never blocks; disk-full I/O errors still stop the job.</summary>
    public static class StorageBudget
    {
        public const long MinimumMargin = 64L * 1024 * 1024;

        public static long Required(IEnumerable<PatchBundle> pending, Func<PatchBundle, long> partialLength)
        {
            long need = 0;
            foreach (var b in pending)
            {
                long have = Math.Min(Math.Max(partialLength(b), 0), b.size);
                need += b.size - have + b.unpacked_size;
            }
            return need;
        }

        public static StorageCheck Check(long freeBytes, long required)
        {
            long margin = Math.Max(MinimumMargin, required / 10);
            long total = required + margin;
            if (required <= 0) return new StorageCheck(true, 0, freeBytes, 0);
            if (freeBytes < 0) return new StorageCheck(true, total, freeBytes, 0);
            return freeBytes >= total
                ? new StorageCheck(true, total, freeBytes, 0)
                : new StorageCheck(false, total, freeBytes, total - freeBytes);
        }
    }

    /// <summary>
    /// Progress counts verified files plus partial bytes already on disk, so the bar resumes where it
    /// stopped after a network drop or an app restart, instead of jumping back to 0%.
    /// </summary>
    public sealed class PatchProgress
    {
        readonly Dictionary<string, long> _done = new Dictionary<string, long>(StringComparer.Ordinal);
        readonly Dictionary<string, PatchBundle> _bundles = new Dictionary<string, PatchBundle>(StringComparer.Ordinal);
        readonly HashSet<string> _verified = new HashSet<string>(StringComparer.Ordinal);

        public PatchProgress(IEnumerable<PatchBundle> bundles)
        {
            foreach (var b in bundles) { _bundles[b.name] = b; _done[b.name] = 0; }
        }

        public void Written(string name, long bytesOnDisk)
        {
            if (!_bundles.TryGetValue(name, out var b) || _verified.Contains(name)) return;
            _done[name] = Math.Min(Math.Max(bytesOnDisk, 0), b.size);
        }

        public void Verified(string name)
        {
            if (!_bundles.TryGetValue(name, out var b)) return;
            _verified.Add(name);
            _done[name] = b.size;
        }

        public bool IsVerified(string name) => _verified.Contains(name);

        public long DoneBytes(string group = null) => Sum(group, true);
        public long TotalBytes(string group = null) => Sum(group, false);

        public double Fraction(string group = null)
        {
            long total = TotalBytes(group);
            return total == 0 ? 1 : (double)DoneBytes(group) / total;
        }

        /// <summary>The island can open once every boot file is verified; background files keep downloading.</summary>
        public bool Ready(string group)
        {
            foreach (var b in _bundles.Values)
                if (b.group == group && !_verified.Contains(b.name)) return false;
            return true;
        }

        public IEnumerable<PatchBundle> Pending()
        {
            // Boot files first, then background, each in manifest order.
            foreach (var g in new[] { PatchGroups.Boot, PatchGroups.Background })
                foreach (var b in _bundles.Values)
                    if (b.group == g && !_verified.Contains(b.name)) yield return b;
        }

        long Sum(string group, bool done)
        {
            long n = 0;
            foreach (var b in _bundles.Values)
                if (group == null || b.group == group) n += done ? _done[b.name] : b.size;
            return n;
        }
    }

    /// <summary>
    /// Verified patch files on disk, shared between the downloader (App) and the optional
    /// Addressables package, which maps a remote bundle id to this local path.
    /// </summary>
    public static class PatchedFiles
    {
        static readonly Dictionary<string, string> Local = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly object Gate = new object();

        public static void Register(string fileName, string absolutePath)
        {
            lock (Gate) Local[fileName] = absolutePath;
        }

        public static bool TryLocal(string fileName, out string path)
        {
            lock (Gate) return Local.TryGetValue(fileName ?? "", out path);
        }

        public static void Clear() { lock (Gate) Local.Clear(); }

        /// <summary>Last path segment of a remote id, without query. Null for anything that is not a plain file name.</summary>
        public static string FileName(string internalId)
        {
            if (string.IsNullOrEmpty(internalId)) return null;
            int q = internalId.IndexOfAny(new[] { '?', '#' });
            var path = q < 0 ? internalId : internalId.Substring(0, q);
            int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
            var name = path.Substring(slash + 1);
            return name.Length == 0 ? null : name;
        }
    }
}
