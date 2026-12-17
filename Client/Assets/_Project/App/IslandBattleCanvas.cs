#if UNITY_EDITOR
using System;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    // An alternate view of the same local island. The UI holds a draft, never
    // a second copy of the player's game state or an independent write queue.
    internal sealed partial class IslandBattleCanvas : IDisposable
    {
        enum Page { Team, Waiting, Loading, Playback, Result, Recover }
        readonly GameContext _ctx;
        readonly Func<bool> _ownsScreen;
        readonly Action<string> _care;
        readonly IslandBattlePlan _plan = new IslandBattlePlan();
        readonly RectTransform _root, _safe;
        readonly CanvasScaler _scaler;
        readonly IslandBattleAudio _audio;
        Page _page;
        SliceSnapshot _read;
        SliceSnapshot.EggRow[] _eggsAtLaunch;
        LocalBattleFrame _receipt;
        RewardReceipt _loot;
        string _requestedStage, _previousId, _error, _selected, _replacement;
        int _generation;
        bool _dirty, _canRetry, _teamCanStart;
        public bool Active { get; private set; }
        public Action<string> OpenHatchery { get; set; }

        public IslandBattleCanvas(GameContext context, Transform parent, Func<bool> ownsScreen, Action<string> care)
        {
            _ctx = context;
            _ownsScreen = ownsScreen;
            _care = care;
            _root = Ui.Node("IslandBattle", parent);
            UxId.Tag(_root.gameObject, "auth.pve");
            var canvas = _root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            _scaler = _root.gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = Tokens.CanvasDp;
            _scaler.matchWidthOrHeight = 1;
            _root.gameObject.AddComponent<GraphicRaycaster>();
            Ui.Stretch(Ui.Image(_root, "Backdrop", Tokens.BgPanelOpaque, raycast: true).rectTransform);
            _safe = Ui.Stretch(Ui.Node("Safe", _root));
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            _root.gameObject.SetActive(false);
            _audio = new IslandBattleAudio(_root);
        }

        static bool Ready(SliceSnapshot s) => s?.ServerReady == true && s.ConfigVersion == 1 &&
            s.CompletedSteps?.Length == 11 && s.HqLevel >= 1;

        bool SameSession(SliceSnapshot s) => s != null && _read != null && s.Uid == _read.Uid &&
            s.Epoch == _read.Epoch && s.ConfigVersion == _read.ConfigVersion;

        bool Current(SliceSnapshot s) => SameSession(s) && s.Revision == _read.Revision &&
            s.AsOfMilliseconds == _read.AsOfMilliseconds;

        public bool Open(string stageId = null, string dragonId = null)
        {
            var bus = _ctx.Bus;
            var s = _ctx.GameState.Snapshot;
            if (Active || !_ownsScreen() || !bus.LocalBattleAvailable || bus.LocalBusy || !Ready(s) ||
                (!_ctx.GameState.CanWrite && !bus.BattlePending)) return false;
            _read = s;
            _plan.Reconcile(s);
            if (stageId != null && !_plan.Choose(stageId)) return false;
            if (dragonId != null)
            {
                if (bus.BattlePending || !s.ActiveDragons.Any(d => d.Id == dragonId && IslandBattlePlan.Eligible(d))) return false;
                if (_plan.Include(dragonId)) _selected = dragonId;
                else _replacement = dragonId;
            }
            _rosterScroll = null;
            Active = true;
            _scaler.referenceResolution = Tokens.CanvasDp;
            _root.gameObject.SetActive(true);
            _audio.Pause(false);
            if (bus.BattlePending) WaitForBattle(null, null);
            else Change(Page.Team);
            return true;
        }

        void Change(Page page)
        {
            if (_page == Page.Playback) ReleaseArena();
            _page = page;
            Invalidate();
        }

        // Retired controls can remain under the pointer until end of frame.
        void Invalidate() { _generation++; _dirty = true; }

        public void Close()
        {
            if (!Active) return;
            Active = false;
            _generation++;
            ReleaseArena();
            _audio.Pause(true);
            _root.gameObject.SetActive(false);
            AuthoritativeIslandCanvas.Clear(_safe);
            _read = null;
            _replacement = _selected = _requestedStage = _previousId = _error = null;
            _loot = null;
            _receipt = null;
            _eggsAtLaunch = _newEggs = Array.Empty<SliceSnapshot.EggRow>();
        }

        public void Dispose()
        {
            Close();
            _audio.Dispose();
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        public void Back()
        {
            if (_page == Page.Playback || _page == Page.Loading) { ShowResult(); return; }
            if (_page == Page.Waiting && (_ctx.Bus.LocalBusy || !_ctx.Bus.BattlePending)) return;
            Close();
        }

        void Prepare(string stage = null)
        {
            _plan.Reconcile(_read);
            if (stage != null) _plan.Choose(stage);
            _error = null;
            Change(Page.Team);
        }

        void Fight()
        {
            var bus = _ctx.Bus;
            if (_page != Page.Team || _replacement != null || !bus.CanStartBattle || bus.BattlePending || !bus.LocalBattleAvailable) return;
            var selection = _plan.Build(_ctx.GameState.Snapshot);
            var previous = bus.LastBattle?.BattleId;
            if (selection == null || _ctx.Startup?.Battle(selection) != true) return;
            WaitForBattle(selection.StageId, previous);
        }

        void WaitForBattle(string stage, string previous)
        {
            _invalid = _unavailable = false;
            _eggsAtLaunch = _read.Eggs;
            _newEggs = Array.Empty<SliceSnapshot.EggRow>();
            _receipt = null;
            _loot = null;
            _error = null;
            _requestedStage = stage;
            _previousId = previous;
            _canRetry = false;
            Change(Page.Waiting);
        }

        bool IsOurBattle(LocalBattleFrame b) => b != null && !b.Pending &&
            BattleSelection.IsStage(b.StageId) && (_requestedStage == null || b.StageId == _requestedStage) &&
            b.Phase == nameof(BattlePhase.Committed) && !string.IsNullOrEmpty(b.BattleId) &&
            b.BattleId != _previousId && (b.Outcome == "win" || b.Outcome == "loss") && string.IsNullOrEmpty(b.ErrorCode);

        // Observe runs before Update. A replay read clears LastAction, so take
        // only the matching, already accepted grant before asking for the film.
        public bool TryPresentReward(RewardReceipt reward)
        {
            if (!Active || _page != Page.Waiting || !_ownsScreen() || _loot != null ||
                reward?.Endpoint != "battle.resolve" || _ctx.Bus.LocalBusy || _ctx.Bus.BattlePending ||
                !_ctx.GameState.CanWrite || !IsOurBattle(_ctx.Bus.LastBattle)) return false;
            var action = _ctx.GameState.LastAction;
            var s = _ctx.GameState.Snapshot;
            if (!SameSession(s) || action?.Committed != true || !action.Matches(s) ||
                action.Endpoint != reward.Endpoint || action.RequestId != reward.RequestId ||
                action.Revision != reward.Revision) return false;
            _loot = reward;
            return true;
        }

        void CheckBattle()
        {
            var bus = _ctx.Bus;
            if (bus.BattlePending)
            {
                bool retry = bus.BattleRetryRemainingMs == 0 && !_ctx.GameState.StorageBlocked;
                if (_canRetry != retry || !_waitingPending) { _canRetry = retry; Invalidate(); }
                return;
            }
            if (!_ctx.GameState.CanWrite) { Change(Page.Recover); return; }
            var b = bus.LastBattle;
            var action = _ctx.GameState.LastAction;
            if (action == null || action.Endpoint != "battle.resolve" || !action.Matches(_read) || b == null ||
                (_requestedStage != null && b.StageId != _requestedStage))
            { Change(Page.Recover); return; }
            if (!action.Committed)
            {
                _error = action.ErrorCode;
                _receipt = b;
                ShowResult();
                return;
            }
            if (!IsOurBattle(b)) { Change(Page.Recover); return; }
            _receipt = b;
            // The bridge's grant list omits eggs. Only show real additions to
            // the accepted storage snapshot, never a projected stage reward.
            if (b.Outcome == "win")
                _newEggs = _read.Eggs.Where(egg => !_eggsAtLaunch.Any(old => old.Id == egg.Id)).ToArray();
            if (DisplaySettings.ReducedMotion || b.ReplayBytes <= 0) ShowResult();
            else Watch();
        }

        bool _waitingPending;
        public void Update()
        {
            if (!Active) return;
            var bus = _ctx.Bus;
            var s = _ctx.GameState.Snapshot;
            if (!SameSession(s) || _ctx.Startup.BootChallenge || !bus.LocalBattleAvailable)
            { Close(); return; }
            if (!_ownsScreen())
            {
                Pause();
                _root.gameObject.SetActive(false);
                return;
            }
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            bool changed = !Current(s);
            // Slot choices are bound to the reviewed roster, never to new
            // occupants at the same indices after a sync.
            if (_replacement != null && (changed || bus.BattlePending || !_ctx.GameState.CanWrite))
            { Close(); return; }
            _read = s;
            if (_page == Page.Team && !bus.LocalBusy)
            {
                if (bus.BattlePending) WaitForBattle(null, null);
                else if (!_ctx.GameState.CanWrite || !Ready(s)) Change(Page.Recover);
                // Skipping a slow replay and going straight to the next stage
                // can restore write permission with an identical checkpoint.
                else if (changed || _teamCanStart != bus.CanStartBattle) { _plan.Reconcile(s); Invalidate(); }
            }
            else if (_page == Page.Waiting && !bus.LocalBusy) CheckBattle();
            else if (_page == Page.Loading && !bus.LocalBusy) BeginPlayback(bus.LastBattle);
            else if (_page == Page.Result && _offeredEgg != RewardEggId()) Invalidate();
            if (_dirty) Rebuild();
            if (_page == Page.Playback) TickPlayback();
        }

        void Rebuild()
        {
            _dirty = false;
            AuthoritativeIslandCanvas.Clear(_safe);
            switch (_page)
            {
                case Page.Team: BuildTeam(); break;
                case Page.Playback: BuildPlayback(); break;
                case Page.Result: BuildResult(); break;
                default: BuildWaiting(); break;
            }
        }

        void BuildWaiting()
        {
            var panel = Scroll(Region(_safe, "Pending", .19f, .81f, Tokens.Space6, Tokens.Space6), "Waiting");
            _waitingPending = _ctx.Bus.BattlePending && !_ctx.Bus.LocalBusy;
            bool recover = _page == Page.Recover;
            string caption = recover ? "ui.arena.recover" : _page == Page.Loading ? "ui.arena.loading" :
                _waitingPending ? "ui.arena.pending" : "ui.battle.pending";
            Heading(panel, Loc.Get(caption), "auth.pve.status");
            if (_waitingPending && !recover)
            {
                var retry = Button(panel, Loc.Get("ui.btn.retry"), "retry", () =>
                {
                    if (_ctx.Bus.BattlePending && _ctx.Bus.BattleRetryRemainingMs == 0 &&
                        !_ctx.GameState.StorageBlocked && _ctx.Bus.RetryBattle())
                    {
                        _canRetry = false;
                        Invalidate();
                    }
                }, ButtonKind.Primary);
                if (!_canRetry) retry.SetEnabled(false, Loc.Get("ui.arena.pending"));
            }
            if (recover || _waitingPending) ExitButton(panel);
            else if (_page == Page.Loading) Button(panel, Loc.Get("ui.replay.skip"), "skip", () => ShowResult());
        }
    }
}
#endif
