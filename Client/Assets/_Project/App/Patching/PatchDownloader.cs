using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Dravio.Core;
using Dravio.Core.Patching;
using UnityEngine;
using UnityEngine.Networking;

namespace Dravio.App.Patching
{
    public sealed class PatchSource
    {
        public string ManifestUrl, ApprovedHost;
    }

    public static class PatchConfiguration
    {
        // No approved CDN (Cloudflare R2 custom domain) exists in CURRENT yet. Keep the shipped
        // source empty until the bucket, domain and content are reviewed; the game then runs
        // entirely from the base build exactly as before.
        static readonly PatchSource Approved = null;

        public static PatchSource Current()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Staging only: an https manifest on a host you control. Never shipped in release builds.
            var url = Environment.GetEnvironmentVariable("DRAVIO_PATCH_MANIFEST_URL");
            if (!string.IsNullOrEmpty(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
                return new PatchSource { ManifestUrl = url, ApprovedHost = uri.Host };
#endif
            return Approved;
        }
    }

    public enum PatchPhase { Idle, Manifest, Downloading, Verifying, Waiting, Offline, NeedSpace, Ready, Failed }

    /// <summary>
    /// Downloads content-addressed bundles from the CDN into persistentDataPath with HTTP Range
    /// resume, checks free space before writing, verifies SHA-256 and registers each verified file
    /// in <see cref="PatchedFiles"/>. Boot files come first; background files keep downloading
    /// while the player is already in the tutorial. MOBILE-PATCHING-LIFECYCLE.md §2–3.
    /// </summary>
    public sealed class PatchDownloader : MonoBehaviour
    {
        const string IndexName = "verified.txt";
        PatchSource _source;
        AppLifecycle _lifecycle;
        PatchManifest _manifest;
        string _root;
        readonly Dictionary<string, string> _verified = new Dictionary<string, string>(StringComparer.Ordinal);
        UnityWebRequest _active;
        bool _spaceRetry;

        public PatchPhase Phase { get; private set; }
        public PatchProgress Progress { get; private set; }
        public StorageCheck Space { get; private set; }
        public string Error { get; private set; }
        public bool BootReady => Progress != null && Progress.Ready(PatchGroups.Boot);
        public event Action Changed;

        public static PatchDownloader Attach(GameObject host, AppLifecycle lifecycle)
        {
            var source = PatchConfiguration.Current();
            if (source == null) return null;
            var d = host.AddComponent<PatchDownloader>();
            d._source = source;
            d._lifecycle = lifecycle;
            if (lifecycle != null) lifecycle.Changed += d.OnPresence;
            d.StartCoroutine(d.Run());
            return d;
        }

        /// <summary>Player freed storage and tapped "Thử lại".</summary>
        public void RetrySpace() => _spaceRetry = true;

        void OnDestroy()
        {
            if (_lifecycle != null) _lifecycle.Changed -= OnPresence;
            _active?.Abort();
        }

        // Abort cleanly before the OS freezes us; the partial file stays and resumes later.
        void OnPresence(AppPresence p)
        {
            if (p == AppPresence.Background) _active?.Abort();
        }

        void Set(PatchPhase phase, string error = null)
        {
            Phase = phase;
            Error = error;
            Changed?.Invoke();
        }

        bool Foreground => _lifecycle == null || _lifecycle.Presence != AppPresence.Background;

