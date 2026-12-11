using System;
using Dravio.Core.Network;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.UI.Navigation
{
    public enum StartupScreen { Boot, Connecting, Blocked, Tutorial, Pve }

    // Shared startup path for restricted real-state views and PlayMode
    // contract mock. Never instantiates IslandState or a fake HUD.
    public sealed class AuthoritativeStartup
    {
        readonly GameContext _ctx;
        bool _begun;
        readonly AuthoritativeBootProgress _progress = new AuthoritativeBootProgress();
        public bool BootCompleted => _progress.Step == BootStep.Done;
        public bool HasCheckpoint => _ctx.GameState.HasSnapshot && _ctx.GameState.Snapshot.ServerReady &&
            !_ctx.GameState.TakeoverRequired && !_ctx.GameState.CanRecoverTakeover && !_ctx.GameState.StorageBlocked;
        public float BootProgress => BootPresenter.ProgressAt(_progress.Step);
        public bool ShowBootRetry => _progress.ShowRetry(Time.realtimeSinceStartupAsDouble, _begun && !_ctx.Bus.LocalBusy && !HasCheckpoint);
        public bool BootChallenge => _ctx.GameState.TakeoverRequired || _ctx.GameState.CanRecoverTakeover;
        public void ObserveBoot()
        {
            if (!_ctx.Bus.LocalBusy && HasCheckpoint) _progress.CheckpointReady();
        }
        public void MarkPresented() { if (HasCheckpoint) _progress.Presented(); }
        public bool RetryBoot()
        {
            if (!_begun || BootCompleted || BootChallenge || _ctx.Bus.LocalBusy) return false;
            // Explicit retry only; no automatic takeover, no parallel request.
            bool sent = _ctx.Bus.LocalAction(_ctx.GameState.HasSnapshot ? LocalOperation.Reconnect : LocalOperation.NewSession);
            if (sent) _progress.Begin(Time.realtimeSinceStartupAsDouble);
            return sent;
        }
        public AuthoritativeStartup(GameContext ctx)
        {
            if (ctx == null || ctx.GameState == null || ctx.State != null || ctx.Bus == null)
                throw new ArgumentException("Authoritative startup context required");
            _ctx = ctx;
        }
        public StartupScreen Screen
        {
            get
            {
                if (!_begun) return StartupScreen.Boot;
                if (_ctx.Bus.LocalBusy) return StartupScreen.Connecting;
                var state = _ctx.GameState;
                if (!state.HasSnapshot || state.TakeoverRequired || state.CanRecoverTakeover || state.StorageBlocked)
                    return StartupScreen.Blocked;
                if (!state.Snapshot.ServerReady) return StartupScreen.Connecting;
                if (state.StepCount < 11) return StartupScreen.Tutorial;
                return _ctx.Bus.BattleAvailable ? StartupScreen.Pve : StartupScreen.Blocked;
            }
        }
        public bool Begin()
        {
            if (_begun) return false;
            _begun = true;
            _progress.Begin(Time.realtimeSinceStartupAsDouble);
            return _ctx.Bus.LocalAction(LocalOperation.Connect);
        }
        public bool NextTutorial()
        {
            if (Screen != StartupScreen.Tutorial || !_ctx.GameState.CanWrite) return false;
            return _ctx.Bus.Send(_ctx.GameState.NextEndpoint, null, "tutorial");
        }
        public bool Battle(BattleSelection selection) => Screen == StartupScreen.Pve && _ctx.Bus.SendBattle(selection);
    }

    // Shared restricted authoritative surface: no FakeIsland, no inferred
    // full HUD fields. Modal display is exclusive and never sends a mutation.
    public sealed class AuthoritativeExperience
    {
        readonly GameContext _ctx;
        readonly DialogQueue<string> _dialogs = new DialogQueue<string>();
        CollectionReceipt _receipt;
        string _welcomeBody;
        string _uid;
        long _lastRecorded;
        double _hold = -1;
        string _holdUid;
        bool _copied;
        public AuthoritativeExperience(GameContext ctx) { _ctx = ctx; }
        public bool ModalOpen => _dialogs.Current != null;
        public bool Back(bool system, bool panel, Action closePanel)
        {
            switch (BackPolicy.Decide(system, ModalOpen, true, 0, panel))
            {
                case BackTarget.Blocked: return true;
                case BackTarget.Dialog: if (_dialogs.Current == "reward_popup") _receipt = null; _dialogs.CloseCurrent(); return true;
                case BackTarget.Panel: closePanel?.Invoke(); return true;
                default: _dialogs.Enqueue("exit_confirm"); return true;
            }
        }

        // Called only with the actual verified snapshot, after initial read.
        // Last seen is local per UID; server as_of, not a mutable device clock.
        public void Observe()
        {
            var state = _ctx.GameState;
            if (_ctx.Bus.LocalBusy || !state.HasSnapshot || state.TakeoverRequired || state.CanRecoverTakeover ||
                state.StorageBlocked || !state.CanWrite) return;
            var s = state.Snapshot;
            if (!s.ServerReady || s.AsOfMilliseconds <= 0) return;
            var key = "dravio.authoritative.last_seen." + s.Uid;
            if (_uid == null)
            {
                _uid = s.Uid;
                long.TryParse(PlayerPrefs.GetString(key, ""), out var last);
                _lastRecorded = last;
                // Buffer capacity is not part of this checkpoint. Do not infer
                // "full", or offer collect_all which the runtime cannot execute.
                if (last > 0 && s.AsOfMilliseconds / 1000 - last > SystemPresenter.WelcomeBackAwaySeconds)
                {
                    var ready = System.Linq.Enumerable.Count(s.Jobs, j => j.State == "ready" && j.HasEndAt &&
                        j.EndAtMilliseconds / 1000 > last && j.EndAtMilliseconds <= s.AsOfMilliseconds);
                    var hungry = System.Linq.Enumerable.Count(s.ActiveDragons, d => d.SatietyMilli < 25000);
                    var lines = new System.Collections.Generic.List<string>();
                    if (ready > 0) lines.Add(Loc.Format("ui.wb.jobs_done", ("n", ready.ToString())));
                    if (hungry > 0) lines.Add(Loc.Format("ui.wb.hungry", ("n", hungry.ToString())));
                    if (lines.Count > 0) { _welcomeBody = string.Join("\n", lines); _dialogs.Enqueue("welcome_back"); }
                }
            }
            if (_uid != s.Uid) return;
            long now = s.AsOfMilliseconds / 1000;
            if (now > _lastRecorded)
            {
                _lastRecorded = now;
                PlayerPrefs.SetString(key, now.ToString(System.Globalization.CultureInfo.InvariantCulture));
                PlayerPrefs.Save();
            }
            if (_receipt == null && !ModalOpen)
            {
                _receipt = state.TakeCollection();
                if (_receipt != null) _dialogs.Enqueue("reward_popup");
            }
        }

        public bool DrawBoot()
        {
            var startup = _ctx.Startup;
            if (startup == null || startup.BootCompleted || startup.BootChallenge) return false;
            startup.ObserveBoot();
            GUILayout.Label("DRAVIO");
            GUILayout.HorizontalSlider(startup.BootProgress, 0f, 1f);
            GUILayout.Label(Fmt.Percent(startup.BootProgress * 100, Loc.Current));
            GUILayout.Label(BootPresenter.Tip(0, Loc.Current));
            if (startup.ShowBootRetry)
            {
                GUILayout.Label(Loc.Get(_ctx.Bus.LocalBusy ? "ui.boot.slow" : "ui.boot.offline"));
                GUI.enabled = !_ctx.Bus.LocalBusy;
                if (GUILayout.Button(Loc.Get("ui.btn.retry"), GUILayout.MinHeight(48))) startup.RetryBoot();
                GUI.enabled = true;
            }
            var uid = _ctx.GameState.Snapshot?.Uid;
            var rect = GUILayoutUtility.GetRect(new GUIContent(Loc.Format("ui.boot.version",
                ("v", Application.version), ("id", LeaderPresenter.ShortUid(uid)))), GUI.skin.label, GUILayout.MinHeight(48));
            GUI.Label(rect, Loc.Format("ui.boot.version", ("v", Application.version), ("id", LeaderPresenter.ShortUid(uid))));
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition) && uid != null)
            { _hold = Time.realtimeSinceStartupAsDouble; _holdUid = uid; }
            if (e.rawType == EventType.MouseUp || e.type == EventType.MouseLeaveWindow || !rect.Contains(e.mousePosition) || uid != _holdUid)
                _hold = -1;
            if (_hold >= 0 && Time.realtimeSinceStartupAsDouble - _hold >= BootPresenter.HoldToCopySeconds)
            { GUIUtility.systemCopyBuffer = _holdUid; _hold = -1; _copied = true; }
            if (_copied) GUILayout.Label(Loc.Get("ui.boot.copied"));
            if (startup.HasCheckpoint && e.type == EventType.Repaint) startup.MarkPresented();
            return true;
        }

        public bool DrawModal()
        {
            if (!ModalOpen) return false;
            if (_dialogs.Current == "welcome_back")
            {
                GUILayout.Label(Loc.Get("ui.wb.title")); GUILayout.Label(_welcomeBody);
                if (GUILayout.Button(Loc.Get("ui.wb.home"), GUILayout.MinHeight(48))) _dialogs.CloseCurrent();
            }
            else if (_dialogs.Current == "reward_popup")
            {
                GUILayout.Label(Loc.Get("ui.reward.title"));
                foreach (var entry in _receipt.Entries)
                    GUILayout.Label(Loc.Get("res." + entry.ResourceId) + " · " + Fmt.Number(entry.Amount, NumberStyle.Full, Loc.Current));
                if (GUILayout.Button(Loc.Get("ui.btn.claim"), GUILayout.MinHeight(48))) { _dialogs.CloseCurrent(); _receipt = null; }
            }
            else
            {
                GUILayout.Label(Loc.Get("ui.exit.title")); GUILayout.Label(Loc.Get("ui.exit.body"));
                if (GUILayout.Button(Loc.Get("ui.btn.stay"), GUILayout.MinHeight(48))) _dialogs.CloseCurrent();
                if (GUILayout.Button(Loc.Get("ui.btn.quit"), GUILayout.MinHeight(48))) Application.Quit();
            }
            return true;
        }
    }
}
