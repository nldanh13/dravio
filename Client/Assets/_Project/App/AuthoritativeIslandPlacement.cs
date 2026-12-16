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
        IslandPlanningGrid _planningGrid;
        SliceSnapshot _gridRead;

        bool PlacementReady => OwnsSurface && _panelOpen && _panelView == PanelView.Build &&
            _placementGeneration == _generation && _confirmAction == null && _ctx.Bus.LocalP1Available &&
            !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending && _ctx.GameState.CanWrite &&
            _shown?.ConfigVersion == 1 && _shown.CompletedSteps?.Length == 11;

        void ShowPlanningGrid(bool show)
        {
            if (_planningGrid != null && (!show || !SameCheckpoint(_gridRead, _shown)))
            {
                _planningGrid.Dispose();
                _planningGrid = null;
                _gridRead = null;
            }
            if (!show || _planningGrid != null) return;
            _planningGrid = new IslandPlanningGrid(_world.transform, _shown);
            _gridRead = _shown;
        }

        void EndPlacement()
        {
            _panMap = false;
            _placePointer = null;
            ShowPlanningGrid(false);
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
            if (_panelView == PanelView.Rest)
            {
                camera.InputEnabled = OwnsSurface && _confirmAction == null;
                ShowPlanningGrid(camera.InputEnabled && _shown?.ServerReady == true && _shown.ConfigVersion == 1 &&
                    _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending);
                return;
            }
            if (_panelView != PanelView.Build)
            {
                EndPlacement();
                camera.InputEnabled = OwnsSurface && _confirmAction == null;
                return;
            }
            bool ready = PlacementReady;
            bool placing = ready && !string.IsNullOrEmpty(_buildDefinition);
            ShowPlanningGrid(placing);
            var route = placing && !_panMap ? _placePointer : null;
            if (camera.PointerOverride != route)
            {
                camera.InputEnabled = false;
                camera.PointerOverride = route;
            }
            camera.InputEnabled = ready;
            if (!placing && _world.GhostTop.HasValue) _world.HideGhost();
        }

        string PlacementProblem(SliceSnapshot snapshot, LocalP1Command command)
        {
            var state = LocalBuildPlacement.Check(snapshot, command.DefinitionId, command.X, command.Y,
                command.Rotation, out var blocker);
            switch (state)
            {
                case LocalPlacementState.Clear: return null;
                case LocalPlacementState.Occupied:
                    var building = snapshot.Buildings.First(b => b.Id == blocker);
                    return Loc.Format("ui.local_p1.space_occupied", ("name", BuildingName(snapshot, building)));
                case LocalPlacementState.Outside:
                    return Loc.Format("ui.local_p1.space_outside", ("n", N(LocalBuildPlacement.GridSize)));
                case LocalPlacementState.Unpublished: return Loc.Get("ui.local_p1.quote.UnpublishedConstruction");
                default: return Loc.Get("ui.local_p1.space_unknown");
            }
        }

        void FocusDraft(int size, int x, int y)
        {
            float offset = BuildingCatalog.IslandSize / 2f + size / 2f;
            _world.FocusPoint(new Vector3(x + offset, 0, y + offset));
        }

        void BuildConstruction(Transform body, SliceSnapshot snapshot)
        {
            Label(body, Loc.Get("ui.local_p1.build"), true);
            if (snapshot.ConfigVersion != 1) { Label(body, Loc.Get("ui.local_p1.quote.UnsupportedVersion")); return; }
            int generation = _placementGeneration = _generation;
            bool Current() => generation == _generation && PlacementReady && SameCheckpoint(snapshot, _ctx.GameState.Snapshot);
            var def = string.IsNullOrEmpty(_buildDefinition) ? null : BuildingCatalog.P1.Get(_buildDefinition);
            if (def == null)
            {
                Label(body, Loc.Get("ui.local_p1.choose_building"));
                foreach (var choice in BuildingCatalog.P1.All.Where(d => !d.Prebuilt).OrderBy(d => d.TypeId))
                {
                    string label = choice.Name.Get(Loc.Current) + " · " + Loc.Format("ui.bld.req_hq", ("n", N(choice.UnlockHq)));
                    Button(body, label, "auth.build.definition:" + choice.TypeId, () =>
                    {
                        if (!Current()) return;
                        _buildDefinition = choice.TypeId;
                        _buildRotation = 0;
                        _buildX = _buildY = "";
                        if (LocalBuildPlacement.TrySuggest(snapshot, choice.TypeId, 0, out int x, out int y))
                        {
                            _buildX = x.ToString(CultureInfo.InvariantCulture);
                            _buildY = y.ToString(CultureInfo.InvariantCulture);
                            FocusDraft(choice.Footprint, x, y);
                        }
                        _panMap = false;
                        OpenPanel(PanelView.Build);
                    });
                }
                return;
            }

            Button(body, Loc.Format("ui.local_p1.change_building", ("name", def.Name.Get(Loc.Current))), "auth.build.change", () =>
            {
                EndPlacement();
                _buildDefinition = "";
                OpenPanel(PanelView.Build);
            });
            Label(body, Loc.Get("ui.local_p1.choose_position"));
            Label(body, Loc.Get("ui.local_p1.coordinates"));
            var status = Label(body, "", id: "auth.build.reason");
            var tools = Ui.Node("PlacementControls", body);
            Ui.WrapRow(tools, Tokens.TouchGap);
            var rotations = new List<(UiButton Button, int Value)>();
            Action update = null;
            InputField xField = null, yField = null;
            bool noSpace = _buildX.Length == 0 && _buildY.Length == 0;

            void SetAnchor(int x, int y, bool focus)
            {
                string sx = x.ToString(CultureInfo.InvariantCulture), sy = y.ToString(CultureInfo.InvariantCulture);
                if (!focus && !noSpace && sx == _buildX && sy == _buildY) return;
                noSpace = false;
                xField.SetTextWithoutNotify(_buildX = sx);
                yField.SetTextWithoutNotify(_buildY = sy);
                update();
                if (focus) FocusDraft(def.Footprint, x, y);
            }

            var suggest = Button(tools, Loc.Get("ui.local_p1.find_space"), "auth.build.find", () =>
            {
                if (!Current()) return;
                if (!LocalBuildPlacement.TrySuggest(snapshot, def.TypeId, _buildRotation, out int x, out int y))
                {
                    noSpace = true;
                    update();
                    return;
                }
                _panMap = false;
                SyncPlacementInput();
                SetAnchor(x, y, true);
            });
            Ui.FitWidth(suggest, Tokens.TouchMin);
            var pan = Button(tools, "", "auth.build.pan", () =>
            {
                if (!Current()) return;
                _panMap = !_panMap;
                SyncPlacementInput();
                update();
            });

            var cells = Ui.Node("Coordinates", body);
            Ui.Row(cells, Tokens.Space2);
            foreach (string axis in new[] { "x", "y" })
            {
                var column = Ui.Node(axis, cells);
                Ui.Column(column, Tokens.Space1);
                Ui.Size(column, flexW: 1);
                Label(column, Loc.Get("ui.local_p1." + axis));
                if (axis == "x") xField = Input(column, _buildX, "auth.build.x", 12, value =>
                    { _buildX = value; noSpace = false; update?.Invoke(); });
                else yField = Input(column, _buildY, "auth.build.y", 12, value =>
                    { _buildY = value; noSpace = false; update?.Invoke(); });
            }
            Label(body, Loc.Get("ui.local_p1.choose_rotation"));
            var row = Ui.Node("Rotation", body);
            Ui.WrapRow(row, Tokens.TouchGap);
            foreach (int rotation in new[] { 0, 90, 180, 270 })
            {
                var button = Button(row, N(rotation) + "°", "auth.build.rotate:" + rotation,
                    () => { _buildRotation = rotation; update(); });
                rotations.Add((button, rotation));
            }
            var costs = Label(body, "", id: "auth.build.cost");
            var review = Button(body, Loc.Get("ui.local_p1.review_build"), "auth.build.review", () =>
            {
                if (!Current()) return;
                var input = LocalConstructionPresentation.Draft(snapshot, def.TypeId, _buildX, _buildY, _buildRotation, out var command);
                if (input == LocalBuildInput.None && CommandReason(snapshot, command, true) == null) Review(snapshot, command);
            }, true);
            bool? lastReady = null;
            update = () =>
            {
                lastReady = PlacementReady;
                foreach (var rotation in rotations)
                {
                    string text = (rotation.Value == _buildRotation ? "✓ " : "") + N(rotation.Value) + "°";
                    if (rotation.Button.Label.text != text) rotation.Button.SetLabel(text);
                    Ui.FitWidth(rotation.Button, Tokens.TouchMin);
                }
                pan.SetLabel(_panMap ? Loc.Get("ui.local_p1.place_map") : Loc.Get("ui.local_p1.pan_map"));
                Ui.FitWidth(pan, Tokens.TouchMin);
                var input = LocalConstructionPresentation.Draft(snapshot, def.TypeId, _buildX, _buildY, _buildRotation, out var command);
                string blocked = input == LocalBuildInput.None ? CommandReason(snapshot, command, true) : Loc.Get("ui.local_p1.input." + input);
                if (noSpace)
                {
                    var map = LocalBuildPlacement.MapState(snapshot, def.TypeId, _buildRotation);
                    blocked = map == LocalPlacementState.Unpublished ? Loc.Get("ui.local_p1.quote.UnpublishedConstruction")
                        : map == LocalPlacementState.Unknown ? Loc.Get("ui.local_p1.space_unknown") : Loc.Get("ui.local_p1.no_space");
                }
                string costText = input == LocalBuildInput.None && LocalBuildingQuote.TryGet(snapshot, command, out var quote)
                    ? CostsText(snapshot, quote) : "";
                costs.text = costText;
                costs.gameObject.SetActive(costText.Length != 0);
                status.text = blocked ?? Loc.Format("ui.local_p1.space_clear", ("size", N(def.Footprint)));
                status.color = blocked == null ? Tokens.TextPrimary : Tokens.TextSecondary;
                review.SetEnabled(blocked == null, blocked);
                if (!PlacementReady || input != LocalBuildInput.None)
                {
                    if (_world.GhostTop.HasValue) _world.HideGhost();
                    return;
                }
                var stateOfCell = LocalBuildPlacement.Check(snapshot, command.DefinitionId, command.X, command.Y, command.Rotation, out _);
                bool conflict = stateOfCell == LocalPlacementState.Occupied || stateOfCell == LocalPlacementState.Outside;
                var tint = conflict ? new Color(1f, .24f, .15f) : blocked == null ? new Color(.15f, .95f, .63f) : new Color(1f, .77f, .22f);
                const int origin = BuildingCatalog.IslandSize / 2;
                string mesh = BuildingShapes.Types.Contains(def.TypeId) ? def.TypeId : null;
                _world.ShowGhost(def.Footprint, command.X + origin, command.Y + origin, command.Rotation, blocked == null, 0, mesh, tint);
            };
            _placePointer = screen =>
            {
                if (!Current() || _panMap || !Screen.safeArea.Contains(screen) || _canvas.ContainsPointer(screen) ||
                    !_world.Camera.Ground(screen, out var p) ||
                    !LocalBuildPlacement.TryAnchor(p.x, p.z, def.Footprint, out var x, out var y)) return;
                if (xField.isFocused) xField.DeactivateInputField();
                if (yField.isFocused) yField.DeactivateInputField();
                SetAnchor(x, y, false);
            };
            _bindings.Add(() => { if (lastReady != PlacementReady) update(); });
            update();
            Button(body, Loc.Get("ui.btn.cancel"), "auth.build.cancel", () => OpenPanel(PanelView.Overview));
        }
    }
}
#endif