        IEnumerator Run()
        {
            var retry = new PatchRetry(() => UnityEngine.Random.value);
            while (_manifest == null)
            {
                Set(PatchPhase.Manifest);
                yield return FetchManifest();
                if (_manifest != null) break;
                if (Phase == PatchPhase.Failed) yield break;
                yield return Wait(retry.Fail(false));
            }

            _root = Path.Combine(Application.persistentDataPath, "Patch", _manifest.content_version);
            Directory.CreateDirectory(_root);
#if UNITY_IOS && !UNITY_EDITOR
            // Re-downloadable content must not count against the player's iCloud backup.
            UnityEngine.iOS.Device.SetNoBackupFlag(_root);
#endif
            LoadIndex();
            Progress = new PatchProgress(_manifest.bundles);
            foreach (var b in _manifest.bundles)
            {
                if (_verified.TryGetValue(b.name, out var sha) && sha == b.sha256 && Length(Final(b)) == b.size)
                {
                    Progress.Verified(b.name);
                    PatchedFiles.Register(b.name, Final(b));
                }
                else Progress.Written(b.name, Length(Part(b)));
            }
            Changed?.Invoke();

            foreach (var bundle in new List<PatchBundle>(Progress.Pending()))
            {
                retry.Succeeded();
                while (!Progress.IsVerified(bundle.name))
                {
                    yield return EnsureSpace();
                    while (!Foreground) yield return null;
                    if (Application.internetReachability == NetworkReachability.NotReachable)
                    {
                        Set(PatchPhase.Offline);
                        yield return new WaitForSecondsRealtime(2);
                        continue;
                    }
                    long before = Length(Part(bundle));
                    bool ok = false;
                    yield return Fetch(bundle, r => ok = r);
                    if (ok) { retry.Succeeded(); continue; }
                    if (Phase == PatchPhase.NeedSpace) continue;
                    if (retry.Exhausted) { Set(PatchPhase.Failed, "network"); yield break; }
                    Set(PatchPhase.Waiting);
                    yield return Wait(retry.Fail(Length(Part(bundle)) > before));
                }
            }
            Set(PatchPhase.Ready);
            DeleteOtherVersions();
        }

        IEnumerator FetchManifest()
        {
            using var req = UnityWebRequest.Get(_source.ManifestUrl);
            req.timeout = 15;
            req.SetRequestHeader("Cache-Control", "no-cache");
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;
            try
            {
                var m = JsonUtility.FromJson<PatchManifest>(req.downloadHandler.text);
                PatchManifestRules.Validate(m, _source.ApprovedHost);
                _manifest = m;
            }
            catch (Exception e) when (e is PatchManifestError || e is ArgumentException)
            {
                // A bad manifest is a release mistake, not a network blip. Keep playing the base build.
                Set(PatchPhase.Failed, "manifest");
            }
        }

        IEnumerator EnsureSpace()
        {
            for (;;)
            {
                long required = StorageBudget.Required(Progress.Pending(), b => Length(Part(b)));
                Space = StorageBudget.Check(FreeSpace.Bytes(_root), required);
                if (Space.Ok) yield break;
                Set(PatchPhase.NeedSpace);
                _spaceRetry = false;
                float until = Time.realtimeSinceStartup + 10;
                while (!_spaceRetry && Time.realtimeSinceStartup < until) yield return null;
            }
        }

        IEnumerator Fetch(PatchBundle bundle, Action<bool> done)
        {
            string part = Part(bundle);
            long have = Length(part);
            if (have > bundle.size) { File.Delete(part); have = 0; }
            if (have < bundle.size)
            {
                Set(PatchPhase.Downloading);
                var handler = new ResumableFileHandler(part, have, bundle.size, Progress, bundle.name);
                using (var req = new UnityWebRequest(PatchManifestRules.Url(_manifest, bundle), UnityWebRequest.kHttpVerbGET, handler, null))
                {
                    handler.Bind(req);
                    foreach (var h in RangeResume.Headers(have, bundle.size, ReadValidator(bundle)))
                        req.SetRequestHeader(h.Key, h.Value);
                    _active = req;
                    yield return req.SendWebRequest();
                    _active = null;
                    handler.Close();
                    if (handler.Validator != null) WriteValidator(bundle, handler.Validator);
                    var action = handler.Action ?? RangeResume.Classify(req.responseCode, req.GetResponseHeader("Content-Range"), have, bundle.size);
                    if (handler.DiskFull) { Set(PatchPhase.NeedSpace); done(false); yield break; }
                    if (action == ResumeAction.Discard)
                    {
                        File.Delete(part);
                        Progress.Written(bundle.name, 0);
                        done(false);
                        yield break;
                    }
                    if (action == ResumeAction.Retry || Length(part) != bundle.size) { done(false); yield break; }
                }
            }

            Set(PatchPhase.Verifying);
            var hash = Task.Run(() => Sha256(part));
            while (!hash.IsCompleted) yield return null;
            if (hash.IsFaulted || hash.Result != bundle.sha256)
            {
                File.Delete(part);
                Progress.Written(bundle.name, 0);
                done(false);
                yield break;
            }
            string final = Final(bundle);
            if (File.Exists(final)) File.Delete(final);
            File.Move(part, final);
            File.Delete(part + ".etag");
            _verified[bundle.name] = bundle.sha256;
            File.AppendAllText(Path.Combine(_root, IndexName), bundle.name + " " + bundle.sha256 + "\n");
            Progress.Verified(bundle.name);
            PatchedFiles.Register(bundle.name, final);
            Changed?.Invoke();
            done(true);
        }

