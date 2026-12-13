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
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;

namespace Dravio.App
{
    // Editor-only presentation of the verified vertical slice. No legacy
    // IslandState, no fake transport, no writes from selection/camera/rendering.
    internal sealed class AuthoritativeIslandView : IDisposable
    {
        readonly GameContext _ctx;
        readonly Transform _host;
        readonly ReadPresentationClock _clock = new ReadPresentationClock(() => Time.realtimeSinceStartupAsDouble);
        IslandWorld _world;
        SliceSnapshot _shown;
        string _kind, _id;
        bool _visible, _dirty;
        Vector2 _scroll, _hudScroll;
        WorldDragon _preview;
        GameObject _previewStage;
        Camera _previewCamera;
        RenderTexture _previewTexture;
        string _previewKey;
        GUIStyle _label, _button, _header, _field;
        float _styleScale;
        LocalP1Command _confirmAction;
        SliceSnapshot _confirmSnapshot;
        enum PanelView { Overview, Build, Jobs, Quests }
        PanelView _panelView;
        string _selectionNotice;
        string _buildDefinition, _buildX = "", _buildY = "";
        int _buildRotation;
        string _feedQuantity = "1";

        internal bool Prepared => _world != null && _shown != null && CanShow(_ctx.GameState.Snapshot);
        internal bool HasSelection => _id != null || _confirmAction != null || _panelView != PanelView.Overview;
        internal bool InputEnabled => _visible && _world?.Camera.InputEnabled == true;

        internal AuthoritativeIslandView(GameContext ctx, Transform host)
        {
            if (ctx == null || ctx.GameState == null || ctx.State != null || ctx.Bus == null)
                throw new ArgumentException("Authoritative context required");
            _ctx = ctx; _host = host;
        }

        internal void ClearSelection()
        {
            _kind = _id = null; _dirty = true; ReleasePreview();
            _confirmAction = null; _confirmSnapshot = null; _panelView = PanelView.Overview; _selectionNotice = null;
            _scroll = Vector2.zero; _feedQuantity = "1";
        }

        internal void Back()
        {
            if (_confirmAction != null) { _confirmAction = null; _confirmSnapshot = null; }
            else if (_panelView != PanelView.Overview) OpenPanel(PanelView.Overview);
            else ClearSelection();
        }

        void OpenPanel(PanelView panel)
        {
            _panelView = panel; _scroll = Vector2.zero; _selectionNotice = null;
            if (_world != null) _world.Camera.InputEnabled = _visible && _confirmAction == null && panel != PanelView.Build;
        }

        bool CanShow(SliceSnapshot s) => s != null && !_ctx.GameState.TakeoverRequired &&
            !_ctx.GameState.CanRecoverTakeover && (s.ServerReady || _world != null);

        internal void Update(bool show)
        {
            var s = _ctx.GameState.Snapshot;
            _clock.TryNow(_ctx.GameState, out _);
            _visible = show && CanShow(s);
            if (!CanShow(s))
            {
                if (_world != null) _world.SetSceneVisible(false);
                ReleasePreview();
                if (s == null || _ctx.GameState.TakeoverRequired || _ctx.GameState.CanRecoverTakeover) ClearSelection();
                return;
            }
            if (_world == null)
            {
                _world = IslandWorld.Create(authoritative: true);
                _world.transform.SetParent(_host, false);
                _world.Camera.ExternalUi = IsHud;
                _world.Camera.Tapped += OnTap;
                _dirty = true;
            }
            // Build/sync the verified scene during boot, but keep its input
            // fenced while any exclusive surface owns the screen.
            _world.SetSceneVisible(_visible);
            _world.Camera.InputEnabled = _visible && _confirmAction == null && _panelView != PanelView.Build;
            bool changed = _shown == null || _shown.Uid != s.Uid || _shown.Epoch != s.Epoch ||
                _shown.Revision != s.Revision || _shown.AsOfMilliseconds != s.AsOfMilliseconds ||
                _shown.ConfigVersion != s.ConfigVersion;
            if (_shown != null && (_shown.Uid != s.Uid || _shown.Epoch != s.Epoch)) ClearSelection();
            if (_id != null && !AuthoritativeIslandProjection.HasSelection(s, _kind, _id))
            {
                bool wasJob = _kind == "job";
                ClearSelection();
                _selectionNotice = wasJob ? "job_changed" : "selection_changed";
            }
            _shown = s;
            if (changed || _dirty)
            {
                var models = new List<SceneBuildingVM>();
                foreach (var row in s.Buildings)
                    if (AuthoritativeIslandProjection.TryBuilding(s, row, Loc.Current, out var vm)) models.Add(vm);
                _world.Sync(models, _kind == "building" ? _id : null);
                // Active dragon models are displayed on a separate preview stage:
                // no authoritative world coordinates are present in the snapshot.
                _dirty = false;
            }
            if (_visible) SyncPreview(s); else ReleasePreview();
        }

