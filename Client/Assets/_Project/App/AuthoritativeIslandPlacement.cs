#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        Action<Vector2> _placePointer;
        int _placementGeneration;
        bool _panMap;

        bool PlacementReady => OwnsSurface && _panelOpen && _panelView == PanelView.Build &&
            _placementGeneration == _generation && _confirmAction == null && _ctx.Bus.LocalP1Available &&
            !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending && _ctx.GameState.CanWrite &&
            _shown?.ConfigVersion == 1 && _shown.CompletedSteps?.Length == 11;

        void EndPlacement()
        {
            _panMap = false;
            _placePointer = null;
            if (_world == null) return;
            if (_world.Camera.PointerOverride != null)
            {
                _world.Camera.InputEnabled = false;
                _world.Camera.PointerOverride = null;
            }
            if (_world.GhostTop.HasValue) _world.HideGhost();
        }

        void SyncPlacementInput()
        {
            if (_world == null) return;
            var camera = _world.Camera;
            if (_panelView != PanelView.Build)
            {
                EndPlacement();
                camera.InputEnabled = OwnsSurface && _confirmAction == null;
                return;
            }
            bool ready = PlacementReady;
            var route = ready && !_panMap && !string.IsNullOrEmpty(_buildDefinition) ? _placePointer : null;
            if (camera.PointerOverride != route)
            {
                // Retire a gesture before switching between map pan and drag.
                camera.InputEnabled = false;
                camera.PointerOverride = route;
            }
            camera.InputEnabled = ready;
            if (!ready && _world.GhostTop.HasValue) _world.HideGhost();
        }

        void BuildConstruction(Transform body, SliceSnapshot snapshot)
        {
            Label(body, Loc.Get("ui.local_p1.build"), true);
            if (snapshot.ConfigVersion != 1) { Label(body, Loc.Get("ui.local_p1.quote.UnsupportedVersion")); return; }
            int generation = _placementGeneration = _generation;
            Label(body, Loc.Get("ui.local_p1.choose_building"));
            var choices = new List<(UiButton Button, string Id, string Name)>();
            var rotations = new List<(UiButton Button, int Value)>();
            Action update = null;
            InputField xField = null;
            foreach (var def in BuildingCatalog.P1.All.Where(d => !d.Prebuilt).OrderBy(d => d.TypeId))
            {
                string label = def.Name.Get(Loc.Current) + " · " + Loc.Format("ui.bld.req_hq", ("n", N(def.UnlockHq)));
                var button = Button(body, label, "auth.build.definition:" + def.TypeId, () =>
                {
                    _buildDefinition = def.TypeId;
                    _panMap = false;
                    SyncPlacementInput();
                    update();
                    _canvas.Reveal((RectTransform)xField.transform);
                });
                choices.Add((button, def.TypeId, label));
            }
            Label(body, Loc.Get("ui.local_p1.choose_position"));
            Label(body, Loc.Get("ui.local_p1.coordinates"));
            var pan = Button(body, "", "auth.build.pan", () =>
            {
                _panMap = !_panMap;
                SyncPlacementInput();
                update();
            });
            Label(body, Loc.Get("ui.local_p1.x"));
            xField = Input(body, _buildX, "auth.build.x", 12, value => { _buildX = value; update(); });
            Label(body, Loc.Get("ui.local_p1.y"));
            var yField = Input(body, _buildY, "auth.build.y", 12, value => { _buildY = value; update(); });
            Label(body, Loc.Get("ui.local_p1.choose_rotation"));
            var row = Ui.Node("Rotation", body);
            Ui.WrapRow(row, Tokens.TouchGap);
            foreach (int rotation in new[] { 0, 90, 180, 270 })
            {
                var button = Button(row, N(rotation) + "°", "auth.build.rotate:" + rotation,
                    () => { _buildRotation = rotation; update(); });
                Ui.FitWidth(button, Tokens.TouchMin);
                rotations.Add((button, rotation));
            }
            var costs = Label(body, "", id: "auth.build.cost");
            var reason = Label(body, "", id: "auth.build.reason");
            var review = Button(body, Loc.Get("ui.local_p1.review_build"), "auth.build.review", () =>
            {
                var input = LocalConstructionPresentation.Draft(snapshot, _buildDefinition, _buildX, _buildY, _buildRotation, out var command);
                if (input == LocalBuildInput.None && CommandReason(snapshot, command, true) == null) Review(snapshot, command);
            }, true);
            (string Type, int X, int Y, int Angle) drawn = default;
            update = () =>
            {
                foreach (var choice in choices)
                {
                    string text = (choice.Id == _buildDefinition ? "✓ " : "") + choice.Name;
                    if (choice.Button.Label.text != text) choice.Button.SetLabel(text);
                }
                foreach (var rotation in rotations)
                {
                    string text = (rotation.Value == _buildRotation ? "✓ " : "") + N(rotation.Value) + "°";
                    if (rotation.Button.Label.text != text) rotation.Button.SetLabel(text);
                }
                pan.gameObject.SetActive(!string.IsNullOrEmpty(_buildDefinition));
                string panLabel = _panMap ? Loc.Get("ui.local_p1.place_map") : Loc.Get("ui.local_p1.pan_map");
                if (pan.Label.text != panLabel) pan.SetLabel(panLabel);
                var input = LocalConstructionPresentation.Draft(snapshot, _buildDefinition, _buildX, _buildY, _buildRotation, out var command);
                string blocked = input == LocalBuildInput.None ? CommandReason(snapshot, command, true) : Loc.Get("ui.local_p1.input." + input);
                string costText = input == LocalBuildInput.None && LocalBuildingQuote.TryGet(snapshot, command, out var quote)
                    ? CostsText(snapshot, quote) : "";
                costs.text = costText;
                costs.gameObject.SetActive(costText.Length != 0);
                reason.text = blocked ?? "";
                reason.gameObject.SetActive(blocked != null);
                review.SetEnabled(blocked == null, blocked);

                if (PlacementReady && input == LocalBuildInput.None)
                {
                    var draft = (command.DefinitionId, command.X, command.Y, command.Rotation);
                    if (_world.GhostTop.HasValue && drawn == draft) return;
                    drawn = draft;
                    // The marker uses the same translated point as a published
                    // building. Its neutral colour conveys no placement approval.
                    int origin = BuildingCatalog.IslandSize / 2;
                    var def = BuildingCatalog.P1.Get(command.DefinitionId);
                    string mesh = BuildingShapes.Types.Contains(def.TypeId) ? def.TypeId : null;
                    _world.ShowGhost(def.Footprint, command.X + origin, command.Y + origin, command.Rotation, false, 0, mesh);
                }
                else if (_world.GhostTop.HasValue) _world.HideGhost();
            };
            _placePointer = screen =>
            {
                if (generation != _generation || !PlacementReady || _panMap || string.IsNullOrEmpty(_buildDefinition) ||
                    !SameCheckpoint(snapshot, _ctx.GameState.Snapshot) || !Screen.safeArea.Contains(screen) ||
                    _canvas.ContainsPointer(screen) || !_world.Camera.Ground(screen, out var p) ||
                    !LocalBuildPlacement.TryAnchor(p.x, p.z, out var x, out var y)) return;
                string nextX = x.ToString(CultureInfo.InvariantCulture), nextY = y.ToString(CultureInfo.InvariantCulture);
                if (_buildX == nextX && _buildY == nextY) return;
                // Update both fields together. Dragging must not rebuild the form,
                // review a command, charge resources or select another world object.
                xField.SetTextWithoutNotify(_buildX = nextX);
                yField.SetTextWithoutNotify(_buildY = nextY);
                update();
            };
            _bindings.Add(update);
            update();
            Button(body, Loc.Get("ui.btn.cancel"), "auth.build.cancel", () => OpenPanel(PanelView.Overview));
        }
    }
}
#endif
