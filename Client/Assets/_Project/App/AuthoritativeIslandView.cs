#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    // Editor-only presentation of verified slice snapshots. Rendering, camera
    // selection and drafts never write state; the existing named commands are
    // the only route from a confirmed control to the authoritative transport.
    public sealed partial class AuthoritativeIslandView : IDisposable
    {
        readonly GameContext _ctx;
        readonly Transform _host;
        readonly Func<bool> _isIslandSurface;
        readonly AuthoritativeIslandCanvas _canvas;
        readonly ReadPresentationClock _clock = new ReadPresentationClock(() => Time.realtimeSinceStartupAsDouble);
        readonly LocalBuildRefresh _buildRefresh = new LocalBuildRefresh();
        readonly LocalStockRefresh _stockRefresh = new LocalStockRefresh();
        bool _refreshingIsland;
        const string LandscapeKey = "Dravio.Local.Landscape.v1";
        bool _showLandscape = PlayerPrefs.GetInt(LandscapeKey, 1) != 0;
        bool _landscapeSaveFailed;
        readonly List<Action> _bindings = new List<Action>();
        readonly HashSet<string> _seenFeedReceipts = new HashSet<string>(StringComparer.Ordinal);
        IslandWorld _world;
        List<SceneDragonVM> _islandDragons = new List<SceneDragonVM>();
        SliceSnapshot _shown;
        string _kind, _id, _uiKey, _sceneStyle, _receiptUid;
        bool _visible, _dirty, _resetScroll = true, _disposed, _panelOpen;
        int _generation;
        (Vector3 Focus, float Distance)? _beforeDragon;
        WorldDragon _preview;
        GameObject _previewStage;
        Camera _previewCamera;
        RenderTexture _previewTexture;
        RawImage _previewImage;
        string _previewKey;
        LocalP1Command _confirmAction;
        SliceSnapshot _confirmSnapshot;
        enum PanelView { Overview, Build, Jobs, Quests, Dragons, Wallet, Settings, Rest, Work }
        PanelView _panelView;
        string _selectionNotice, _dismissedReceipt;
        string _buildDefinition, _buildX = "", _buildY = "";
        int _buildRotation;
        string _feedQuantity = "1";

        public bool Prepared => !_disposed && _world != null && _shown != null && CanShow(_ctx.GameState.Snapshot);
        public bool HasSelection => _courier != null || _id != null || _confirmAction != null || _panelOpen ||
            _selectionNotice != null || HasUndismissedFeedback(_ctx.GameState.Snapshot);
        public bool HasConfirmation => _confirmAction != null;
        bool OwnsSurface => !_disposed && _visible && _isIslandSurface();
        public bool InputEnabled => OwnsSurface && _world?.Camera.InputEnabled == true;
        public RectTransform CanvasRoot => _canvas.Root;
        public Action OpenDiagnostics { get; set; }
        public Action OpenBattle { get; set; }
        public Action<string> OpenDragonBattle { get; set; }
        public Action<string> OpenHatchery { get; set; }
        public Action<string> OpenPairs { get; set; }
        internal ReadPresentationClock Clock => _clock;

        public AuthoritativeIslandView(GameContext ctx, Transform host, Func<bool> isIslandSurface)
        {
            if (ctx == null || ctx.GameState == null || ctx.State != null || ctx.Bus == null || host == null || isIslandSurface == null)
                throw new ArgumentException("Authoritative context required");
            _ctx = ctx;
            _host = host;
            _isIslandSurface = isIslandSurface;
            _canvas = new AuthoritativeIslandCanvas(host, NavigateHud);
        }

        public void ClearSelection()
        {
            if (_panelView == PanelView.Rest && _world != null) _world.Camera.InputEnabled = false;
            ClearRestDraft();
            ClearWork();
            _focusAfterRest = false;
            _generation++;
            _dismissedReceipt = _ctx.GameState.Snapshot == null ? null : VisibleReceipt(_ctx.GameState.Snapshot)?.RequestId;
            _kind = _id = null;
            if (_beforeDragon.HasValue && _world != null && _visible)
            {
                var view = _beforeDragon.Value;
                _world.Camera.MoveTo(view.Focus, view.Distance, instant: DisplaySettings.ReducedMotion);
            }
            _beforeDragon = null;
            _dirty = true;
            ReleasePreview();
            _confirmAction = null;
            _confirmSnapshot = null;
            _panelView = PanelView.Overview;
            _panelOpen = false;
            _selectionNotice = null;
            _buildDefinition = _buildX = _buildY = "";
            _buildRotation = 0;
            _feedQuantity = "1";
            _canvas.ShowConfirmation(false);
            _canvas.ShowPanel(false);
            Invalidate(true);
            FenceInput();
        }

        public void Back()
        {
            if (_disposed) return;
            if (_courier != null)
            {
                if (_courier.Outbound || _courierHome >= 0) InterruptCourier();
                return;
            }
            if (_confirmAction != null) CancelConfirmation();
            else if (_panelView == PanelView.Rest) CancelRest();
            else if (_panelView == PanelView.Work) BackFromWork();
            else ClearSelection();
        }

        public bool OpenFocus(string kind, string id)
        {
            if (_disposed || CourierBlocksInput() || _confirmAction != null || !CanShow(_ctx.GameState.Snapshot) ||
                !AuthoritativeIslandProjection.HasSelection(_ctx.GameState.Snapshot, kind, id)) return false;
            Select(kind, id);
            return true;
        }

        void Invalidate(bool resetScroll = false)
        {
            _uiKey = null;
            _resetScroll |= resetScroll;
        }

        void OpenPanel(PanelView panel)
        {
            // A pointer held across a mode change cannot select a different target on release.
            if (_panelView == PanelView.Build && panel != PanelView.Build) EndPlacement();
            if ((_panelView == PanelView.Rest || panel == PanelView.Rest) && _world != null)
                _world.Camera.InputEnabled = false;
            if (panel != PanelView.Rest) ClearRestDraft();
            if (panel != PanelView.Work) ClearWork();
            _generation++;
            _panelView = panel;
            _panelOpen = true;
            _selectionNotice = null;
            Invalidate(true);
            _canvas.ShowPanel(true);
            FenceInput();
        }

        IslandHudCapabilities HudCapabilities => IslandHudCapabilities.Overview | IslandHudCapabilities.Wallet |
            IslandHudCapabilities.Jobs | IslandHudCapabilities.Quests | IslandHudCapabilities.Dragons |
            IslandHudCapabilities.Settings | (_ctx.Bus.LocalP1Available ? IslandHudCapabilities.Build : IslandHudCapabilities.None) |
            (_ctx.Bus.LocalBattleAvailable && _shown?.ConfigVersion == 1 && OpenBattle != null
                ? IslandHudCapabilities.Pve : IslandHudCapabilities.None);

        void NavigateHud(string target)
        {
            // HUD callbacks can outlive a frame. Recheck ownership before even
            // read-only navigation; a queued modal/takeover owns the surface.
            var snapshot = _ctx.GameState.Snapshot;
            if (!OwnsSurface || CourierBlocksInput() || _confirmAction != null || !CanShow(snapshot) ||
                !SameCheckpoint(_shown, snapshot) || string.IsNullOrEmpty(target)) return;
            switch (target)
            {
                case "island": OpenPanel(PanelView.Overview); return;
                case "resource_ledger": OpenPanel(PanelView.Wallet); return;
                case "settings": OpenPanel(PanelView.Settings); return;
            }
            if (snapshot.CompletedSteps.Length != 11) return;
            switch (target)
            {
                case "build_catalog": if (_ctx.Bus.LocalP1Available) OpenPanel(PanelView.Build); break;
                case "todo": OpenPanel(PanelView.Jobs); break;
                case "pve": if (_ctx.Bus.LocalBattleAvailable && !_ctx.Bus.LocalBusy) OpenBattle?.Invoke(); break;
                case "quest": OpenPanel(PanelView.Quests); break;
                case "dragon_list": OpenPanel(PanelView.Dragons); break;
            }
        }

        void FenceInput()
        {
            SyncPlacementInput();
            SetLandscapeVisible(_visible && _showLandscape);
        }

        bool CanShow(SliceSnapshot snapshot) => snapshot != null && !_ctx.GameState.TakeoverRequired &&
            !_ctx.GameState.CanRecoverTakeover && (snapshot.ServerReady || _world != null);

        public void Update(bool show)
        {
            if (_disposed) return;
            var snapshot = _ctx.GameState.Snapshot;
            bool clockReady = _clock.TryNow(_ctx.GameState, out var serverNow);
            ServerNow = clockReady ? serverNow : (long?)null;
            if (!_ctx.Bus.LocalBusy) _refreshingIsland = false;
            bool visible = show && CanShow(snapshot);
            bool revealingIsland = visible && !_visible;
            if (visible != _visible)
            {
                if (!visible)
                {
                    ClearRestDraft();
                    if (_layoutPreviewOnly) EndPlacement();
                }
                Invalidate();
            }
            _visible = visible;
            _canvas.SetVisible(visible);
            if (!visible && _courier != null) InterruptCourier();
            if (_panelView == PanelView.Work && (!visible || !CanVisit(snapshot)))
                _world?.StopWorkPreview();
            if (!CanShow(snapshot))
            {
                SetLandscapeVisible(false);
                _timeline.Observe(null, null);
                EndPlacement();
                if (_world != null) { _world.SetSceneVisible(false); _world.Camera.InputEnabled = false; }
                ReleasePreview();
                if (snapshot == null || _ctx.GameState.TakeoverRequired || _ctx.GameState.CanRecoverTakeover)
                {
                    ResetQuestGuide();
                    ClearSelection();
                }
                return;
            }
            if (_world == null)
            {
                _world = IslandWorld.Create(authoritative: true);
                _world.transform.SetParent(_host, false);
                _world.Camera.ExternalUi = _canvas.ContainsPointer;
                _world.Camera.Tapped += OnTap;
                _dirty = true;
            }
            _world.SetSceneVisible(visible);
            bool changed = !SameCheckpoint(_shown, snapshot) || _shown.ServerReady != snapshot.ServerReady;
            if (_shown != null && (_shown.Uid != snapshot.Uid || _shown.Epoch != snapshot.Epoch))
            {
                ResetQuestGuide();
                if (_shown.Uid != snapshot.Uid) _canvas.Hud.Bind(null);
                ClearSelection();
            }
            if (_id != null && !AuthoritativeIslandProjection.HasSelection(snapshot, _kind, _id))
            {
                bool wasJob = _kind == "job";
                ClearSelection();
                _selectionNotice = wasJob ? "job_changed" : "selection_changed";
            }
            if (changed)
            {
                ClearRestDraft();
                if (_panelView == PanelView.Work) ReconcileWork(snapshot);
            }
            if (visible) AdvanceCourier(snapshot);
            var previousIsland = _shown;
            _shown = snapshot;
            string style = Loc.Current + "|" + Skin.Id;
            if (changed || _dirty || _sceneStyle != style)
            {
                var models = new List<SceneBuildingVM>();
                foreach (var row in snapshot.Buildings)
                    if (AuthoritativeIslandProjection.TryBuilding(snapshot, row, Loc.Current, out var model))
                    {
                        model.BubbleFull = LocalProductionPresentation.Build(snapshot, row)?.Full == true;
                        models.Add(model);
                    }
                _world.Sync(models, _kind == "building" ? _id : null, LocalBuilderRoute.Plan(previousIsland, snapshot));
                _visibleBuildings = models;
                ReadRestPreferences(snapshot);
                _islandDragons = AuthoritativeIslandProjection.IslandDragons(snapshot, models, Loc.Current, _preferredHomes);
                _world.SyncDragons(_islandDragons, _kind == "dragon" ? _id : null);
                SyncLandscape(snapshot);
                if (_panelView == PanelView.Rest && !_islandDragons.Any(d => d.DragonId == _id))
                    OpenPanel(PanelView.Overview);
                if (_focusAfterRest && _kind == "dragon" && _id != null) _world.FocusDragon(_id);
                _focusAfterRest = false;
                _sceneStyle = style;
                _dirty = false;
            }
            FenceInput();
            if (visible) SyncPreview(snapshot); else ReleasePreview();
            if (!visible) { ObserveFeedReceipt(snapshot); return; }

            _canvas.Reflow();
            var receipt = VisibleReceipt(snapshot);
            string key = string.Join("|", snapshot.Uid, snapshot.Epoch, snapshot.Revision, snapshot.AsOfMilliseconds,
                snapshot.ConfigVersion, snapshot.ServerReady, Loc.Current, DisplaySettings.TextScale, DisplaySettings.UiScale,
                DisplaySettings.HighContrast, Skin.Id, _world.WorkPreviewActive, _world.CanCheerCourier,
                _panelView, _panelOpen, _kind, _id, _selectionNotice, _dismissedReceipt,
                _ctx.GameState.CanWrite, _ctx.GameState.CanCollectAll, _ctx.GameState.CanHatch, _ctx.Bus.LocalBusy, _ctx.Bus.BattlePending,
                _ctx.GameState.Pending, _ctx.GameState.StorageBlocked,
                _ctx.GameState.ConnectionReason, _confirmAction != null, HudCapabilities, receipt?.RequestId, receipt?.Committed, receipt?.ErrorCode);
            if (_uiKey != key)
            {
                _uiKey = key;
                // The job card now carries the confirmation. Rejections and
                // unmatched receipts keep their normal results panel.
                if (_timeline.Observe(snapshot, receipt) && !_panelOpen)
                    _dismissedReceipt = receipt.RequestId;
                BuildView(snapshot, revealingIsland);
            }
            foreach (var binding in _bindings) binding();
            SyncPlacementInput();
            if (_previewImage != null) _previewImage.texture = _previewTexture;
            ObserveFeedReceipt(snapshot);
            if (_courier == null && clockReady && CanRefreshIsland(receipt))
            {
                // Only check for new stock on an idle island. Never interrupt a
                // selection or refresh over a player reviewing a transaction.
                bool idle = !_panelOpen && _id == null && _selectionNotice == null && Application.isFocused &&
                    UnityEngine.Input.touchCount == 0 && !UnityEngine.Input.GetMouseButton(0);
                if (_buildRefresh.TakeDue(snapshot, serverNow) ||
                    (idle && _stockRefresh.TakeDue(snapshot, _ctx.GameState.ServerTimeSample,
                        _ctx.GameState.ServerTimeMilliseconds, serverNow)))
                    _refreshingIsland = _ctx.Bus.LocalAction(LocalOperation.Refresh);
            }
        }

        bool CanRefreshIsland(LocalActionReceipt receipt)
        {
            if (!OwnsSurface || !_ctx.Bus.LocalP1Available || _ctx.Bus.LocalBusy || _ctx.Bus.BattlePending ||
                _confirmAction != null) return false;
            // Leave placement, care input, other panels and unrelated results intact.
            if (_panelView != PanelView.Jobs && (_panelView != PanelView.Overview || _kind == "dragon")) return false;
            return receipt == null || receipt.RequestId == _dismissedReceipt || receipt.Endpoint == "battle.resolve" ||
                SessionBarrier.IsHatchMutation(receipt.Endpoint) ||
                (receipt.Committed && (receipt.Endpoint == "building.create" || receipt.Endpoint == "building.upgrade"));
        }

        static bool SameCheckpoint(SliceSnapshot a, SliceSnapshot b) => a != null && b != null &&
            a.Uid == b.Uid && a.Epoch == b.Epoch && a.Revision == b.Revision &&
            a.AsOfMilliseconds == b.AsOfMilliseconds && a.ConfigVersion == b.ConfigVersion;

        void Select(string kind, string id)
        {
            if (!AuthoritativeIslandProjection.HasSelection(_ctx.GameState.Snapshot, kind, id)) return;
            if (_kind != kind || _id != id)
            {
                _kind = kind;
                _id = id;
                _dirty = true;
                _feedQuantity = "1";
            }
            OpenPanel(PanelView.Overview);
            if (kind == "dragon" && _world != null && _world.DragonTop(id).HasValue)
            {
                _beforeDragon ??= (_world.Camera.Focus, _world.Camera.Distance);
                _world.FocusDragon(id);
            }
            else _beforeDragon = null;
            string building = kind == "building" ? id : kind == "job"
                ? _ctx.GameState.Snapshot.Jobs.FirstOrDefault(j => j.Id == id && j.Kind == "build")?.TargetId : null;
            if (_world != null && !string.IsNullOrEmpty(building))
            {
                var point = _world.CenterOf(building);
                if (point.HasValue) _world.FocusPoint(point.Value);
            }
        }

        void OnTap(Vector2 screen)
        {
            if (!OwnsSurface || CourierBlocksInput() || _confirmAction != null || _panelView == PanelView.Build || _canvas.ContainsPointer(screen)) return;
            if (!SameCheckpoint(_shown, _ctx.GameState.Snapshot)) return;
            if (_panelView == PanelView.Rest) { PickRest(screen); return; }
            if (_panelView == PanelView.Work) { PickWork(screen); return; }
            var dragon = _world.PickDragon(screen);
            if (dragon != null) { _world.Greet(dragon); Select("dragon", dragon); return; }
            var id = _world.Pick(screen);
            if (id != null) Select("building", id); else ClearSelection();
        }

        string T(string suffix) => Loc.Get("ui.auth_island." + suffix);
        string N(long value) => Fmt.Number(value, NumberStyle.Full, Loc.Current);
        string BuildingName(SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
            => AuthoritativeIslandPresentation.BuildingName(snapshot, row, Loc.Current);
        string SpeciesName(SliceSnapshot snapshot, string speciesId)
            => AuthoritativeIslandPresentation.SpeciesName(snapshot, speciesId, Loc.Current);
        string LevelName(string name, long level) => Loc.Format("ui.bld.title", ("name", name), ("n", N(level)));
        string SelectedLabel(string kind, string id, string text)
            => _kind == kind && _id == id ? Loc.Format("ui.auth_island.selected_row", ("name", text)) : text;
        Text Label(Transform parent, string text, bool title = false, string id = null)
            => AuthoritativeIslandCanvas.Label(parent, text, id, title);
        long? ServerNow { get; set; }

        UiButton Button(Transform parent, string text, string id, Action action, bool primary = false, bool modal = false)
        {
            int generation = _generation;
            var button = AuthoritativeIslandCanvas.Button(parent, text, id, primary);
            button.Clicked += () =>
            {
                // A modal can take ownership before the next rendering Update
                // retires this node. Check the live surface at dispatch time.
                if (!OwnsSurface || button == null || !button.gameObject.activeInHierarchy || generation != _generation ||
                    (modal ? _confirmAction == null : _confirmAction != null)) return;
                action();
            };
            return button;
        }

        InputField Input(Transform parent, string value, string id, int limit, Action<string> changed)
        {
            int generation = _generation;
            return AuthoritativeIslandCanvas.Input(parent, value, id, limit, next =>
            {
                if (!OwnsSurface || _confirmAction != null || generation != _generation) return;
                changed(next);
            });
        }

        void BindEnabled(UiButton button, Transform parent, Func<string> reason)
        {
            var notice = Label(parent, "");
            string previous = null;
            bool initialized = false;
            Action update = () =>
            {
                string value = reason();
                if (initialized && previous == value) return;
                initialized = true;
                previous = value;
                button.SetEnabled(value == null, value);
                notice.gameObject.SetActive(value != null);
                notice.text = value ?? "";
            };
            _bindings.Add(update);
            update();
        }

        void BuildView(SliceSnapshot snapshot, bool revealingIsland)
        {
            float position = _resetScroll ? 1 : _canvas.ScrollPosition;
            _resetScroll = false;
            _generation++;
            _bindings.Clear();
            _previewImage = null;
            AuthoritativeIslandCanvas.Clear(_canvas.Body);
            AuthoritativeIslandCanvas.Clear(_canvas.Jobs);
            AuthoritativeIslandCanvas.Clear(_canvas.Confirmation);
            var hud = AuthoritativeIslandHudProjection.Build(_ctx.GameState, ServerNow, Loc.Current, HudCapabilities);
            // A confirmed checkpoint can arrive while a full-screen replay hides the HUD.
            // On return show its balance immediately; only animate changes observed on the island.
            _canvas.Hud.Bind(hud, snapBalances: revealingIsland);
            if (_courier != null)
            {
                BuildCourierHud(snapshot);
                _canvas.Reflow();
                return;
            }
            BuildJobsDock(snapshot, hud);
            bool attention = snapshot.CompletedSteps.Length < 11 ||
                (!_refreshingIsland && LocalConnectionPresenter.MessageKey(_ctx.GameState, _ctx.Bus.LocalBusy) != null);
            bool shown = _panelOpen || attention || HasUndismissedFeedback(snapshot) || _selectionNotice != null;
            _canvas.ShowPanel(shown);
            BuildHarvestMarkers(snapshot, shown);
            if (!shown)
            {
                BuildUpgradeMarkers(snapshot);
                BuildQuestMarker(snapshot);
                BuildDragonBadges();
            }
            else if (!attention && _panelView == PanelView.Overview && _kind == "dragon" && _id != null)
            {
                BuildDragonBadges(_id);
                BuildCourierMarkers(snapshot);
            }
            if (shown)
            {
                var body = _canvas.Body;
                if (!attention) Button(body, Loc.Get("ui.wb.home"), "auth.panel.close", ClearSelection);
                BuildConnection(body);
                if (_selectionNotice != null) Label(body, T(_selectionNotice));
                if (_panelView != PanelView.Overview || _kind != "dragon") BuildFeedback(body, snapshot);
                if (snapshot.CompletedSteps.Length < 11) BuildTutorial(body, snapshot);
                switch (_panelView)
                {
                    case PanelView.Build: BuildConstruction(body, snapshot); break;
                    case PanelView.Rest: BuildRestPanel(body, snapshot); break;
                    case PanelView.Work: BuildWork(body, snapshot); break;
                    case PanelView.Jobs: HatchEntry(body, snapshot, "jobs"); BuildHarvests(body, snapshot); BuildJobs(body, snapshot); break;
                    case PanelView.Quests: BuildQuests(body, snapshot); break;
                    case PanelView.Dragons:
                        HatchEntry(body, snapshot, "dragons");
                        PairEntry(body, snapshot);
                        BuildDragons(body, snapshot);
                        break;
                    case PanelView.Wallet: BuildWallet(body, snapshot); break;
                    case PanelView.Settings: BuildSettings(body); break;
                    default: BuildOverview(body, snapshot); break;
                }
                if (attention || _panelView == PanelView.Settings || _panelView == PanelView.Wallet ||
                    (_panelView == PanelView.Overview && _id == null)) BuildFooter(body, snapshot);
            }
            _canvas.ShowConfirmation(_confirmAction != null);
            if (_confirmAction != null)
            {
                BuildConfirmation(_canvas.Confirmation);
                _canvas.ResetConfirmationScroll();
            }
            _canvas.Reflow();
            _canvas.ScrollTo(position);
        }

        void BuildJobsDock(SliceSnapshot snapshot, IslandHudVM hud)
        {
            bool tracking = BuildQuestDock(snapshot);
            bool hatch = HatchEntry(_canvas.Jobs, snapshot, "dock");
            if (!tracking && !hud.TutorialMode && hud.Builders.Count == 0 && _ctx.Bus.LocalP1Available &&
                _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending &&
                LocalConstructionPresentation.TryHqGoal(snapshot, out var hq, out var next))
            {
                Button(_canvas.Jobs, Loc.Format("ui.local_p1.hq_goal", ("n", N(next))), "auth.goal.hq", () =>
                {
                    if (InputEnabled && !_panelOpen && SameCheckpoint(snapshot, _ctx.GameState.Snapshot))
                        Select("building", hq);
                });
                _canvas.ShowJobs(true);
                return;
            }
            _canvas.ShowJobs(hatch || tracking || (hud.Builders.Count > 0 && !hud.TutorialMode));
            int generation = _generation;
            for (int i = 0; i < hud.Builders.Count; i++)
            {
                var model = hud.Builders[i];
                var row = snapshot.Jobs.FirstOrDefault(j => j.Id == model.JobId);
                var card = BuilderSlotView.Create(_canvas.Jobs, i, selected =>
                {
                    if (!OwnsSurface || _confirmAction != null || generation != _generation || _panelOpen ||
                        !SameCheckpoint(snapshot, _ctx.GameState.Snapshot)) return;
                    if (selected.JobId != null) OpenFocus("job", selected.JobId);
                });
                if (row == null) { card.Bind(model); continue; }
                model.TitleText = JobTitle(snapshot, row);
                BindJobTimer(card, model, row);
            }
        }

        void BuildWallet(Transform body, SliceSnapshot snapshot)
        {
            Label(body, Loc.Get("ui.ledger.title"), true);
            // All received rows remain inspectable here, including resources
            // intentionally gated out of the compact shared HUD.
            foreach (var wallet in snapshot.Wallet)
            {
                Label(body, Loc.Get("res." + wallet.Id) + " · " + N(wallet.Amount), true,
                    "auth.wallet." + wallet.Id);
                Label(body, Loc.Format("ui.auth_island.reserved", ("n", N(wallet.Reserved))));
            }
        }

        void BuildSettings(Transform body)
        {
            Label(body, Loc.Get("ui.set.title"), true);
            void Change(string key, string option = null)
            {
                SettingsStore.Set(SettingsPresenter.Apply(SettingsStore.Current, key, option));
                Invalidate();
            }
            void Choices(string label, string key, IEnumerable<string> options, string selected,
                Func<string, string> caption)
            {
                Label(body, Loc.Get(label));
                var row = Ui.Node("Setting_" + key, body);
                Ui.WrapRow(row, Tokens.TouchGap);
                foreach (string value in options)
                {
                    string option = value;
                    var button = Button(row, caption(option), "auth.settings." + key + "." + option,
                        () => Change(key, option));
                    button.SetSelected(option == selected);
                    Ui.FitWidth(button, Tokens.TouchMin);
                }
            }
            var settings = SettingsStore.Current;
            Choices("ui.set.lang", "lang", new[] { "vi", "en" }, Loc.Current == Lang.Vi ? "vi" : "en",
                value => Loc.Get("ui.set.lang." + value));
            Choices("ui.set.text_scale", "text_scale", SettingsPresenter.TextScales.Select(v => v.ToString()),
                settings.TextScalePct.ToString(), value => value + "%");
            Choices("ui.set.ui_scale", "ui_scale", SettingsPresenter.UiScales.Select(v => v.ToString()),
                settings.UiScalePct.ToString(), value => value + "%");
            void Toggle(string key, string label, bool enabled)
                => Button(body, Loc.Get(label) + " · " + Loc.Get(enabled ? "ui.set.on" : "ui.set.off"),
                    "auth.settings." + key, () => Change(key));
            Toggle("high_contrast", "ui.set.high_contrast", settings.HighContrast);
            Toggle("reduce_motion", "ui.set.reduce_motion", settings.ReduceMotion);
            Button(body, T("landscape") + " · " + Loc.Get(_showLandscape ? "ui.set.on" : "ui.set.off"),
                "auth.settings.landscape", () =>
                {
                    _showLandscape = !_showLandscape;
                    try
                    {
                        PlayerPrefs.SetInt(LandscapeKey, _showLandscape ? 1 : 0);
                        PlayerPrefs.Save();
                        _landscapeSaveFailed = false;
                    }
                    catch (PlayerPrefsException) { _landscapeSaveFailed = true; }
                    Invalidate();
                });
            if (_landscapeSaveFailed) Label(body, T("landscape_unsaved"));
        }

        void BuildFooter(Transform body, SliceSnapshot snapshot)
        {
            var refresh = Button(body, T("refresh"), "auth.refresh", () => RunOperation(LocalOperation.Refresh));
            BindEnabled(refresh, body, BusyReason);
            Button(body, T("diagnostics"), "auth.diagnostics", () => OpenDiagnostics?.Invoke());
            var identity = Button(body, Loc.Format("ui.boot.version", ("v", Application.version),
                ("id", LeaderPresenter.ShortUid(snapshot.Uid))), "auth.identity", () => { });
            identity.gameObject.AddComponent<AuthoritativeIdentityHold>().Init(identity, snapshot.Uid,
                () => _ctx.GameState.Snapshot?.Uid);
        }

        void BuildConnection(Transform body)
        {
            var messageKey = LocalConnectionPresenter.MessageKey(_ctx.GameState, _ctx.Bus.LocalBusy);
            if (messageKey != null)
            {
                Label(body, Loc.Get("ui.local_connection.title"), true);
                Label(body, Loc.Get(messageKey), id: "auth.connection");
                if (_ctx.GameState.Pending && messageKey != "ui.local_connection.pending")
                    Label(body, Loc.Get("ui.local_connection.pending_retained"));
            }
            if (!_ctx.GameState.CanWrite || _ctx.GameState.ConnectionReason != LocalConnectionReason.None)
            {
                var reconnect = Button(body, T("reconnect"), "auth.reconnect", () => RunOperation(LocalOperation.Reconnect));
                BindEnabled(reconnect, body, BusyReason);
                if (NeedsLogin(_ctx.GameState))
                {
                    var login = Button(body, Loc.Get("ui.local_diag.new_session"), "auth.login", () => RunOperation(LocalOperation.NewSession));
                    BindEnabled(login, body, BusyReason);
                }
            }
            if (_ctx.GameState.Pending)
            {
                var retry = Button(body, Loc.Get("ui.btn.retry"), "auth.retry", () =>
                {
                    if (_ctx.GameState.Pending) RunOperation(LocalOperation.RetryPending);
                }, true);
                BindEnabled(retry, body, BusyReason);
            }
        }

        internal static bool NeedsLogin(GameState state) =>
            state.ConnectionReason == LocalConnectionReason.AuthenticationFailed ||
            state.ConnectionReason == LocalConnectionReason.SessionReplaced;

        string BusyReason() => _ctx.Bus.LocalBusy ? Loc.Get("ui.local_connection.working") : null;
        void RunOperation(LocalOperation operation)
        {
            if (_ctx.Bus.LocalBusy) return;
            if (_ctx.Bus.LocalAction(operation)) Invalidate();
        }

        void BuildOverview(Transform body, SliceSnapshot snapshot)
        {
            if (_kind == "dragon" && snapshot.CompletedSteps.Length == 11)
            {
                BuildDragon(body, snapshot, snapshot.ActiveDragons.FirstOrDefault(x => x.Id == _id));
                return;
            }
            if (_kind == "building" && snapshot.CompletedSteps.Length == 11)
            {
                BuildBuilding(body, snapshot, snapshot.Buildings.FirstOrDefault(x => x.Id == _id));
                BuildBuildingList(body, snapshot);
                return;
            }
            Label(body, T("title"), true);
            Label(body, Loc.Format("ui.auth_island.hq", ("n", N(snapshot.HqLevel))), id: "auth.hud.hq");
            if (_id != null) Button(body, T("clear_selection"), "auth.selection.clear", ClearSelection);
            else Label(body, T("select_hint"));
            if (_kind == "building") BuildBuilding(body, snapshot, snapshot.Buildings.FirstOrDefault(x => x.Id == _id));
            if (_kind == "dragon") BuildDragon(body, snapshot, snapshot.ActiveDragons.FirstOrDefault(x => x.Id == _id));
            if (_kind == "job") BuildJob(body, snapshot, snapshot.Jobs.FirstOrDefault(x => x.Id == _id));
            BuildJobs(body, snapshot);
            BuildBuildingList(body, snapshot);
            BuildDragons(body, snapshot);
            Label(body, T("eggs") + " " + N(snapshot.Eggs.Length), true);
            if (snapshot.Eggs.Length == 0) Label(body, T("no_eggs"));
            foreach (var row in snapshot.Eggs)
            {
                Label(body, Loc.Format("ui.auth_island.egg_name", ("name", SpeciesName(snapshot, row.SpeciesId))));
            }
            Label(body, T("presentation_only"));
            if (snapshot.CompletedSteps.Length != 11) Label(body, T("no_write"));
        }

        void BuildDragon(Transform body, SliceSnapshot snapshot, SliceSnapshot.DragonRow dragon)
        {
            if (dragon == null) return;
            bool inWorld = _world.DragonTop(dragon.Id).HasValue;
            if (!inWorld) Label(body, T("selected_dragon"));
            Label(body, LevelName(SpeciesName(snapshot, dragon.SpeciesId), dragon.Level), true);
            if (!inWorld) Label(body, T("preview"));
            if (_previewTexture != null && _preview != null)
            {
                var frame = Ui.Node("DragonPreview", body);
                Ui.Size(frame, height: 180, flexW: 1);
                var image = Ui.Node("Image", frame);
                Ui.Stretch(image);
                _previewImage = image.gameObject.AddComponent<RawImage>();
                _previewImage.texture = _previewTexture;
                _previewImage.raycastTarget = false;
                var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = 1.5f;
                UxId.Tag(image.gameObject, "auth.dragon.preview");
            }
            else if (!inWorld) Label(body, T("unknown_model"));
            BuildFeedback(body, snapshot);
            DragonVitals(body, snapshot, dragon);
            GrowthEntry(body, snapshot, dragon);
            if (inWorld && snapshot.CompletedSteps.Length == 11) WorkEntry(body, snapshot, "dragon", dragon.Id);
            if (snapshot.CompletedSteps.Length == 11) BuildCare(body, snapshot, dragon);
            if (inWorld) RestControl(body, snapshot, dragon.Id);
            PairEntry(body, snapshot, dragon.Id);
        }

        // The 015 snapshot includes current age, not a growth deadline.
        // Keep the same profile selected during refresh. No local clock or
        // related dragon IDs are consulted when creating the PvE draft.
        void GrowthEntry(Transform body, SliceSnapshot snapshot, SliceSnapshot.DragonRow dragon)
        {
            bool Current() => OwnsSurface && _kind == "dragon" && _id == dragon.Id &&
                _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending &&
                SameCheckpoint(snapshot, _ctx.GameState.Snapshot);
            if (snapshot.CompletedSteps?.Length != 11 || snapshot.ConfigVersion != 1 || !snapshot.ServerReady ||
                !Current()) return;
            if (dragon.Age != "adult")
            {
                Label(body, Loc.Get("ui.growth.local"));
                Button(body, T("refresh"), "auth.growth.refresh", () =>
                {
                    if (Current()) RunOperation(LocalOperation.Refresh);
                });
            }
            if (OpenDragonBattle == null || !_ctx.Bus.LocalBattleAvailable) return;
            string reason = IslandBattlePlan.IneligibleKey(dragon);
            var party = Button(body, Loc.Get("ui.growth.party"), "auth.growth.party", () =>
            {
                if (Current() && IslandBattlePlan.Eligible(dragon)) OpenDragonBattle(dragon.Id);
            }, primary: reason == null);
            if (reason != null)
            {
                party.SetEnabled(false, Loc.Get(reason));
                Label(body, Loc.Get(reason));
            }
        }

        void PairEntry(Transform body, SliceSnapshot snapshot, string dragonId = null)
        {
            if (OpenPairs == null || !CanGuide(snapshot)) return;
            string source = dragonId == null ? "dragons" : "dragon";
            Button(body, Loc.Get("ui.pair.title"), "auth.pair.open." + source, () =>
            {
                if (CanGuide(snapshot)) OpenPairs(dragonId);
            });
        }

        internal void OpenEggQuest(string questId)
        {
            var snapshot = _ctx.GameState.Snapshot;
            if (!CanGuide(snapshot) || !snapshot.Quests.Any(q => q.Id == questId &&
                q.PeriodId == "lifetime" && !q.Claimed)) return;
            _trackedQuest = questId;
            OpenPanel(PanelView.Quests);
        }

        void BuildDragons(Transform body, SliceSnapshot snapshot)
        {
            Label(body, T("dragons"), true);
            Label(body, Loc.Format("ui.auth_island.dragon_counts", ("active", N(snapshot.ActiveDragons.Length)), ("owned", N(snapshot.OwnedCount))));
            if (snapshot.ActiveDragons.Length == 0) Label(body, T("no_dragons"));
            foreach (var row in snapshot.ActiveDragons)
                Button(body, SelectedLabel("dragon", row.Id, LevelName(SpeciesName(snapshot, row.SpeciesId), row.Level) + " · " +
                    AuthoritativeIslandPresentation.Age(row.Age, Loc.Current)), "auth.select.dragon:" + row.Id, () => Select("dragon", row.Id));
        }

        void BuildJob(Transform body, SliceSnapshot snapshot, SliceSnapshot.JobRow row)
        {
            if (row == null) return;
            Label(body, T("selected_job"));
            Label(body, AuthoritativeIslandPresentation.JobKind(row.Kind, Loc.Current), true);
            Label(body, Loc.Format("ui.auth_island.job_target", ("name", _timeline.Target(snapshot, row, Loc.Current))));
            Label(body, AuthoritativeIslandPresentation.JobState(row.State, Loc.Current));
            var time = Label(body, "");
            _bindings.Add(() => time.text = AuthoritativeIslandPresentation.JobTime(row, ServerNow, Loc.Current));
            if (snapshot.Buildings.Any(b => b.Id == row.TargetId))
                Button(body, Loc.Get("ui.local_p1.view_building"), "auth.job.building:" + row.TargetId, () => Select("building", row.TargetId));
            else if (row.Kind == "build") Label(body, Loc.Get("ui.local_p1.job_unpublished"));
            var refresh = Button(body, Loc.Get("ui.local_p1.refresh_job"), "auth.job.refresh", () => RunOperation(LocalOperation.Refresh));
            BindEnabled(refresh, body, BusyReason);
        }

        bool HatchEntry(Transform parent, SliceSnapshot snapshot, string where)
        {
            if (OpenHatchery == null || !_ctx.GameState.CanHatch || !_ctx.Bus.LocalP1Available ||
                _ctx.Bus.BattlePending || _ctx.Bus.LocalBusy) return false;
            var job = snapshot.Jobs.FirstOrDefault(j => LocalHatchPreview.IsHatchJob(snapshot, j));
            if (where == "dock" && job == null && snapshot.Eggs.Length == 0) return false;
            var button = Button(parent, "", "auth.hatch." + where, () =>
            {
                if ((where != "dock" || (!_panelOpen && InputEnabled)) && SameCheckpoint(snapshot, _ctx.GameState.Snapshot))
                    OpenHatchery(null);
            });
            BindLabel(button, () => job == null ? Loc.Get("ui.hatch.title") + "  ·  " + N(snapshot.Eggs.Length) :
                (ServerNow >= job.EndAtMilliseconds ? Loc.Get("ui.hatch.claim") :
                    Loc.Get("ui.hatch.title") + "  ·  " + AuthoritativeIslandPresentation.JobTime(job, ServerNow, Loc.Current)));
            return true;
        }

        void BuildJobs(Transform body, SliceSnapshot snapshot)
        {
            Label(body, T("jobs"), true);
            if (snapshot.Jobs.Length == 0) Label(body, T("no_jobs"));
            foreach (var row in snapshot.Jobs)
            {
                var button = Button(body, "", "auth.select.job:" + row.Id, () =>
                {
                    if (_ctx.GameState.CanHatch && OpenHatchery != null && LocalHatchPreview.IsHatchJob(snapshot, row))
                        OpenHatchery(null);
                    else Select("job", row.Id);
                });
                BindLabel(button, () => SelectedLabel("job", row.Id, JobTitle(snapshot, row) + "\n" + AuthoritativeIslandPresentation.JobTime(row, ServerNow, Loc.Current)));
            }
        }

        void BindLabel(UiButton button, Func<string> value)
        {
            string previous = null;
            Action update = () =>
            {
                string text = value();
                if (text != previous) { previous = text; button.SetLabel(text); }
            };
            _bindings.Add(update);
            update();
        }

        string CommandReason(SliceSnapshot snapshot, LocalP1Command command, bool quote)
        {
            var block = _ctx.Bus.LocalP1Block(command);
            if (block != LocalP1Block.None) return Loc.Get("ui.local_p1.block." + block);
            if (!quote) return null;
            if (command.Action == LocalP1Action.CreateBuilding)
            {
                var problem = PlacementProblem(snapshot, command);
                if (problem != null) return problem;
            }
            if (!LocalBuildingQuote.TryGet(snapshot, command, out var price, out var quoteBlock))
                return Loc.Get("ui.local_p1.quote." + quoteBlock);
            return LocalConstructionPresentation.CanAfford(snapshot, price) ? null : Loc.Get("ui.local_p1.budget_blocked");
        }

        void CommandButton(Transform parent, SliceSnapshot snapshot, LocalP1Command command, string label, string id, bool confirm)
        {
            var button = Button(parent, label, id, () =>
            {
                if (CommandReason(snapshot, command, confirm) != null) return;
                if (confirm) Review(snapshot, command);
                else if (SendImmediate(command)) Invalidate();
            }, true);
            BindEnabled(button, parent, () => CommandReason(snapshot, command, confirm));
        }

        void Review(SliceSnapshot snapshot, LocalP1Command command)
        {
            if (_confirmAction != null || _ctx.Bus.LocalP1Block(command) != LocalP1Block.None) return;
            _confirmAction = command.Copy();
            // GameState.Snapshot already returned this detached deep copy.
            // Keep the exact read the player reviewed; never mutate or replace
            // it when a newer checkpoint arrives behind the confirmation.
            _confirmSnapshot = snapshot;
            _canvas.ShowConfirmation(true);
            Invalidate();
            FenceInput();
        }

        void CancelConfirmation()
        {
            _confirmAction = null;
            _confirmSnapshot = null;
            _canvas.ShowConfirmation(false);
            Invalidate();
            FenceInput();
        }

        void BuildConfirmation(Transform body)
        {
            var command = _confirmAction;
            var snapshot = _confirmSnapshot;
            bool care = command.Action == LocalP1Action.FeedDragon;
            Label(body, Loc.Get(care ? "ui.local_care.confirm" : command.Action == LocalP1Action.CreateBuilding
                ? "ui.local_p1.confirm_build" : "ui.local_p1.confirm_upgrade"), true);
            if (care)
            {
                var dragon = snapshot.ActiveDragons.FirstOrDefault(d => d.Id == command.TargetId);
                if (dragon != null) Label(body, LevelName(SpeciesName(snapshot, dragon.SpeciesId), dragon.Level));
                Label(body, Loc.Format("ui.local_care.cost", ("n", N(command.FoodQuantity))));
                var budget = new LocalFeedBudget(snapshot, command.FoodQuantity);
                Label(body, Loc.Format("ui.local_care.available", ("n", budget.Available.HasValue ? N(budget.Available.Value) : T("value_unavailable"))));
                if (budget.Remaining.HasValue)
                    Label(body, Loc.Format("ui.local_care.after", ("n", N(budget.Remaining.Value))), id: "auth.care.confirm.remaining");
                Label(body, Loc.Get("ui.local_care.full"));
                Label(body, Loc.Get("ui.local_care.scope"));
            }
            else
            {
                if (LocalBuildingQuote.TryGet(snapshot, command, out var quote, out var quoteBlock))
                {
                    Label(body, LevelName(quote.Definition.Name.Get(Loc.Current), quote.TargetLevel));
                    if (command.Action == LocalP1Action.UpgradeBuilding)
                    {
                        var preview = LocalUpgradePreview.Build(snapshot, command, Loc.Current);
                        if (preview?.Quote != null) UpgradeDetails(body, preview, "auth.confirm", confirming: true);
                        PriceRows(body, snapshot, quote, "auth.confirm");
                    }
                    else Label(body, CostsText(snapshot, quote));
                    if (command.Action == LocalP1Action.CreateBuilding)
                        Label(body, Loc.Format("ui.auth_island.anchor", ("x", N(command.X)), ("y", N(command.Y)), ("r", N(command.Rotation))));
                    else
                    {
                        var building = snapshot.Buildings.FirstOrDefault(b => b.Id == command.TargetId);
                        if (building != null)
                            Label(body, Loc.Format("ui.auth_island.anchor", ("x", N(building.X)),
                                ("y", N(building.Y)), ("r", N(building.Rotation))));
                    }
                }
                else Label(body, Loc.Get("ui.local_p1.quote." + quoteBlock));
                Label(body, Loc.Get("ui.local_p1.server_checks"));
            }
            var confirm = Button(body, Loc.Get("ui.btn.confirm"), "auth.confirm", () =>
            {
                if (!ReferenceEquals(_confirmAction, command) || CommandReason(snapshot, command, !care) != null) return;
                if (!_ctx.Bus.SendLocalP1(command)) return;
                if (care) { CancelConfirmation(); OpenPanel(PanelView.Overview); }
                else ClearSelection();
            }, true, true);
            BindEnabled(confirm, body, () => CommandReason(snapshot, command, !care));
            Button(body, Loc.Get("ui.btn.cancel"), "auth.cancel", () =>
            {
                if (ReferenceEquals(_confirmAction, command)) CancelConfirmation();
            }, modal: true);
        }

        string CostsText(SliceSnapshot snapshot, LocalBuildingQuote quote)
        {
            var lines = new List<string> { Loc.Format("ui.local_p1.cost", ("cost", quote.Cost.Count == 0 ? Loc.Get("ui.local_p1.free") :
                string.Join(" · ", quote.Cost.Select(c => Loc.Get("res." + c.res) + " " + N(c.amount))))) };
            foreach (var cost in LocalConstructionPresentation.Costs(snapshot, quote))
                lines.Add(Loc.Format(cost.Enough ? "ui.local_p1.budget" : "ui.local_p1.budget_short", ("resource", Loc.Get("res." + cost.Resource)),
                    ("need", N(cost.Needed)), ("available", cost.Known ? N(cost.Available) : T("value_unavailable"))));
            return string.Join("\n", lines);
        }

        LocalActionReceipt VisibleReceipt(SliceSnapshot snapshot)
        {
            if (_ctx.Bus.LocalBusy || !_ctx.GameState.CanWrite || _ctx.GameState.Pending || !snapshot.ServerReady) return null;
            var receipt = _ctx.GameState.LastAction;
            return receipt != null && receipt.Matches(snapshot) ? receipt : null;
        }

        bool HasUndismissedFeedback(SliceSnapshot snapshot)
        {
            if (snapshot == null) return false;
            var receipt = VisibleReceipt(snapshot);
            return receipt != null && receipt.RequestId != _dismissedReceipt &&
                LocalConstructionPresentation.Feedback(receipt, Loc.Current) != null;
        }

        void BuildFeedback(Transform body, SliceSnapshot snapshot)
        {
            var receipt = VisibleReceipt(snapshot);
            var feedback = LocalConstructionPresentation.Feedback(receipt, Loc.Current);
            if (feedback == null) return;
            Label(body, Loc.Get("ui.local_p1.last_result") + " · " + feedback.Title, true, "auth.receipt.title");
            Label(body, feedback.Body, id: "auth.receipt.body");
            if (feedback.Hint != null) Label(body, feedback.Hint);
            if (receipt.Feed != null && snapshot.ActiveDragons.Any(d => d.Id == receipt.Feed.DragonId))
                Button(body, Loc.Get("ui.local_care.view_dragon"), "auth.receipt.dragon", () => Select("dragon", receipt.Feed.DragonId));
            if (feedback.Destination == LocalActionDestination.Jobs && _panelView != PanelView.Jobs)
                Button(body, Loc.Get("ui.local_p1.view_jobs"), "auth.receipt.jobs", () => OpenPanel(PanelView.Jobs));
            if (feedback.Destination == LocalActionDestination.Quests && _panelView != PanelView.Quests)
                Button(body, Loc.Get("ui.local_p1.view_quests"), "auth.receipt.quests", () => OpenPanel(PanelView.Quests));
            if (feedback.Destination == LocalActionDestination.Build && _panelView != PanelView.Build)
                Button(body, Loc.Get("ui.local_p1.edit_build"), "auth.receipt.build", () => OpenPanel(PanelView.Build));
        }

        void ObserveFeedReceipt(SliceSnapshot snapshot)
        {
            if (_receiptUid != snapshot.Uid) { _receiptUid = snapshot.Uid; _seenFeedReceipts.Clear(); }
            var receipt = VisibleReceipt(snapshot);
            if (receipt == null || !receipt.Committed || receipt.Endpoint != "dragon.feed" || receipt.Feed == null || receipt.Feed.ConsumedFood <= 0 ||
                !_seenFeedReceipts.Add(receipt.RequestId)) return;
            if (_visible) Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Feed);
            // Observe even while hidden or reduced-motion: reopening a profile
            // or reconciling the same request is not another feeding event.
            if (!_visible || DisplaySettings.ReducedMotion) return;
            if (_world.Fed(receipt.Feed.DragonId)) return;
            if (_panelView != PanelView.Overview || _kind != "dragon" || _id != receipt.Feed.DragonId ||
                _preview == null || _previewStage == null || _previewCamera == null || _previewImage == null) return;
            _canvas.Reveal(_previewImage.rectTransform);
            var burst = Hearts.Burst(_previewStage.transform, _previewStage.transform.InverseTransformPoint(_preview.Top));
            if (burst != null) burst.gameObject.AddComponent<AuthoritativePreviewHearts>().PreviewCamera = _previewCamera;
        }

        void BuildTutorial(Transform body, SliceSnapshot snapshot)
        {
            int step = snapshot.CompletedSteps.Length;
            Label(body, Loc.Format("ui.auth_island.step", ("n", N(step))));
            if (step == 1) Label(body, T("intro_timer"));
            if (step == 5) Label(body, T("hatch_timer"));
            var last = _ctx.GameState.LastAction;
            if (last != null && last.Matches(snapshot) && !last.Committed && last.Endpoint == _ctx.GameState.NextEndpoint)
                Label(body, Loc.Has("error." + last.ErrorCode) ? Loc.Get("error." + last.ErrorCode) : Loc.Get("ui.local_p1.rejected"));
            if (step == 2) Label(body, T("server_name"));
            if (step == 3) Label(body, T("no_position"));
            if (step == 7) Label(body, T("server_build"));
            var button = Button(body, T("step." + (step + 1)), "auth.tutorial.next", () =>
            {
                if (!_ctx.Bus.LocalBusy && AuthoritativeIslandProjection.PresentedAction(_ctx.GameState, snapshot, _kind, _id) == IslandActionBlock.None)
                    _ctx.Startup.NextIslandTutorial(snapshot, _kind, _id);
            }, true);
            BindEnabled(button, body, () =>
            {
                if (_ctx.Bus.LocalBusy) return BusyReason();
                var block = AuthoritativeIslandProjection.PresentedAction(_ctx.GameState, snapshot, _kind, _id);
                if (block == IslandActionBlock.SelectTarget)
                    return T(step == 4 ? "select_nest" : step == 5 ? "select_job" : step == 8 ? "select_farm" : "select_dragon");
                if (block == IslandActionBlock.MissingTarget) return T("missing_target");
                if (block == IslandActionBlock.WaitRead) return T("wait_read");
                return block == IslandActionBlock.None ? null : T("read_only");
            });
        }

        void SyncPreview(SliceSnapshot snapshot)
        {
            if (_panelView != PanelView.Overview || (_kind == "dragon" && _world.DragonTop(_id).HasValue))
            {
                ReleasePreview();
                return;
            }
            var dragon = _kind == "dragon" ? snapshot.ActiveDragons.FirstOrDefault(x => x.Id == _id) : null;
            if (!AuthoritativeIslandProjection.TryDragonPreview(snapshot, dragon, out var model)) { ReleasePreview(); return; }
            string key = dragon.Id + "|" + dragon.SpeciesId + "|" + dragon.Age + "|" + Skin.Id;
            if (_preview != null && _previewKey == key) return;
            ReleasePreview();
            _previewKey = key;
            // The read supplies no dragon coordinates. This is an isolated
            // display stage, never a walking dragon or assignment on the island.
            _previewStage = new GameObject("DragonModelPreview");
            _previewStage.transform.SetParent(_host, false);
            _previewStage.transform.localPosition = new Vector3(10000, 0, 10000);
            _preview = WorldDragon.Create(_previewStage.transform, model);
            _preview.Bind(model, false);
            _preview.enabled = false;
            _preview.transform.localRotation = Quaternion.Euler(0, 155, 0);
            var go = new GameObject("DragonPreviewCamera");
            go.transform.SetParent(_previewStage.transform, false);
            _previewCamera = go.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = Tokens.Pal("world.sky", "#2E7FB8");
            _previewCamera.orthographic = true;
            _previewCamera.orthographicSize = Mathf.Max(1.35f, _preview.HeadHeight * 1.15f);
            _previewCamera.nearClipPlane = .1f;
            _previewCamera.farClipPlane = 20;
            go.transform.localPosition = new Vector3(3.5f, 2.1f, -5f);
            go.transform.LookAt(_previewStage.transform.position + Vector3.up * (_preview.HeadHeight * .5f));
            _previewTexture = new RenderTexture(384, 256, 16);
            _previewTexture.Create();
            _previewCamera.targetTexture = _previewTexture;
        }

        void ReleasePreview()
        {
            if (_previewImage != null) _previewImage.texture = null;
            if (_previewCamera != null) { _previewCamera.enabled = false; _previewCamera.targetTexture = null; }
            if (_previewStage != null) { _previewStage.SetActive(false); UnityEngine.Object.Destroy(_previewStage); }
            if (_previewTexture != null) { _previewTexture.Release(); UnityEngine.Object.Destroy(_previewTexture); }
            _preview = null;
            _previewStage = null;
            _previewCamera = null;
            _previewTexture = null;
            _previewKey = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            InterruptCourier();
            _disposed = true;
            ClearRestDraft();
            _visible = false;
            EndPlacement();
            _bindings.Clear();
            ClearWork();
            DisposeLandscape();
            ReleasePreview();
            if (_world != null)
            {
                _world.Camera.InputEnabled = false;
                _world.Camera.Tapped -= OnTap;
                _world.Camera.ExternalUi = null;
                _world.SetSceneVisible(false);
                UnityEngine.Object.Destroy(_world.gameObject);
            }
            _world = null;
            _canvas.Dispose();
        }
    }
}
#endif