        void Select(string kind, string id)
        {
            var s = _ctx.GameState.Snapshot;
            if (!_visible || !AuthoritativeIslandProjection.HasSelection(s, kind, id)) return;
            if (_kind != kind || _id != id) { _kind = kind; _id = id; _dirty = true; _feedQuantity = "1"; }
            OpenPanel(PanelView.Overview);
            if (kind == "building")
            {
                var p = _world.CenterOf(id);
                if (p.HasValue) _world.FocusPoint(p.Value);
            }
        }

        void OnTap(Vector2 screen)
        {
            if (!_visible || _confirmAction != null || _panelView == PanelView.Build || IsHud(screen)) return;
            var id = _world.Pick(screen);
            if (id != null) Select("building", id); else ClearSelection();
        }

        // Same UI geometry is used for drawing and camera input rejection.
        float Scale => Mathf.Max(0.5f, Screen.height / 432f);
        Rect Safe
        {
            get { var r = IntegrationSafeArea.Current(8f * Scale); return new Rect(r.x / Scale, r.y / Scale, r.width / Scale, r.height / Scale); }
        }
        float HeaderHeight => Mathf.Min(Safe.height * 0.38f, 84f * DisplaySettings.TextScale);
        Rect Header { get { var r = Safe; return new Rect(r.x, r.y, r.width, HeaderHeight); } }
        Rect Panel { get { var r = Safe; return new Rect(r.x, r.y + HeaderHeight + 4f, Mathf.Min(r.width * 0.47f, 310f),
            Mathf.Max(0f, r.height - HeaderHeight - 4f)); } }
        bool IsHud(Vector2 screen)
        {
            var p = new Vector2(screen.x / Scale, (Screen.height - screen.y) / Scale);
            return Header.Contains(p) || Panel.Contains(p);
        }

        void Styles()
        {
            float t = DisplaySettings.TextScale;
            if (_label != null && Mathf.Approximately(t, _styleScale)) return;
            _styleScale = t;
            _label = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = Mathf.RoundToInt(15 * t) };
            _header = new GUIStyle(_label) { fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { wordWrap = true, fontSize = Mathf.RoundToInt(15 * t) };
            _field = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(15 * t) };
        }
        void Label(string text) => GUILayout.Label(text, _label);
        bool Button(string text) => GUILayout.Button(text, _button, GUILayout.MinHeight(Mathf.Max(48, _button.CalcHeight(new GUIContent(text), Panel.width - 30))));
        string T(string suffix) => Loc.Get("ui.auth_island." + suffix);
        string N(long n, NumberStyle style = NumberStyle.Full) => Fmt.Number(n, style, Loc.Current);
        string BuildingName(SliceSnapshot s, SliceSnapshot.BuildingRow b)
            => AuthoritativeIslandPresentation.BuildingName(s, b, Loc.Current);
        string SpeciesName(SliceSnapshot s, string speciesId)
            => AuthoritativeIslandPresentation.SpeciesName(s, speciesId, Loc.Current);
        string LevelName(string name, long level)
            => Loc.Format("ui.bld.title", ("name", name), ("n", N(level)));
        string SelectedLabel(string kind, string id, string text)
            => _kind == kind && _id == id ? Loc.Format("ui.auth_island.selected_row", ("name", text)) : text;
        void Identity(string id) => Label(Loc.Format("ui.auth_island.identity", ("id", id)));

