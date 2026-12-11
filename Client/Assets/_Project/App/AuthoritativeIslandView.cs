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
        GUIStyle _label, _button, _header;
        float _styleScale;

        internal AuthoritativeIslandView(GameContext ctx, Transform host)
        {
            if (ctx == null || ctx.GameState == null || ctx.State != null || ctx.Bus == null)
                throw new ArgumentException("Authoritative context required");
            _ctx = ctx; _host = host;
        }

        internal void ClearSelection()
        {
            _kind = _id = null; _dirty = true; ReleasePreview();
        }

        bool CanShow(SliceSnapshot s) => s != null && !_ctx.GameState.TakeoverRequired &&
            !_ctx.GameState.CanRecoverTakeover && (s.ServerReady || _world != null);

        internal void Update(bool show)
        {
            var s = _ctx.GameState.Snapshot;
            _visible = show && CanShow(s);
            if (!_visible)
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
            _world.SetSceneVisible(true);
            bool changed = _shown == null || _shown.Uid != s.Uid || _shown.Epoch != s.Epoch ||
                _shown.Revision != s.Revision || _shown.AsOfMilliseconds != s.AsOfMilliseconds ||
                _shown.ConfigVersion != s.ConfigVersion;
            if (_shown != null && (_shown.Uid != s.Uid || _shown.Epoch != s.Epoch)) ClearSelection();
            if (_id != null && !AuthoritativeIslandProjection.HasSelection(s, _kind, _id)) ClearSelection();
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
            SyncPreview(s);
        }

        void Select(string kind, string id)
        {
            var s = _ctx.GameState.Snapshot;
            if (!_visible || !AuthoritativeIslandProjection.HasSelection(s, kind, id)) return;
            if (_kind != kind || _id != id) { _kind = kind; _id = id; _dirty = true; }
            if (kind == "building")
            {
                var p = _world.CenterOf(id);
                if (p.HasValue) _world.FocusPoint(p.Value);
            }
        }

        void OnTap(Vector2 screen)
        {
            if (!_visible || IsHud(screen)) return;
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
        }
        void Label(string text) => GUILayout.Label(text, _label);
        bool Button(string text) => GUILayout.Button(text, _button, GUILayout.MinHeight(Mathf.Max(48, _button.CalcHeight(new GUIContent(text), Panel.width - 30))));
        string T(string suffix) => Loc.Get("ui.auth_island." + suffix);
        string N(long n, NumberStyle style = NumberStyle.Full) => Fmt.Number(n, style, Loc.Current);
        string BuildingName(SliceSnapshot s, SliceSnapshot.BuildingRow b)
            => AuthoritativeIslandProjection.TryBuilding(s, b, Loc.Current, out var vm) ? vm.NameText : b.DefinitionId;

        internal bool Draw(Action openDiagnostics)
        {
            if (!_visible || !CanShow(_ctx.GameState.Snapshot) || _shown == null) return false;
            var oldMatrix = GUI.matrix;
            var oldEnabled = GUI.enabled;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            try
            {
                Styles();
                var s = _shown;
                GUILayout.BeginArea(Header, GUI.skin.box);
                _hudScroll = GUILayout.BeginScrollView(_hudScroll);
                GUILayout.Label(T("title") + " · " + Loc.Format("ui.auth_island.hq", ("n", N(s.HqLevel))) +
                    " · " + Loc.Format("ui.auth_island.step", ("n", N(s.CompletedSteps.Length))), _header);
                // Wrap exact server wallet values, never add receipt deltas or infer production.
                Label(string.Join("   ·   ", s.Wallet.Select(w => Loc.Get("res." + w.Id) + " " + N(w.Amount, NumberStyle.Hud))));
                if (!_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy) Label(T("read_only"));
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
                if (_id != null && Button(Loc.Get("ui.btn.close"))) ClearSelection();
                if (_kind == "building")
                {
                    var row = s.Buildings.FirstOrDefault(x => x.Id == _id);
                    if (row != null)
                    {
                        GUILayout.Label(BuildingName(s, row) + " · Lv " + N(row.Level), _header);
                        Label(row.Id);
                        Label(Loc.Format("ui.auth_island.anchor", ("x", N(row.X)), ("y", N(row.Y)), ("r", N(row.Rotation))));
                        if (row.BufferResource != null) Label(Loc.Get("res." + row.BufferResource) + " · " + Loc.Format("ui.auth_island.buffer", ("n", N(row.BufferAmount))));
                        if (!AuthoritativeIslandProjection.TryBuilding(s, row, Loc.Current, out _)) Label(T("unknown_model"));
                    }
                }
                if (_kind == "dragon")
                {
                    var d = s.ActiveDragons.FirstOrDefault(x => x.Id == _id);
                    if (d != null)
                    {
                        Label(T("preview"));
                        if (_previewTexture != null && _preview != null)
                        {
                            var rect = GUILayoutUtility.GetAspectRect(1.5f, GUILayout.ExpandWidth(true));
                            GUI.DrawTexture(rect, _previewTexture, ScaleMode.ScaleToFit);
                        }
                        else Label(T("unknown_model"));
                        Label(d.SpeciesId + " · Lv " + N(d.Level) + " · " + d.Age + " · " + d.Activity);
                        Label(d.Id);
                        Label("satiety: " + N(d.SatietyMilli) + " · energy: " + N(d.EnergyMilli) + " · health: " + N(d.HealthMilli) + " milli");
                    }
                }
                if (_kind == "job")
                {
                    var j = s.Jobs.FirstOrDefault(x => x.Id == _id);
                    if (j != null) { Label(j.Id + " · " + j.Kind + " · " + j.State); Label(j.TargetId ?? ""); }
                }

                GUILayout.Label(T("buildings"), _header);
                foreach (var row in s.Buildings)
                    if (Button(BuildingName(s, row) + " · Lv " + N(row.Level) + " · (" + row.X + ", " + row.Y + ")"))
                        Select("building", row.Id);
                GUILayout.Label(T("dragons") + " " + N(s.ActiveDragons.Length) + "/" + N(s.OwnedCount), _header);
                foreach (var row in s.ActiveDragons)
                    if (Button(row.SpeciesId + " · Lv " + N(row.Level) + " · " + row.Id)) Select("dragon", row.Id);
                GUILayout.Label(T("eggs") + " " + N(s.Eggs.Length), _header);
                foreach (var row in s.Eggs) Label(row.SpeciesId + " · " + row.Id);
                GUILayout.Label(T("jobs"), _header);
                foreach (var row in s.Jobs)
                    if (Button(row.Kind + " · " + row.State + " · " + row.Id)) Select("job", row.Id);
                Label(T("no_write"));
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            finally { GUI.matrix = oldMatrix; GUI.enabled = oldEnabled; }
            return true;
        }

        void DrawTutorial(SliceSnapshot s)
        {
            int step = s.CompletedSteps.Length;
            if (step >= 11) { Label(T("complete")); return; }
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
