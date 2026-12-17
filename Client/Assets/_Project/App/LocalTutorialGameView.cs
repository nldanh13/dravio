#if UNITY_EDITOR
using System.Linq;
using Dravio.Core.Navigation;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dravio.App
{
    // Play Mode surface for the actual slice. The island HUD renderer is shared
    // with Demo; its snapshot projection exposes only supported data/actions.
    public sealed class LocalTutorialGameView : MonoBehaviour
    {
        [System.NonSerialized] GameContext _ctx;
        Vector2 _scroll;
        string _blocked;
        AuthoritativeExperience _experience;
        bool _showP1;
        bool _diagnostics;
        AuthoritativeIslandView _island;
        IslandBattleCanvas _battle;
        IslandHatchCanvas _hatchery;
        IslandPairCanvas _pairs;
        AuthoritativeSystemCanvas _system;
        int _screenIndex;
        LocalPvePanel _pve;
        bool _showPve;
        static readonly string[] P1Screens = P1ActionRouter.All.Where(r => r.Feature == "P1")
            .Select(r => r.Screen).Distinct().ToArray();

        public void Init(GameContext context, string blocked = null)
        {
            _ctx = context; _blocked = blocked;
            _pve = new LocalPvePanel(context);
            // Local mode returns before the demo creates a camera. Cover boot
            // and blocked diagnostics as well as later full-screen Canvas UI.
            UiDisplayCamera.Attach(transform);
            _experience = new AuthoritativeExperience(context) { ReturnHome = () =>
                { _diagnostics = false; _showP1 = false; _pairs?.Close(); _battle?.Close(); _hatchery?.Close(); _island?.ClearSelection(); } };
            if (blocked == null && context.Bus != null)
            {
                // Local mode returns from Bootstrap before the demo creates an
                // EventSystem. The actual Canvas must have its own input path.
                if (Object.FindAnyObjectByType<EventSystem>() == null)
                {
                    var events = new GameObject("LocalEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                    events.transform.SetParent(transform, false);
                }
                _island = new AuthoritativeIslandView(context, transform, () => VisibleSurface == AuthoritativeSurface.Island)
                {
                    OpenDiagnostics = () => { _diagnostics = true; _island.Update(false); }
                };
                _experience.TryPresentHarvest = _island.TryPresentHarvest;
                void Care(string id) { _island.Update(true); OpenSelection("dragon", id); }
                bool OnIsland() => VisibleSurface == AuthoritativeSurface.Island;
                _battle = new IslandBattleCanvas(context, transform, OnIsland, Care);
                _hatchery = new IslandHatchCanvas(context, transform, OnIsland, _island.Clock, Care);
                _pairs = new IslandPairCanvas(context, transform, OnIsland, Care);
                _island.OpenPairs = dragon =>
                {
                    if (_battle.Active || _hatchery.Active || !_pairs.Open(dragon)) return;
                    _island.ClearSelection();
                    _island.Update(false);
                };
                _pairs.OpenQuest = id =>
                {
                    _pairs.Close();
                    _island.Update(true);
                    _island.OpenEggQuest(id);
                };
                void ShowBattle(string stage, string dragon)
                {
                    if (!_battle.Open(stage, dragon)) return;
                    _pairs.Close();
                    _hatchery.Close();
                    _island.ClearSelection();
                    _island.Update(false);
                }
                _pairs.OpenBattle = stage => ShowBattle(stage, null);
                _island.OpenDragonBattle = dragon => ShowBattle(null, dragon);
                _hatchery.OpenBattle = _island.OpenBattle = () => ShowBattle(null, null);
                _pairs.OpenHatchery = _battle.OpenHatchery = _island.OpenHatchery = egg =>
                {
                    if (!_hatchery.Open(egg)) return;
                    _pairs.Close();
                    _battle.Close();
                    _island.ClearSelection();
                    _island.Update(false);
                };
                _experience.TryPresentBattle = _battle.TryPresentReward;
                _system = new AuthoritativeSystemCanvas(context, _experience, transform, () => VisibleSurface, OpenSelection);
            }
        }

        public AuthoritativeSurface VisibleSurface => _blocked != null || _ctx?.Bus == null
            ? AuthoritativeSurface.Diagnostics : _experience.Surface(_diagnostics, _island?.Prepared == true);
        public bool SceneInputEnabled => VisibleSurface == AuthoritativeSurface.Island && _island?.InputEnabled == true;
        public RectTransform CanvasRoot => _island?.CanvasRoot;
        public RectTransform SystemCanvasRoot => _system?.Root;
        public bool OpenIslandFocus(string link)
        {
            // A submitted link cannot replace an unsubmitted cost review. The
            // player first cancels or confirms the modal that currently owns input.
            if (_island?.HasConfirmation == true || IslandOverlay) return false;
            bool accepted = _experience?.OpenIsland(link) == true;
            if (accepted && _experience.TryGetFocus(out var kind, out var id)) OpenSelection(kind, id);
            return accepted;
        }
        public bool OpenSelection(string kind, string id)
        {
            var surface = VisibleSurface;
            if (IslandOverlay || surface == AuthoritativeSurface.Boot || surface == AuthoritativeSurface.SessionChallenge ||
                surface == AuthoritativeSurface.Modal || _island?.OpenFocus(kind, id) != true) return false;
            _experience.ClearFocus();
            _diagnostics = false;
            return true;
        }

        bool IslandOverlay => _pairs?.Active == true || _battle?.Active == true || _hatchery?.Active == true;

        public void HandleBack()
        {
            if (_ctx?.Bus == null) return;
            // A session challenge owns Back even if an earlier receipt dialog
            // is queued. Cancelling confirmation must never consume that dialog.
            if (_ctx.Startup?.BootChallenge == true) { _system?.CancelTakeover(); return; }
            if (_battle?.Active == true && VisibleSurface == AuthoritativeSurface.Island) { _battle.Back(); return; }
            if (_hatchery?.Active == true && VisibleSurface == AuthoritativeSurface.Island) { _hatchery.Back(); return; }
            if (_pairs?.Active == true && VisibleSurface == AuthoritativeSurface.Island) { _pairs.Close(); return; }
            _experience.Back(_ctx.Startup?.BootCompleted != true,
                _showP1 || _diagnostics || _island?.HasSelection == true, () =>
                {
                    if (_showP1) _showP1 = false;
                    else if (_diagnostics) _diagnostics = false;
                    else _island?.Back();
                });
        }

        void Update()
        {
            if (_ctx?.Bus == null) return;
            _experience.Observe();
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack();
            _battle?.Update();
            _hatchery?.Update();
            _pairs?.Update();
            _island?.Update(VisibleSurface == AuthoritativeSurface.Island && !IslandOverlay);
            _system?.Update(VisibleSurface, _island?.Prepared == true);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { _island?.InterruptCourier(); _battle?.Pause(); }
            _experience?.Pause(paused);
        }
        void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            _battle?.Pause();
            _island?.InterruptCourier();
            _experience?.LostFocus();
        }
        void OnApplicationQuit() => _experience?.Quit();
        void OnDestroy() { _pairs?.Dispose(); _hatchery?.Dispose(); _battle?.Dispose(); _system?.Dispose(); _island?.Dispose(); }

        void OnGUI()
        {
            if (_ctx == null) return;
            var state = _ctx.GameState;
            var bus = _ctx.Bus;
            var surface = VisibleSurface;
            // Product surfaces use Canvas. Keep IMGUI only for the explicitly
            // opened integration diagnostics and missing-bridge setup guidance.
            if (surface != AuthoritativeSurface.Diagnostics) return;
            GUILayout.BeginArea(Dravio.UI.Kit.IntegrationSafeArea.Current(), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label(Loc.Get("ui.local_diag.title"));
            GUILayout.Label(_blocked ?? state.Status);
            if (_blocked == null) LocalConnectionNotice.Draw(_ctx);
            GUILayout.Label(_ctx.Startup?.Screen.ToString() ?? "Blocked");
            if (_blocked != null)
            {
                GUILayout.Label(Loc.Get("ui.local_diag.setup"));
                if (GUILayout.Button(Loc.Get("ui.local_diag.demo")))
                {
                    System.Environment.SetEnvironmentVariable("DRAVIO_EDITOR_CONNECTION", null);
                    System.Environment.SetEnvironmentVariable("DRAVIO_EDITOR_MODE", "demo");
                    UnityEditor.EditorApplication.isPlaying = false;
                }
                GUILayout.Label(Loc.Get("ui.local_diag.play_again"));
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }
            _experience.DrawIdentity();
            var s = state.Snapshot;
            if (_diagnostics && _island != null && GUILayout.Button(Dravio.Core.Text.Loc.Get("ui.auth_island.return"), GUILayout.MinHeight(48))) _diagnostics = false;
            if (s != null)
            {
                GUILayout.Label(Loc.Format("ui.local_diag.summary", ("step", s.CompletedSteps.Length.ToString()),
                    ("epoch", s.Epoch.ToString()), ("revision", s.Revision.ToString()), ("hq", s.HqLevel.ToString())));
                GUILayout.Label(string.Join("   ", s.Wallet.Select(w => Loc.Format("ui.local_diag.wallet",
                    ("resource", Loc.Get("res." + w.Id)), ("amount", w.Amount.ToString()), ("reserved", w.Reserved.ToString())))));
                GUILayout.Label(Loc.Format("ui.local_diag.population", ("active", s.ActiveDragons.Length.ToString()),
                    ("owned", s.OwnedCount.ToString()), ("eggs", s.Eggs.Length.ToString()), ("jobs", s.Jobs.Length.ToString())));
                _experience.DrawFocusLinks();
            }
            if (bus != null)
            {
                GUI.enabled = !bus.LocalBusy;
                if (GUILayout.Button(Loc.Get("ui.local_diag.refresh"))) bus.LocalAction(LocalOperation.Refresh);
                if (GUILayout.Button(Loc.Get("ui.local_diag.reconnect"))) bus.LocalAction(LocalOperation.Reconnect);
                if (GUILayout.Button(Loc.Get("ui.local_diag.new_session"))) { _system?.CancelTakeover(); bus.LocalAction(LocalOperation.NewSession); }
                if (GUILayout.Button(Loc.Get("ui.local_diag.stale_probe"))) bus.LocalAction(LocalOperation.CheckStaleSession);
                if (state.Pending && GUILayout.Button(Loc.Get("ui.local_diag.retry"))) bus.LocalAction(LocalOperation.RetryPending);
                GUI.enabled = !bus.LocalBusy && state.CanWrite && state.NextEndpoint != null;
                if (state.StepCount < 11 && GUILayout.Button("TUT_" + (state.StepCount + 1).ToString("D3") + " · " +
                    Loc.Get("ui.auth_island.step." + (state.StepCount + 1))))
                    _ctx.Startup?.NextTutorial();
                if (state.NextEndpoint == "tutorial.feed" && GUILayout.Button(Loc.Get("ui.local_diag.lost_receipt")))
                    bus.LocalAction(LocalOperation.LoseFeedReceipt);
                GUI.enabled = !bus.LocalBusy && state.CanWrite && bus.LocalP1Available;
                if (state.StepCount == 11)
                {
                    if (GUILayout.Button(Loc.Get("ui.local_diag.arm_manual_feed")))
                        bus.LocalAction(LocalOperation.LoseFeedReceipt);
                    GUILayout.Label(Loc.Get("ui.local_diag.manual_feed_probe"));
                }
                GUI.enabled = true;
            }
            if (bus?.BattleAvailable == true)
            {
                _showPve = GUILayout.Toggle(_showPve, Loc.Get("ui.local_pve.open"));
                if (_showPve) _pve.Draw();
            }
            _showP1 = GUILayout.Toggle(_showP1, Loc.Get("ui.local_diag.contracts"));
            if (_showP1)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.Get("ui.local_diag.previous"))) _screenIndex = (_screenIndex + P1Screens.Length - 1) % P1Screens.Length;
                GUILayout.Label(P1Screens[_screenIndex]);
                if (GUILayout.Button(Loc.Get("ui.local_diag.next"))) _screenIndex = (_screenIndex + 1) % P1Screens.Length;
                GUILayout.EndHorizontal();
                foreach (var route in P1ActionRouter.All.Where(r => r.Feature == "P1" && r.Screen == P1Screens[_screenIndex]))
                {
                    var target = route.Id == "UI_building_collect" ? s?.TutorialState.StarterFarmId : null;
                    var block = bus != null ? bus.P1Block(route.Id, target) :
                        P1ActionRouter.Check(route.Id, state, false, target);
                    GUI.enabled = bus != null && !bus.LocalBusy && block == P1ActionBlock.None;
                    if (GUILayout.Button((Loc.Current == Lang.Vi ? route.Label : route.Id) + (route.Endpoint == null ? "" : " · " + route.Endpoint)))
                        bus.SendP1(route.Id, target);
                    GUI.enabled = true;
                    if (block != P1ActionBlock.None) GUILayout.Label(P1ActionRouter.Reason(block));
                }
            }
            GUILayout.Label(Loc.Get("ui.local_diag.note"));
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
#endif