        internal bool Draw(Action openDiagnostics, Action drawIdentity = null)
        {
            if (!_visible || !CanShow(_ctx.GameState.Snapshot) || _shown == null) return false;
            var oldMatrix = GUI.matrix;
            var oldEnabled = GUI.enabled;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            try
            {
                Styles();
                var s = _shown;
                long? serverNow = _clock.TryNow(_ctx.GameState, out var clockNow) ? clockNow : (long?)null;
                GUILayout.BeginArea(Header, GUI.skin.box);
                _hudScroll = GUILayout.BeginScrollView(_hudScroll);
                GUILayout.Label(T("title") + " · " + Loc.Format("ui.auth_island.hq", ("n", N(s.HqLevel))) +
                    " · " + Loc.Format("ui.auth_island.step", ("n", N(s.CompletedSteps.Length))), _header);
                // Wrap exact server wallet values, never add receipt deltas or infer production.
                Label(string.Join("   ·   ", s.Wallet.Select(w => Loc.Get("res." + w.Id) + " " + N(w.Amount, NumberStyle.Hud))));
                if (!_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy) Label(T("read_only"));
                LocalConnectionNotice.Draw(_ctx, _label);
                drawIdentity?.Invoke();
                GUILayout.EndScrollView();
                GUILayout.EndArea();

                GUILayout.BeginArea(Panel, GUI.skin.box);
                _scroll = GUILayout.BeginScrollView(_scroll);
                GUI.enabled = !_ctx.Bus.LocalBusy;
                if (Button(T("refresh"))) _ctx.Bus.LocalAction(LocalOperation.Refresh);
                if (_ctx.GameState.Pending && Button(Loc.Get("ui.btn.retry"))) _ctx.Bus.LocalAction(LocalOperation.RetryPending);
                GUI.enabled = true;
                if (Button(T("diagnostics"))) openDiagnostics?.Invoke();
                Label("Epoch " + N(s.Epoch) + " · Revision " + N(s.Revision));
                Label(T("presentation_only"));
                if (!_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy) Label(T("read_only"));
                foreach (var w in s.Wallet.Where(w => w.Reserved > 0))
                    Label(Loc.Get("res." + w.Id) + " · " + Loc.Format("ui.auth_island.reserved", ("n", N(w.Reserved))));
                DrawTutorial(s);
                DrawFeedback();
                if (_confirmAction != null)
                {
                    DrawConfirmation();
                    GUILayout.EndScrollView(); GUILayout.EndArea();
                    return true;
                }
                if (_panelView != PanelView.Overview)
                {
                    if (Button(Loc.Get("ui.local_p1.back_overview"))) OpenPanel(PanelView.Overview);
                    switch (_panelView)
                    {
                        case PanelView.Build: DrawBuild(s); break;
                        case PanelView.Jobs: DrawJobs(s, serverNow); break;
                        case PanelView.Quests: DrawQuests(s); break;
                    }
                    GUILayout.EndScrollView(); GUILayout.EndArea();
                    return true;
                }
                if (s.CompletedSteps.Length == 11) DrawPostTutorialNavigation(s);
                if (_selectionNotice != null) Label(T(_selectionNotice));
                if (_id != null && Button(T("clear_selection"))) ClearSelection();
                if (_id == null) Label(T("select_hint"));
                if (_kind == "building")
                {
                    var row = s.Buildings.FirstOrDefault(x => x.Id == _id);
                    if (row != null)
                    {
                        Label(T("selected_building"));
                        GUILayout.Label(LevelName(BuildingName(s, row), row.Level), _header);
                        Identity(row.Id);
                        Label(Loc.Format("ui.auth_island.anchor", ("x", N(row.X)), ("y", N(row.Y)), ("r", N(row.Rotation))));
                        if (row.BufferResource != null)
                            Label(Loc.Format("ui.auth_island.stored_resource", ("resource", Loc.Get("res." + row.BufferResource)), ("n", N(row.BufferAmount))));
                        if (!AuthoritativeIslandProjection.TryBuilding(s, row, Loc.Current, out _)) Label(T("unknown_model"));
                        if (s.CompletedSteps.Length == 11)
                        {
                            if (row.BufferResource != null)
                                ActionButton(LocalP1Command.At(s, LocalP1Action.CollectBuilding, row.Id), Loc.Get("ui.local_p1.collect"), false);
                            ActionButton(LocalP1Command.At(s, LocalP1Action.UpgradeBuilding, row.Id),
                                Loc.Format("ui.local_p1.upgrade", ("n", N(row.Level + 1))), true);
                        }
                        foreach (var job in s.Jobs.Where(j => j.TargetId == row.Id))
                            if (Button(Loc.Get("ui.local_p1.view_job") + " · " + AuthoritativeIslandPresentation.JobTime(job, serverNow, Loc.Current)))
                                Select("job", job.Id);
                    }
                }
                if (_kind == "dragon")
                {
                    var d = s.ActiveDragons.FirstOrDefault(x => x.Id == _id);
                    if (d != null)
                    {
                        Label(T("selected_dragon"));
                        GUILayout.Label(LevelName(SpeciesName(s, d.SpeciesId), d.Level), _header);
                        Label(T("preview"));
                        if (_previewTexture != null && _preview != null)
                        {
                            var rect = GUILayoutUtility.GetAspectRect(1.5f, GUILayout.ExpandWidth(true));
                            GUI.DrawTexture(rect, _previewTexture, ScaleMode.ScaleToFit);
                        }
                        else Label(T("unknown_model"));
                        Label(Loc.Format("ui.auth_island.dragon_stage", ("age", AuthoritativeIslandPresentation.Age(d.Age, Loc.Current))));
                        Label(Loc.Format("ui.auth_island.dragon_activity", ("activity", AuthoritativeIslandPresentation.Activity(d.Activity, Loc.Current))));
                        Label(Loc.Format("ui.auth_island.dragon_satiety", ("n", AuthoritativeIslandPresentation.Stat(d.SatietyMilli, Loc.Current))));
                        Label(Loc.Format("ui.auth_island.dragon_energy", ("n", AuthoritativeIslandPresentation.Stat(d.EnergyMilli, Loc.Current))));
                        Label(Loc.Format("ui.auth_island.dragon_health", ("n", AuthoritativeIslandPresentation.Stat(d.HealthMilli, Loc.Current))));
                        Identity(d.Id);
                        if (s.CompletedSteps.Length == 11) DrawCare(s, d);
                    }
                }
                if (_kind == "job")
                {
                    var j = s.Jobs.FirstOrDefault(x => x.Id == _id);
                    if (j != null)
                    {
                        Label(T("selected_job"));
                        GUILayout.Label(AuthoritativeIslandPresentation.JobKind(j.Kind, Loc.Current), _header);
                        Label(Loc.Format("ui.auth_island.job_target", ("name", AuthoritativeIslandPresentation.JobTarget(s, j, Loc.Current))));
                        Label(AuthoritativeIslandPresentation.JobState(j.State, Loc.Current));
                        Label(AuthoritativeIslandPresentation.JobTime(j, serverNow, Loc.Current));
                        Identity(j.Id);
                        if (s.Buildings.Any(b => b.Id == j.TargetId) && Button(Loc.Get("ui.local_p1.view_building")))
                            Select("building", j.TargetId);
                        else if (j.Kind == "build" && !s.Buildings.Any(b => b.Id == j.TargetId))
                            Label(Loc.Get("ui.local_p1.job_unpublished"));
                        GUI.enabled = !_ctx.Bus.LocalBusy;
                        if (Button(Loc.Get("ui.local_p1.refresh_job"))) _ctx.Bus.LocalAction(LocalOperation.Refresh);
                        GUI.enabled = true;
                    }
                }

                DrawJobs(s, serverNow);
                GUILayout.Label(T("buildings"), _header);
                if (s.Buildings.Length == 0) Label(T("no_buildings"));
                foreach (var row in s.Buildings)
                    if (Button(SelectedLabel("building", row.Id, LevelName(BuildingName(s, row), row.Level) + " · (" + N(row.X) + ", " + N(row.Y) + ")")))
                        Select("building", row.Id);
                GUILayout.Label(T("dragons"), _header);
                Label(Loc.Format("ui.auth_island.dragon_counts", ("active", N(s.ActiveDragons.Length)), ("owned", N(s.OwnedCount))));
                if (s.ActiveDragons.Length == 0) Label(T("no_dragons"));
                foreach (var row in s.ActiveDragons)
                    if (Button(SelectedLabel("dragon", row.Id, LevelName(SpeciesName(s, row.SpeciesId), row.Level) + " · " +
                        AuthoritativeIslandPresentation.Age(row.Age, Loc.Current)))) Select("dragon", row.Id);
                GUILayout.Label(T("eggs") + " " + N(s.Eggs.Length), _header);
                if (s.Eggs.Length == 0) Label(T("no_eggs"));
                foreach (var row in s.Eggs)
                {
                    Label(Loc.Format("ui.auth_island.egg_name", ("name", SpeciesName(s, row.SpeciesId))));
                    Identity(row.Id);
                }
                if (s.CompletedSteps.Length != 11) Label(T("no_write"));
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            finally { GUI.matrix = oldMatrix; GUI.enabled = oldEnabled; }
            return true;
        }

        void ActionButton(LocalP1Command command, string label, bool confirm)
        {
            var block = _ctx.Bus.LocalP1Block(command);
            var quoteBlock = LocalQuoteBlock.None;
            bool quote = !confirm || LocalBuildingQuote.TryGet(_shown, command, out _, out quoteBlock);
            GUI.enabled = block == LocalP1Block.None && quote;
            if (Button(label))
            {
                if (confirm) { _confirmAction = command.Copy(); _confirmSnapshot = _shown; _scroll = Vector2.zero; _world.Camera.InputEnabled = false; }
                else _ctx.Bus.SendLocalP1(command);
            }
            GUI.enabled = true;
            if (block != LocalP1Block.None) Label(Loc.Get("ui.local_p1.block." + block));
            else if (!quote) Label(Loc.Get("ui.local_p1.quote." + quoteBlock));
        }

        void DrawConfirmation()
        {
            var command = _confirmAction;
            if (command.Action == LocalP1Action.FeedDragon) { DrawCareConfirmation(command); return; }
            bool quoted = LocalBuildingQuote.TryGet(_confirmSnapshot, command, out var quote, out var quoteBlock);
            GUILayout.Label(Loc.Get(command.Action == LocalP1Action.CreateBuilding ? "ui.local_p1.confirm_build" : "ui.local_p1.confirm_upgrade"), _header);
            if (quoted)
            {
                Label(LevelName(quote.Definition.Name.Get(Loc.Current), quote.TargetLevel));
                DrawCosts(_confirmSnapshot, quote);
                if (command.Action == LocalP1Action.CreateBuilding)
                    Label(Loc.Format("ui.auth_island.anchor", ("x", N(command.X)), ("y", N(command.Y)), ("r", N(command.Rotation))));
                else Identity(command.TargetId);
            }
            else Label(Loc.Get("ui.local_p1.quote." + quoteBlock));
            Label(Loc.Get("ui.local_p1.server_checks"));
            var block = _ctx.Bus.LocalP1Block(command);
            bool afford = quoted && LocalConstructionPresentation.CanAfford(_confirmSnapshot, quote);
            GUI.enabled = block == LocalP1Block.None && quoted && afford;
            if (Button(Loc.Get("ui.btn.confirm")) && _ctx.Bus.SendLocalP1(command))
            { _confirmAction = null; _confirmSnapshot = null; OpenPanel(PanelView.Overview); }
            GUI.enabled = true;
            if (block != LocalP1Block.None) Label(Loc.Get("ui.local_p1.block." + block));
            else if (quoted && !afford) Label(Loc.Get("ui.local_p1.budget_blocked"));
            if (Button(Loc.Get("ui.btn.cancel"))) { _confirmAction = null; _confirmSnapshot = null; }
        }

        void DrawCare(SliceSnapshot s, SliceSnapshot.DragonRow dragon)
        {
            GUILayout.Label(Loc.Get("ui.local_care.title"), _header);
            Label(Loc.Get("ui.local_care.quantity"));
            _feedQuantity = GUILayout.TextField(_feedQuantity, 24, _field, GUILayout.MinHeight(48));
            var input = LocalDragonCarePresentation.Draft(s, dragon.Id, _feedQuantity, out var command);
            var cost = LocalDragonCarePresentation.Cost(s, command?.FoodQuantity ?? 0);
            Label(Loc.Format("ui.local_care.available", ("n", cost.Known ? N(cost.Available) : T("value_unavailable"))));
            if (command != null) Label(Loc.Format("ui.local_care.cost", ("n", N(command.FoodQuantity))));
            Label(Loc.Get("ui.local_care.full"));
            Label(Loc.Get("ui.local_care.scope"));
            Label(Loc.Get("ui.local_care.read_state"));
            var block = input == LocalP1Block.None ? _ctx.Bus.LocalP1Block(command) : input;
            GUI.enabled = block == LocalP1Block.None;
            if (Button(Loc.Get("ui.local_care.review")))
            {
                _confirmAction = command.Copy(); _confirmSnapshot = s;
                _scroll = Vector2.zero; _world.Camera.InputEnabled = false;
            }
            GUI.enabled = true;
            if (block != LocalP1Block.None) Label(Loc.Get("ui.local_p1.block." + block));
        }

        void DrawCareConfirmation(LocalP1Command command)
        {
            GUILayout.Label(Loc.Get("ui.local_care.confirm"), _header);
            var dragon = _confirmSnapshot?.ActiveDragons.FirstOrDefault(d => d.Id == command.TargetId);
            if (dragon != null)
                Label(LevelName(SpeciesName(_confirmSnapshot, dragon.SpeciesId), dragon.Level));
            Identity(command.TargetId);
            Label(Loc.Format("ui.local_care.cost", ("n", N(command.FoodQuantity))));
            var cost = LocalDragonCarePresentation.Cost(_confirmSnapshot, command.FoodQuantity);
            Label(Loc.Format("ui.local_care.available", ("n", cost.Known ? N(cost.Available) : T("value_unavailable"))));
            Label(Loc.Get("ui.local_care.full"));
            Label(Loc.Get("ui.local_care.scope"));
            var block = _ctx.Bus.LocalP1Block(command);
            GUI.enabled = block == LocalP1Block.None;
            if (Button(Loc.Get("ui.btn.confirm")) && _ctx.Bus.SendLocalP1(command))
            { _confirmAction = null; _confirmSnapshot = null; OpenPanel(PanelView.Overview); }
            GUI.enabled = true;
            if (block != LocalP1Block.None) Label(Loc.Get("ui.local_p1.block." + block));
            if (Button(Loc.Get("ui.btn.cancel"))) { _confirmAction = null; _confirmSnapshot = null; }
        }

        void DrawCosts(SliceSnapshot s, LocalBuildingQuote quote)
        {
            Label(Loc.Format("ui.local_p1.cost", ("cost", quote.Cost.Count == 0 ? Loc.Get("ui.local_p1.free") :
                string.Join(" · ", quote.Cost.Select(c => Loc.Get("res." + c.res) + " " + N(c.amount))))));
            foreach (var cost in LocalConstructionPresentation.Costs(s, quote))
                Label(Loc.Format(cost.Enough ? "ui.local_p1.budget" : "ui.local_p1.budget_short",
                    ("resource", Loc.Get("res." + cost.Resource)), ("need", N(cost.Needed)),
                    ("available", cost.Known ? N(cost.Available) : T("value_unavailable"))));
        }

        void DrawFeedback()
        {
            var feedback = LocalConstructionPresentation.Feedback(_ctx.GameState.LastAction, Loc.Current);
            if (feedback == null) return;
            GUILayout.Label(Loc.Get("ui.local_p1.last_result") + " · " + feedback.Title, _header);
            Label(feedback.Body);
            if (feedback.Hint != null) Label(feedback.Hint);
            // Navigation only; a committed receipt is not authority to start or
            // finish another job, identify a new target, or add any reward.
            if (_confirmAction != null) return;
            var feed = _ctx.GameState.LastAction?.Feed;
            if (feed != null && _shown.ActiveDragons.Any(d => d.Id == feed.DragonId) &&
                Button(Loc.Get("ui.local_care.view_dragon"))) Select("dragon", feed.DragonId);
            if (feedback.Destination == LocalActionDestination.Jobs && _panelView != PanelView.Jobs && Button(Loc.Get("ui.local_p1.view_jobs")))
                OpenPanel(PanelView.Jobs);
            if (feedback.Destination == LocalActionDestination.Quests && _panelView != PanelView.Quests && Button(Loc.Get("ui.local_p1.view_quests")))
                OpenPanel(PanelView.Quests);
            if (feedback.Destination == LocalActionDestination.Build && _panelView != PanelView.Build && Button(Loc.Get("ui.local_p1.edit_build")))
                OpenPanel(PanelView.Build);
        }

        void DrawPostTutorialNavigation(SliceSnapshot s)
        {
            Label(Loc.Get("ui.local_p1.scope"));
            if (Button(Loc.Get("ui.local_p1.build"))) OpenPanel(PanelView.Build);
            if (Button(Loc.Format("ui.local_p1.jobs_count", ("n", N(s.Jobs.Length))))) OpenPanel(PanelView.Jobs);
            if (Button(Loc.Format("ui.local_p1.quests_count", ("n", N(s.Quests.Count(q => q.Claimable && !q.Claimed))))))
                OpenPanel(PanelView.Quests);
        }

        void DrawJobs(SliceSnapshot s, long? serverNow)
        {
            GUILayout.Label(T("jobs"), _header);
            if (s.Jobs.Length == 0) Label(T("no_jobs"));
            foreach (var row in s.Jobs)
                if (Button(SelectedLabel("job", row.Id, AuthoritativeIslandPresentation.JobKind(row.Kind, Loc.Current) + " · " +
                    AuthoritativeIslandPresentation.JobTarget(s, row, Loc.Current) + "\n" +
                    AuthoritativeIslandPresentation.JobTime(row, serverNow, Loc.Current)))) Select("job", row.Id);
        }

        void DrawQuests(SliceSnapshot s)
        {
            GUILayout.Label(Loc.Get("ui.local_p1.quests"), _header);
            if (s.Quests.Length == 0) Label(Loc.Get("ui.local_p1.no_quests"));
            foreach (var q in s.Quests.OrderBy(q => q.Claimed ? 2 : q.Claimable ? 0 : 1).ThenBy(q => q.Id, StringComparer.Ordinal).ThenBy(q => q.PeriodId, StringComparer.Ordinal))
            {
                GUILayout.Label(LocalConstructionPresentation.QuestName(s, q, Loc.Current), _header);
                Label(LocalConstructionPresentation.QuestState(q, Loc.Current));
                Label(Loc.Format("ui.local_p1.quest_progress", ("n", N(q.Progress))));
                Label(Loc.Format("ui.local_p1.quest_period", ("period", LocalConstructionPresentation.QuestPeriod(q.PeriodId, Loc.Current))));
                Identity(q.Id);
                var command = LocalP1Command.At(s, LocalP1Action.ClaimQuest, q.Id); command.PeriodId = q.PeriodId;
                if (q.Claimable && !q.Claimed) ActionButton(command, Loc.Get("ui.btn.claim"), false);
            }
        }

        void DrawBuild(SliceSnapshot s)
        {
            GUILayout.Label(Loc.Get("ui.local_p1.build"), _header);
            if (s.ConfigVersion != 1) { Label(Loc.Get("ui.local_p1.quote.UnsupportedVersion")); return; }
            Label(Loc.Get("ui.local_p1.choose_building"));
            foreach (var def in Dravio.Domain.State.BuildingCatalog.P1.All.Where(d => !d.Prebuilt).OrderBy(d => d.TypeId))
                if (Button((def.TypeId == _buildDefinition ? "✓ " : "") + def.Name.Get(Loc.Current) + " · " +
                    Loc.Format("ui.bld.req_hq", ("n", N(def.UnlockHq))))) _buildDefinition = def.TypeId;
            Label(Loc.Get("ui.local_p1.choose_position"));
            Label(Loc.Get("ui.local_p1.coordinates"));
            Label(Loc.Get("ui.local_p1.x")); _buildX = GUILayout.TextField(_buildX, 12, _field, GUILayout.MinHeight(48));
            Label(Loc.Get("ui.local_p1.y")); _buildY = GUILayout.TextField(_buildY, 12, _field, GUILayout.MinHeight(48));
            Label(Loc.Get("ui.local_p1.choose_rotation"));
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int col = 0; col < 2; col++)
                {
                    int rotation = (row * 2 + col) * 90;
                    if (Button((rotation == _buildRotation ? "✓ " : "") + N(rotation) + "°")) _buildRotation = rotation;
                }
                GUILayout.EndHorizontal();
            }
            var input = LocalConstructionPresentation.Draft(s, _buildDefinition, _buildX, _buildY, _buildRotation, out var command);
            if (input == LocalBuildInput.None)
            {
                if (LocalBuildingQuote.TryGet(s, command, out var quote)) DrawCosts(s, quote);
                ActionButton(command, Loc.Get("ui.local_p1.review_build"), true);
            }
            else Label(Loc.Get("ui.local_p1.input." + input));
            if (Button(Loc.Get("ui.btn.cancel"))) OpenPanel(PanelView.Overview);
        }

        void DrawTutorial(SliceSnapshot s)
        {
            int step = s.CompletedSteps.Length;
            if (step >= 11) { Label(T("complete")); return; }
            if (step == 1) Label(T("intro_timer"));
            if (step == 5) Label(T("hatch_timer"));
            var last = _ctx.GameState.LastAction;
            if (last != null && !last.Committed && last.Endpoint == _ctx.GameState.NextEndpoint)
                Label(Loc.Has("error." + last.ErrorCode) ? Loc.Get("error." + last.ErrorCode) : Loc.Get("ui.local_p1.rejected"));
            if (step == 2) Label(T("server_name"));
            if (step == 3) Label(T("no_position"));
            if (step == 7) Label(T("server_build"));
            var block = AuthoritativeIslandProjection.PresentedAction(_ctx.GameState, s, _kind, _id);
            GUI.enabled = !_ctx.Bus.LocalBusy && block == IslandActionBlock.None;
            if (Button("TUT_" + (step + 1).ToString("D3") + " · " + T("step." + (step + 1))))
                _ctx.Startup.NextIslandTutorial(s, _kind, _id);
            GUI.enabled = true;
            if (block == IslandActionBlock.SelectTarget)
            {
                string hint = step == 4 ? "select_nest" : step == 5 ? "select_job" :
                    step == 8 ? "select_farm" : "select_dragon";
                Label(T(hint));
            }
            else if (block == IslandActionBlock.MissingTarget) Label(T("missing_target"));
            else if (block == IslandActionBlock.WaitRead) Label(T("wait_read"));
            else if (block == IslandActionBlock.NotReady) Label(T("read_only"));
        }

        void SyncPreview(SliceSnapshot s)
        {
            var d = _kind == "dragon" ? s.ActiveDragons.FirstOrDefault(x => x.Id == _id) : null;
            if (!AuthoritativeIslandProjection.TryDragonPreview(s, d, out var vm)) { ReleasePreview(); return; }
            string key = d.Id + "|" + d.SpeciesId + "|" + d.Age + "|" + Skin.Id;
            if (_preview != null && _previewKey == key) return;
            ReleasePreview();
            _previewKey = key;
            // Isolated display stage far beyond the island camera. No collision,
            // walking, working assignment, or server position is represented.
            _previewStage = new GameObject("DragonModelPreview");
            _previewStage.transform.SetParent(_host, false);
            _previewStage.transform.localPosition = new Vector3(10000, 0, 10000);
            _preview = WorldDragon.Create(_previewStage.transform, vm);
            _preview.Bind(vm, false);
            _preview.enabled = false;
            _preview.transform.localRotation = Quaternion.Euler(0, 155, 0);
            var go = new GameObject("DragonPreviewCamera");
            go.transform.SetParent(_previewStage.transform, false);
            _previewCamera = go.AddComponent<Camera>();
            _previewCamera.clearFlags = CameraClearFlags.SolidColor;
            _previewCamera.backgroundColor = Tokens.Pal("world.sky", "#2E7FB8");
            _previewCamera.orthographic = true;
            _previewCamera.orthographicSize = Mathf.Max(1.35f, _preview.HeadHeight * 1.15f);
            _previewCamera.nearClipPlane = 0.1f; _previewCamera.farClipPlane = 20f;
            go.transform.localPosition = new Vector3(3.5f, 2.1f, -5f);
            go.transform.LookAt(_previewStage.transform.position + Vector3.up * (_preview.HeadHeight * 0.5f));
            _previewTexture = new RenderTexture(384, 256, 16);
            _previewTexture.Create();
            _previewCamera.targetTexture = _previewTexture;
        }

        void ReleasePreview()
        {
            if (_previewCamera != null) { _previewCamera.enabled = false; _previewCamera.targetTexture = null; }
            if (_previewStage != null) { _previewStage.SetActive(false); UnityEngine.Object.Destroy(_previewStage); }
            if (_previewTexture != null) { _previewTexture.Release(); UnityEngine.Object.Destroy(_previewTexture); }
            _preview = null; _previewStage = null; _previewCamera = null; _previewTexture = null; _previewKey = null;
        }

        public void Dispose()
        {
            ReleasePreview();
            if (_world != null)
            {
                if (_world.Camera != null) { _world.Camera.Tapped -= OnTap; _world.Camera.ExternalUi = null; }
                UnityEngine.Object.Destroy(_world.gameObject);
            }
            _world = null;
        }
    }
}
#endif