        static IEnumerator Wait(double seconds)
        {
            yield return new WaitForSecondsRealtime((float)seconds);
        }

        string Final(PatchBundle b) => Path.Combine(_root, b.name);
        string Part(PatchBundle b) => Path.Combine(_root, b.name + ".part");
        static long Length(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;

        string ReadValidator(PatchBundle b)
        {
            try { var p = Part(b) + ".etag"; return File.Exists(p) ? File.ReadAllText(p).Trim() : null; }
            catch (IOException) { return null; }
        }

        void WriteValidator(PatchBundle b, string etag)
        {
            try { File.WriteAllText(Part(b) + ".etag", etag); } catch (IOException) { }
        }

        void LoadIndex()
        {
            var path = Path.Combine(_root, IndexName);
            if (!File.Exists(path)) return;
            foreach (var line in File.ReadAllLines(path))
            {
                int space = line.IndexOf(' ');
                if (space > 0) _verified[line.Substring(0, space)] = line.Substring(space + 1).Trim();
            }
        }

        static string Sha256(string path)
        {
            using var sha = SHA256.Create();
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            var bytes = sha.ComputeHash(file);
            var hex = new System.Text.StringBuilder(64);
            foreach (var b in bytes) hex.Append(b.ToString("x2"));
            return hex.ToString();
        }

        // Only after the current version is complete, so a failed update never strands the player.
        void DeleteOtherVersions()
        {
            try
            {
                var parent = Path.GetDirectoryName(_root);
                foreach (var dir in Directory.GetDirectories(parent))
                    if (!string.Equals(Path.GetFullPath(dir), Path.GetFullPath(_root), StringComparison.Ordinal))
                        Directory.Delete(dir, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Streams the body to the partial file. The decision to append or truncate is taken once the
    /// status line and Content-Range are known, so a server that ignores Range can never splice
    /// a full body onto an existing partial.
    /// </summary>
    sealed class ResumableFileHandler : DownloadHandlerScript
    {
        readonly string _path, _name;
        readonly long _start, _size;
        readonly PatchProgress _progress;
        UnityWebRequest _request;
        FileStream _file;
        long _onDisk;
        int _sinceFlush;

        public ResumeAction? Action { get; private set; }
        public bool DiskFull { get; private set; }
        public string Validator { get; private set; }

        public ResumableFileHandler(string path, long start, long size, PatchProgress progress, string name) : base(new byte[64 * 1024])
        {
            _path = path; _start = start; _size = size; _progress = progress; _name = name; _onDisk = start;
        }

        public void Bind(UnityWebRequest request) => _request = request;

        protected override bool ReceiveData(byte[] data, int length)
        {
            if (data == null || length <= 0) return true;
            if (Action == null)
            {
                Action = RangeResume.Classify(_request.responseCode, _request.GetResponseHeader("Content-Range"), _start, _size);
                Validator = _request.GetResponseHeader("ETag");
                try
                {
                    if (Action == ResumeAction.Append) _file = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.None, 1 << 16);
                    else if (Action == ResumeAction.Restart) { _file = new FileStream(_path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16); _onDisk = 0; }
                    else return false;
                }
                catch (IOException) { DiskFull = true; return false; }
            }
            if (_file == null) return false;
            if (_onDisk + length > _size) { Action = ResumeAction.Discard; return false; }
            try
            {
                _file.Write(data, 0, length);
                _onDisk += length;
                // Flush every ~1 MiB so an OS kill loses at most that much progress.
                if ((_sinceFlush += length) >= 1 << 20) { _file.Flush(true); _sinceFlush = 0; }
            }
            catch (IOException) { DiskFull = true; return false; }
            _progress.Written(_name, _onDisk);
            return true;
        }

        public void Close()
        {
            if (_file == null) return;
            try { _file.Flush(true); } catch (IOException) { DiskFull = true; }
            _file.Dispose();
            _file = null;
        }
    }
}
