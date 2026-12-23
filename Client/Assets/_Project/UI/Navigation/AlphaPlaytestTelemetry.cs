using Dravio.Domain.State;
using Dravio.Domain.Fixtures;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    // All IO, log subscription, sampling and export code is excluded from normal players.
    public sealed class AlphaPlaytestTelemetry : MonoBehaviour
    {
#if DRAVIO_ALPHA_PLAYTEST || UNITY_EDITOR
        readonly Dravio.Core.AlphaSession _session = new Dravio.Core.AlphaSession();
        readonly Dravio.Core.Media.BackgroundWriter _writer = new Dravio.Core.Media.BackgroundWriter();
        string _folder, _file;
        float _nextSave, _nextMemory;
        bool _paused, _focused = true, _skipFrame = true, _bound, _closed;
        int _startGc, _startMissing;
        int _pendingStage = -1;
        static AlphaPlaytestTelemetry _active;
        const int MaxSessions = 256, MaxSessionBytes = 16384;

        public static bool Enabled
        {
            get
            {
#if UNITY_EDITOR
                return System.Environment.GetEnvironmentVariable("DRAVIO_ALPHA_P1") == "1";
#else
                return true;
#endif
            }
        }
        public static void Attach(GameObject host)
        {
            if (Enabled && _active == null) host.AddComponent<AlphaPlaytestTelemetry>();
        }
        void Awake()
        {
            _active = this;
            _folder = System.IO.Path.Combine(Application.persistentDataPath, "AlphaP1", "Playtest");
            // Non-identifying local file name. Never exported as a field.
            _file = System.IO.Path.Combine(_folder, System.Guid.NewGuid().ToString("N") + ".session.json");
            _focused = Application.isFocused;
            _session.platformCode = Application.isEditor ? 3 : Application.platform == RuntimePlatform.Android ? 2 : 1;
            _session.installedRamGiB = Mathf.Max(0, SystemInfo.systemMemorySize / 1024);
            _startGc = System.GC.CollectionCount(0);
            _startMissing = Dravio.Core.Text.Loc.MissingLookups;
            Application.logMessageReceived += OnLog;
            _nextSave = Time.unscaledTime + 30;
        }
        static int Mask(IslandState state)
        {
            if (state?.Account == null) return 0;
            var flags = state.Account.TutorialFlags;
            int mask = flags.Contains("region_ok") ? 1 : 0;
            foreach (var step in Domain.Presenters.TutorialPresenter.Steps)
                if (flags.Contains(step.Event)) mask |= 1 << step.Number;
            return mask;
        }
        public static void Bind(IslandState state)
        {
            if (_active == null || _active._bound) return;
            _active._startGc = System.GC.CollectionCount(0);
            _active._startMissing = Dravio.Core.Text.Loc.MissingLookups;
            _active._session.Start(Mask(state));
            _active._bound = true;
        }
        internal static void Sent(string endpoint, string target)
        {
            if (_active != null && endpoint == Domain.Presenters.PvePresenter.ResolveEndpoint)
            {
                _active._pendingStage = Dravio.Core.AlphaSession.Stage(target);
                _active._session.pendingStage = _active._pendingStage + 1;
            }
        }
        internal static void Receipt(string endpoint, FakeReceipt receipt, IslandState state)
        {
            var a = _active;
            if (a == null || receipt == null || receipt.Pending) return;
            if (endpoint == Domain.Presenters.PvePresenter.ResolveEndpoint)
            {
                a._pendingStage = -1;
                a._session.pendingStage = 0;
            }
            if (!receipt.Accepted) return;
            a._session.ObserveTutorial(Mask(state));
            if (receipt.BuildingsCollected > 0) a._session.harvests++;
            if (receipt.NewBuilding != null || endpoint == "tutorial.build_farm") a._session.builds++;
            if (endpoint == Domain.Presenters.BuildingPresenter.UpgradeEndpoint && receipt.StartedJob != null) a._session.upgrades++;
            if (receipt.SatietyAfter.Count > 0 && (endpoint == "tutorial.feed" || endpoint == "UI_dragon_profile_feed" ||
                endpoint == "UI_island_feed_all")) a._session.feeds++;
            if (receipt.Battle != null && endpoint == Domain.Presenters.PvePresenter.ResolveEndpoint)
                a._session.Battle(Dravio.Core.AlphaSession.Stage(receipt.Battle.StageId), receipt.Battle.Win);
        }
        internal static void ReplaySkipped(string stage)
        {
            if (_active != null) _active._session.SkipReplay(Dravio.Core.AlphaSession.Stage(stage));
        }
        void OnLog(string condition, string stackTrace, LogType type)
        {
            if (!_bound) return; // gameplay begins only after legal acceptance and first snapshot
            // Never store a message or stack trace: both may contain names, tokens, paths or request data.
            if (type == LogType.Exception)
                _session.ExceptionCategory(condition != null && condition.StartsWith("NullReferenceException", System.StringComparison.Ordinal) ? 0 :
                    condition != null && condition.StartsWith("Argument", System.StringComparison.Ordinal) ? 1 :
                    condition != null && condition.StartsWith("InvalidOperationException", System.StringComparison.Ordinal) ? 2 :
                    condition != null && condition.StartsWith("OutOfMemoryException", System.StringComparison.Ordinal) ? 3 : 4);
            else if (type == LogType.Error || type == LogType.Assert) _session.ExceptionCategory(5);
        }
        void Update()
        {
            if (_closed || !_focused || _paused || !_bound) return;
            if (!_skipFrame && _bound && !Dravio.Core.SimulationGate.Frozen)
            {
                _session.Frame(Time.unscaledDeltaTime);
                _session.Resolution(UnityEngine.ScalableBufferManager.widthScaleFactor, Time.unscaledDeltaTime);
            }
            _skipFrame = false;
            if (Time.unscaledTime >= _nextMemory)
            {
                _nextMemory = Time.unscaledTime + 5;
                long workingSet = 0;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                try { using var process = System.Diagnostics.Process.GetCurrentProcess(); workingSet = process.WorkingSet64; }
                catch (System.Exception) { }
#endif
                _session.Memory(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong(), workingSet);
            }
            if (Time.unscaledTime >= _nextSave)
            {
                _nextSave = Time.unscaledTime + 30;
                Save(false);
            }
            if (Input.GetKeyDown(KeyCode.F8)) ExportReport();
        }
        void OnApplicationFocus(bool focused)
        {
            _focused = focused; _skipFrame = true;
            if (!focused) Save(false);
        }
        void OnApplicationPause(bool paused)
        {
            _paused = paused; _skipFrame = true;
            // Android has no F8 and may be killed after Home. Keep a local
            // export on pause as well as the per-session checkpoint.
#if UNITY_ANDROID && !UNITY_EDITOR
            if (paused) { Save(true); _writer.Flush(300); }
#else
            if (paused) { Save(false); _writer.Flush(300); }
#endif
        }
        void OnApplicationQuit() => Close();
        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (_active == this) _active = null;
            Close();
        }
        void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_pendingStage >= 0) _session.Unconfirmed(_pendingStage);
            _session.pendingStage = 0;
            _session.closed = true;
            Save(true);
            _writer.Flush(500);
        }
        // Explicit export (F8) or normal exit; no upload, connection or save contents.
        public void ExportReport() => Save(true);
        [System.Serializable]
        sealed class Bundle
        {
            public int schema = 1;
            public Dravio.Core.AlphaSession[] sessions;
        }
        void Save(bool export)
        {
            if (!_bound || string.IsNullOrEmpty(_folder)) return;
            _session.ioFailures = _writer.Failures;
            _session.gcCollections = System.Math.Max(0, System.GC.CollectionCount(0) - _startGc);
            _session.missingLocalizationLookups = System.Math.Max(0, Dravio.Core.Text.Loc.MissingLookups - _startMissing);
            _session.Summarize();
            string json = JsonUtility.ToJson(_session);
            string folder = _folder, file = _file;
            _writer.Enqueue(() =>
            {
                System.IO.Directory.CreateDirectory(folder);
                Atomic(file, json);
                if (!export) return;
                var files = new System.Collections.Generic.List<System.IO.FileInfo>(
                    new System.IO.DirectoryInfo(folder).GetFiles("*.session.json"));
                files.Sort((a,b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                var sessions = new System.Collections.Generic.List<Dravio.Core.AlphaSession>();
                foreach (var item in files)
                {
                    if (sessions.Count >= MaxSessions) break;
                    if (item.Length <= 0 || item.Length > MaxSessionBytes) continue;
                    try
                    {
                        var entry = JsonUtility.FromJson<Dravio.Core.AlphaSession>(System.IO.File.ReadAllText(item.FullName));
                        if (entry != null && entry.schema == 1) sessions.Add(entry);
                    }
                    catch (System.Exception) { }
                }
                Atomic(System.IO.Path.Combine(folder, "alpha-playtest-report.json"),
                    JsonUtility.ToJson(new Bundle { sessions = sessions.ToArray() }, true));
            });
        }
        static void Atomic(string path, string value)
        {
            string temp = path + "." + System.Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                System.IO.File.WriteAllText(temp, value);
                if (System.IO.File.Exists(path)) System.IO.File.Replace(temp, path, null);
                else System.IO.File.Move(temp, path);
            }
            finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
        }
#else
        public static void Attach(GameObject host) { }
        public static void Bind(IslandState state) { }
        internal static void Sent(string endpoint, string target) { }
        internal static void Receipt(string endpoint, FakeReceipt receipt, IslandState state) { }
        internal static void ReplaySkipped(string stage) { }
#endif
    }
}
