using System;
using System.Linq;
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
        // The island has an explicit selected instance. The adapter still builds
        // canonical payloads from its own checkpoint; no client ID injection.
        public bool NextIslandTutorial(SliceSnapshot shown, string kind, string id)
        {
            if (!_ctx.Bus.TutorialAvailable || _ctx.Bus.LocalBusy ||
                Dravio.Domain.Presenters.AuthoritativeIslandProjection.PresentedAction(_ctx.GameState, shown, kind, id) !=
                    Dravio.Domain.Presenters.IslandActionBlock.None) return false;
            return NextTutorial();
        }
        public bool Battle(BattleSelection selection) => Screen == StartupScreen.Pve && _ctx.Bus.SendBattle(selection);
    }

    // Shared restricted authoritative surface: no FakeIsland, no inferred
    // full HUD fields. Modal display is exclusive and never sends a mutation.
    public sealed class AuthoritativeExperience
    {
        readonly GameContext _ctx;
        readonly DialogQueue<string> _dialogs = new DialogQueue<string>();
        RewardReceipt _receipt;
        string _welcomeBody;
        string _uid;
        long _lastRecorded, _lastCheckpoint;
        Dravio.Core.ServerSyncedClock _visitClock;
        bool _foreground = true, _awaitFresh, _bootReadyPainted, _bootDonePainted;
        double _hold = -1;
        string _holdUid;
        bool _copied;
        DeepLink _focus;
        bool _focusMissing;
        int _canvasReadyFrame = -1;
        long _dialogVersion;
        public Action ReturnHome { get; set; }
        // Only the visible local island can present one confirmed collection
        // inline. Keep the ordinary dialog if it cannot render that reward.
        public Func<RewardReceipt, bool> TryPresentHarvest { get; set; }
        public Func<RewardReceipt, bool> TryPresentBattle { get; set; }
        public bool FocusOpen => _focus != null || _focusMissing;
        // Presentation-only access for the local Canvas. Never expose the
        // mutable receipt queue or let a retired button close its successor.
        public string DialogId => _dialogs.Current;
        public long DialogVersion => _dialogVersion;
        public string WelcomeBody => _welcomeBody;
        public RewardReceipt DisplayReward => _receipt?.Copy();
        public bool TryGetFocus(out string kind, out string id)
        {
            kind = id = null;
            return _focus != null && IslandPresenter.HasSnapshotFocus(_ctx.GameState.Snapshot, _focus) &&
                _focus.TryIslandFocus(out kind, out id);
        }
        public bool CloseModal(string expected, long expectedVersion = -1)
        {
            if (expected == null || _dialogs.Current != expected ||
                (expectedVersion >= 0 && expectedVersion != _dialogVersion) || _ctx.Startup?.BootChallenge == true) return false;
            if (expected == "reward_popup") _receipt = null;
            _dialogs.CloseCurrent();
            _dialogVersion++;
            return true;
        }
        void QueueDialog(string id, int priority = DialogPriority.Action) { if (_dialogs.Enqueue(id, priority)) _dialogVersion++; }

        public float CanvasBootProgress(bool presentationReady)
        {
            var startup = _ctx.Startup;
            if (startup == null) return 0;
            return startup.HasCheckpoint && !_ctx.Bus.LocalBusy && presentationReady &&
                _canvasReadyFrame >= 0 && Time.frameCount > _canvasReadyFrame ? 1f : startup.BootProgress;
        }

        // Called only after the active boot Canvas has been populated. Keep a
        // frame boundary before completion, just as the legacy Repaint path
        // does; a ready checkpoint alone cannot skip presentation.
        public void CanvasBootPresented(bool presentationReady)
        {
            var startup = _ctx.Startup;
            if (startup == null || startup.BootCompleted || startup.BootChallenge) { _canvasReadyFrame = -1; return; }
            startup.ObserveBoot();
            if (!startup.HasCheckpoint || _ctx.Bus.LocalBusy || !presentationReady)
            { _canvasReadyFrame = -1; _bootDonePainted = false; return; }
            if (_canvasReadyFrame < 0) _canvasReadyFrame = Time.frameCount;
            else if (Time.frameCount > _canvasReadyFrame) _bootDonePainted = true;
        }
        public AuthoritativeSurface Surface(bool diagnostics, bool islandPrepared) =>
            AuthoritativeSurfacePolicy.Select(_ctx.Startup?.BootCompleted == true,
                _ctx.Startup?.BootChallenge == true, ModalOpen, FocusOpen, diagnostics, islandPrepared);
        public void ClearFocus() { _focus = null; _focusMissing = false; }
        public void Home() { ClearFocus(); ReturnHome?.Invoke(); }
        public bool OpenIsland(string value)
        {
            ClearFocus();
            DeepLink link;
            try { link = DeepLink.Parse(value); }
            catch (ArgumentException) { _focusMissing = true; return false; }
            catch (FormatException) { _focusMissing = true; return false; }
            if (link.ScreenId != "island" || _ctx.GameState.TakeoverRequired || _ctx.GameState.CanRecoverTakeover) return false;
            if (link.Arg("focus") == null) return true;
            if (!IslandPresenter.HasSnapshotFocus(_ctx.GameState.Snapshot, link)) { _focusMissing = true; return false; }
            _focus = link;
            return true;
        }
        public AuthoritativeExperience(GameContext ctx) { _ctx = ctx; }
        public bool ModalOpen => _dialogs.Current != null;
        public bool Back(bool system, bool panel, Action closePanel)
        {
            switch (BackPolicy.Decide(system, ModalOpen, true, 0, panel || FocusOpen))
            {
                case BackTarget.Blocked: return true;
                case BackTarget.Dialog: CloseModal(_dialogs.Current); return true;
                case BackTarget.Panel: if (FocusOpen) ClearFocus(); else closePanel?.Invoke(); return true;
                default: QueueDialog("exit_confirm"); return true;
            }
        }

        // Record local foreground activity using server time + monotonic
        // elapsed time; never count background time or trust device wall time.
        string SeenKey => "dravio.authoritative.last_seen." + _uid;
        void RecordSeen(bool force)
        {
            if (_uid == null || _visitClock == null) return;
            long now = _visitClock.NowSeconds;
            if (now <= _lastRecorded || (!force && now - _lastRecorded < 30)) return;
            _lastRecorded = now;
            PlayerPrefs.SetString(SeenKey, now.ToString(System.Globalization.CultureInfo.InvariantCulture));
            // The 30 s heartbeat only stages the value; a synchronous prefs write
            // during play hitches slow phones. Pause, quit and session end flush.
            if (force) PlayerPrefs.Save();
        }

        public void Pause(bool paused)
        {
            _hold = -1;
            if (paused)
            {
                RecordSeen(true);
                _visitClock = null;
                _awaitFresh = _uid != null;
            }
            _foreground = !paused;
        }

        public void Quit() => RecordSeen(true);
        public void LostFocus() => _hold = -1;

        // Only fresh verified snapshots can open a new welcome interval.
        public void Observe()
        {
            if (!_foreground) return;
            var state = _ctx.GameState;
            if (_bootDonePainted)
            {
                if (!_ctx.Bus.LocalBusy && _ctx.Startup?.HasCheckpoint == true) _ctx.Startup.MarkPresented();
                _bootDonePainted = false;
            }
            if (state.TakeoverRequired || state.CanRecoverTakeover)
            {
                ClearFocus();
                if (_visitClock != null) { RecordSeen(true); _visitClock = null; _awaitFresh = _uid != null; }
            }
            else RecordSeen(false);
            if (_focus != null && !IslandPresenter.HasSnapshotFocus(state.Snapshot, _focus))
            { ClearFocus(); _focusMissing = true; }
            if (_ctx.Bus.LocalBusy || !state.HasSnapshot || state.TakeoverRequired || state.CanRecoverTakeover ||
                state.StorageBlocked || !state.CanWrite) return;
            var s = state.Snapshot;
            if (!s.ServerReady || s.AsOfMilliseconds <= 0) return;
            bool newVisit = _uid == null || _awaitFresh;
            if (_uid == null)
            {
                _uid = s.Uid;
                long.TryParse(PlayerPrefs.GetString(SeenKey, ""), out _lastRecorded);
            }
            if (_uid != s.Uid || (_awaitFresh && s.AsOfMilliseconds <= _lastCheckpoint)) return;
            if (newVisit && !ModalOpen)
            {
                var lines = SystemPresenter.SnapshotWelcome(s, _lastRecorded, Loc.Current, Dravio.Domain.State.P1Rules.Default.HungerNormalMin);
                if (lines.Length > 0) { _welcomeBody = string.Join("\n", lines); QueueDialog("welcome_back", DialogPriority.Notice); }
            }
            _awaitFresh = false;
            if (_visitClock == null || s.AsOfMilliseconds > _lastCheckpoint)
            {
                _lastCheckpoint = s.AsOfMilliseconds;
                if (_visitClock == null)
                    _visitClock = new Dravio.Core.ServerSyncedClock(() => Time.realtimeSinceStartupAsDouble, s.AsOfMilliseconds / 1000);
                else _visitClock.Sync(s.AsOfMilliseconds / 1000);
                RecordSeen(true);
            }
            if (_receipt == null && !ModalOpen)
            {
                _receipt = state.TakeReward();
                if (_receipt?.Endpoint == "building.collect" && TryPresentHarvest?.Invoke(_receipt.Copy()) == true)
                    _receipt = null;
                if (_receipt?.Endpoint == "battle.resolve" && TryPresentBattle?.Invoke(_receipt.Copy()) == true)
                    _receipt = null;
                if (_receipt != null) QueueDialog("reward_popup", DialogPriority.Reward);
            }
        }

        public bool DrawBoot(bool presentationReady = true)
        {
            var startup = _ctx.Startup;
            if (startup == null || startup.BootCompleted || startup.BootChallenge) return false;
            startup.ObserveBoot();
            GUILayout.Label("DRAVIO");
            var bar = GUILayoutUtility.GetRect(1f, 18f, GUILayout.ExpandWidth(true));
            GUI.Box(bar, GUIContent.none);
            bool ready = startup.HasCheckpoint && !_ctx.Bus.LocalBusy && presentationReady;
            if (!ready) _bootReadyPainted = false;
            float progress = ready && _bootReadyPainted ? 1f : startup.BootProgress;
            if (progress > 0 && Event.current.type == EventType.Repaint)
            {
                var oldColor = GUI.color;
                GUI.color = Dravio.UI.Theme.Tokens.BrandPrimary;
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * progress, bar.height), Texture2D.whiteTexture);
                GUI.color = oldColor;
            }
            GUILayout.Label(Fmt.Percent(progress * 100, Loc.Current));
            GUILayout.Label(BootPresenter.Tip(0, Loc.Current));
            if (!ready && startup.ShowBootRetry)
            {
                GUILayout.Label(Loc.Get(_ctx.Bus.LocalBusy ? "ui.boot.slow" : "ui.boot.offline"));
                GUI.enabled = !_ctx.Bus.LocalBusy;
                if (GUILayout.Button(Loc.Get("ui.btn.retry"), GUILayout.MinHeight(48))) startup.RetryBoot();
                GUI.enabled = true;
            }
            DrawIdentity();
            if (ready && Event.current.type == EventType.Repaint)
            {
                if (_bootReadyPainted) _bootDonePainted = true;
                else _bootReadyPainted = true;
            }
            return true;
        }

        // Keep the version/verified UID accessible after boot, since the
        // combined bootstrap does not expose a UID before its checkpoint.
        public void DrawIdentity()
        {
            var uid = _ctx.GameState.Snapshot?.Uid;
            var rect = GUILayoutUtility.GetRect(new GUIContent(Loc.Format("ui.boot.version",
                ("v", Application.version), ("id", LeaderPresenter.ShortUid(uid)))), GUI.skin.label, GUILayout.MinHeight(48));
            GUI.Label(rect, Loc.Format("ui.boot.version", ("v", Application.version), ("id", LeaderPresenter.ShortUid(uid))));
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition) && uid != null)
            { _hold = Time.realtimeSinceStartupAsDouble; _holdUid = uid; }
            if (e.rawType == EventType.MouseUp || e.type == EventType.MouseLeaveWindow || (e.type == EventType.MouseDrag && !rect.Contains(e.mousePosition)) || uid != _holdUid)
                _hold = -1;
            if (_hold >= 0 && Time.realtimeSinceStartupAsDouble - _hold >= BootPresenter.HoldToCopySeconds)
            { GUIUtility.systemCopyBuffer = _holdUid; _hold = -1; _copied = true; }
            GUILayout.Label(_copied ? Loc.Get("ui.boot.copied") : "");
        }

        public bool DrawFocus()
        {
            if (_focusMissing)
            {
                GUILayout.Label(Loc.Get("ui.toast.focus_missing"));
                if (GUILayout.Button(Loc.Get("ui.wb.home"), GUILayout.MinHeight(48))) Home();
                return true;
            }
            var snapshot = _ctx.GameState.Snapshot;
            if (_focus == null || !IslandPresenter.HasSnapshotFocus(snapshot, _focus)) return false;
            _focus.TryIslandFocus(out var kind, out var id);
            GUILayout.Label(id);
            if (kind == "building")
            {
                var b = snapshot.Buildings.First(x => x.Id == id);
                GUILayout.Label(b.DefinitionId + " · Lv" + b.Level + " · " + b.BufferAmount);
            }
            else if (kind == "job")
            {
                var j = snapshot.Jobs.First(x => x.Id == id);
                GUILayout.Label(j.Kind + " · " + j.State + " · " + j.TargetId);
            }
            else
            {
                var d = snapshot.ActiveDragons.First(x => x.Id == id);
                GUILayout.Label(d.SpeciesId + " · Lv" + d.Level + " · " + d.Activity);
            }
            if (GUILayout.Button(Loc.Get("ui.wb.home"), GUILayout.MinHeight(48))) Home();
            return true;
        }

        public void DrawFocusLinks()
        {
            var s = _ctx.GameState.Snapshot;
            if (s == null || _ctx.GameState.TakeoverRequired || _ctx.GameState.CanRecoverTakeover) return;
            foreach (var b in s.Buildings) if (GUILayout.Button(b.DefinitionId + " · " + b.Id, GUILayout.MinHeight(48))) OpenIsland(DeepLink.IslandFocus("building", b.Id));
            foreach (var j in s.Jobs) if (GUILayout.Button(j.Kind + " · " + j.Id, GUILayout.MinHeight(48))) OpenIsland(DeepLink.IslandFocus("job", j.Id));
            foreach (var d in s.ActiveDragons) if (GUILayout.Button(d.SpeciesId + " · " + d.Id, GUILayout.MinHeight(48))) OpenIsland(DeepLink.IslandFocus("dragon", d.Id));
        }

        public bool DrawModal()
        {
            if (!ModalOpen || _ctx.Startup?.BootChallenge == true) return false;
            _hold = -1;
            if (_dialogs.Current == "welcome_back")
            {
                GUILayout.Label(Loc.Get("ui.wb.title")); GUILayout.Label(_welcomeBody);
                if (GUILayout.Button(Loc.Get("ui.wb.home"), GUILayout.MinHeight(48))) { CloseModal("welcome_back"); Home(); }
            }
            else if (_dialogs.Current == "reward_popup")
            {
                GUILayout.Label(LocalRewardPresentation.Title(_receipt.Endpoint, Loc.Current));
                long config = _ctx.GameState.Snapshot?.ConfigVersion ?? 0;
                string sources = LocalRewardPresentation.Sources(_receipt, Loc.Current);
                if (sources != null) GUILayout.Label(sources);
                foreach (var entry in LocalRewardPresentation.DisplayEntries(_receipt))
                {
                    var cell = LocalRewardPresentation.Cell(entry, config, Loc.Current);
                    GUILayout.Label(cell.Name + " · " + cell.Amount);
                }
                if (GUILayout.Button(Loc.Get("ui.btn.close"), GUILayout.MinHeight(48))) CloseModal("reward_popup");
            }
            else
            {
                GUILayout.Label(Loc.Get("ui.exit.title")); GUILayout.Label(Loc.Get("ui.exit.body"));
                if (GUILayout.Button(Loc.Get("ui.btn.stay"), GUILayout.MinHeight(48))) CloseModal("exit_confirm");
                if (GUILayout.Button(Loc.Get("ui.btn.quit"), GUILayout.MinHeight(48))) Application.Quit();
            }
            return true;
        }
    }
}
