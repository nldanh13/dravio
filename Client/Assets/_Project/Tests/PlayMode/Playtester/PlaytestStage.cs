#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dravio.Core;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Media;
using Dravio.UI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Dravio.Tests.Playtester
{
    /// <summary>Cờ chung giữa menu Editor và bot. SessionState còn nguyên khi Unity nạp lại domain để vào Play.</summary>
    public static class PlaytestFlags
    {
        const string Armed = "Dravio.Playtest.Armed", Long = "Dravio.Playtest.LongText";

        /// <summary>Menu bật cờ này. Không có cờ thì bot tự bỏ qua, để bộ PlayMode thường và CI không phải chạy nhiều phút.</summary>
        public static bool Requested
        {
            get => SessionState.GetBool(Armed, false) || Environment.GetEnvironmentVariable("DRAVIO_PLAYTEST") == "1";
            set => SessionState.SetBool(Armed, value);
        }

        public static bool LongText
        {
            get => SessionState.GetBool(Long, false);
            set => SessionState.SetBool(Long, value);
        }

        static string Client => Directory.GetParent(Application.dataPath).FullName;
        public static string Shots => Path.Combine(Client, "Temp", "PlaytestShots");
        public static string PerfCsv => Path.Combine(Shots, "performance.csv");
        /// <summary>Library/ nằm ngoài git và không bị xóa khi đóng Unity như Temp/.</summary>
        public static string PerfBaseline => Path.Combine(Client, "Library", "DravioPlaytest", "performance-baseline.csv");
    }

    /// <summary>Đảo giả dùng một lần cho bot: không mạng, không đụng save thật, trả lại mọi cài đặt khi xong.</summary>
    sealed class PlaytestStage
    {
        public const long Start = 1_800_000_000;

        readonly Action<string> _reason = UiButton.ShowDisabledReason;
        readonly SettingsValues _settings = SettingsStore.Current;
        readonly Lang _lang = Loc.Current;
        readonly bool _pseudo = EditorPseudoLocale.Enabled, _background = Application.runInBackground;
        readonly uint _width, _height;
        readonly GameObject _events;
        readonly List<string> _errors = new List<string>();
        GameObject _services;
        FixedClock _clock;
        long _now = Start;

        public UiRoot Root { get; private set; }
        public GameContext Ctx { get; private set; }
        public SettingsValues Settings { get; private set; }

        public PlaytestStage()
        {
            PlayModeWindow.GetRenderingResolution(out _width, out _height);
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                _events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        void OnLog(string text, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            string where = (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Dravio."));
            string line = type + ": " + text.Split('\n')[0] + (where == null ? "" : " @ " + where.Trim());
            if (!_errors.Contains(line)) _errors.Add(line);
        }

        /// <summary>Lỗi Console từ lần hỏi trước.</summary>
        public string[] TakeErrors()
        {
            var taken = _errors.ToArray();
            _errors.Clear();
            return taken;
        }

        /// <summary>Đặt khung Game view đúng số pixel; trả null khi khớp, ngược lại là lý do.</summary>
        public IEnumerator Resize(int width, int height, Action<string> problem)
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "Playtest " + width + "x" + height);
            float end = Time.realtimeSinceStartup + 5f;
            while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < end) yield return null;
            if (Screen.width != width || Screen.height != height)
                problem("Game view là " + Screen.width + "x" + Screen.height + ", không phải " + width + "x" + height);
            yield return null;
        }

        public void Apply(SettingsValues settings, Lang lang, bool longText)
        {
            Settings = settings;
            EditorPseudoLocale.Enabled = longText;
            SettingsStore.Set(settings.Clone());
            Loc.SetLang(lang);
        }

        public IEnumerator Build(IslandState state)
        {
            yield return Clear();
            _now = Start;
            _clock = new FixedClock(_now);
            _services = new GameObject("PlaytestServices");
            Ctx = new GameContext { State = state, Clock = _clock, Rules = P1Rules.Default, Uid = "playtest" };
            Ctx.Bus = _services.AddComponent<CommandBus>();
            Ctx.Bus.FakeLatencySeconds = 0.05f;
            Ctx.Bus.Init(Ctx, new FakeServer(state, P1Rules.Default, () => _now));
            Ctx.Portraits = _services.AddComponent<PortraitService>();
            Ctx.Portraits.Init(new PngCodec(), Path.Combine(Application.temporaryCachePath, "portraits-playtest"));
            Root = UiRoot.Create(Ctx);
            yield return null;
        }

        public void Advance(long seconds)
        {
            _now += seconds;
            _clock.NowSeconds = _now;
        }

        IEnumerator Clear()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            if (Ctx != null) Ctx.Root = null;
            if (_services != null) Object.Destroy(_services);
            Root = null; Ctx = null; _services = null;
            yield return null;
        }

        public IEnumerator Close()
        {
            yield return Clear();
            Application.logMessageReceived -= OnLog;
            EditorPseudoLocale.Enabled = _pseudo;
            SettingsStore.Set(_settings);
            Loc.SetLang(_lang);
            UiButton.ShowDisabledReason = _reason;
            Application.runInBackground = _background;
            if (_events != null) Object.Destroy(_events);
            if (_width > 0 && _height > 0) PlayModeWindow.SetCustomRenderingResolution(_width, _height, "Playtest restore");
        }

        public UxId Find(string id)
        {
            foreach (var u in Root.GetComponentsInChildren<UxId>(false))
                if (u.Value == id) return u;
            return null;
        }

        public bool Shown(string id) => Find(id) != null;

        /// <summary>
        /// Chạy một bước mà ngoại lệ (của game hay của bot) chỉ làm hỏng bước đó, không dừng cả lượt.
        /// </summary>
        public static IEnumerator Safe(IEnumerator body, Action<string> failed)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(body);
            while (stack.Count > 0)
            {
                object current;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    current = stack.Peek().Current;
                }
                catch (Exception e)
                {
                    failed(e is PlaytestException ? e.Message : e.GetType().Name + ": " + e.Message);
                    yield break;
                }
                if (current is IEnumerator nested) { stack.Push(nested); continue; }
                yield return current;
            }
        }

        public static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done())
            {
                if (Time.realtimeSinceStartup > end) throw new PlaytestException("Chờ " + PerfGate.N(seconds) + " giây không thấy: " + what);
                yield return null;
            }
        }

        public static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }
    }

    sealed class PlaytestException : Exception
    {
        public PlaytestException(string message) : base(message) { }
    }
}
#endif
