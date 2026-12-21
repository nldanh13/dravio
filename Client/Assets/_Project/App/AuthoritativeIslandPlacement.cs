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
        bool _panMap, _layoutPreviewOnly;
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
            if (_layoutPreviewOnly)
            {
                _layoutPreviewOnly = false;
                _buildDefinition = _buildX = _buildY = "";
                _buildRotation = 0;
            }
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
            => PlacementProblem(snapshot, command.DefinitionId, command.X, command.Y, command.Rotation);

        string PlacementProblem(SliceSnapshot snapshot, string definition, int x, int y, int rotation)
        {
            var state = LocalBuildPlacement.Check(snapshot, definition, x, y, rotation, out var blocker);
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

        // Both the catalogue and a quest shortcut start a fresh preview.
        // Reviewing and confirming still require the live build controls.
        void StartBuildDraft(SliceSnapshot snapshot, string definitionId, bool layoutOnly = false)
        {
            if (!OwnsSurface || _confirmAction != null || !_ctx.Bus.LocalP1Available ||
                _ctx.Bus.LocalBusy || _ctx.Bus.BattlePending || !_ctx.GameState.CanWrite ||
                snapshot?.ServerReady != true || snapshot.ConfigVersion != 1 || snapshot.CompletedSteps?.Length != 11 ||
                !SameCheckpoint(snapshot, _ctx.GameState.Snapshot) || string.IsNullOrEmpty(definitionId)) return;
            var choice = BuildingCatalog.P1.Get(definitionId);
            if (choice == null || choice.Prebuilt) return;
            EndPlacement();
            _layoutPreviewOnly = layoutOnly;
            _buildDefinition = choice.TypeId;
            _buildRotation = 0;
            _buildX = _buildY = "";
            OpenPanel(PanelView.Build);
            if (LocalBuildPlacement.TrySuggest(snapshot, choice.TypeId, 0, out int x, out int y))
            {
                _buildX = x.ToString(CultureInfo.InvariantCulture);
                _buildY = y.ToString(CultureInfo.InvariantCulture);
                FocusDraft(choice.Footprint, x, y);
            }
        }

        // A non-interactive label follows the ghost even when the user has
        // scrolled to the quote. Keep the explicit placement reason in the form.
        Action<int, int, int, Color, string> BuildDraftMarker()
        {
            var marker = Ui.Node("DraftLocation", MapMarkerLayer);
            UxId.Tag(marker.gameObject, "auth.build.marker");
            var tip = Ui.Image(marker, "Pointer", Tokens.BrandPrimary);
            tip.rectTransform.sizeDelta = new Vector2(10, 10);
            tip.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Stretch(Ui.Image(marker, "Backing", Tokens.BgPanelOpaque, Tokens.RadiusM).rectTransform);
            var edge = Ui.Ring(marker, "Edge", Tokens.BrandPrimary, Tokens.RadiusM, 2);
            var label = Ui.Text(marker, "Anchor", "", Tokens.TypeCaption, Tokens.TextPrimary,
                TextAnchor.MiddleCenter, style: FontStyle.Bold);
            Ui.Stretch(label.rectTransform, left: 10, right: 10);
            _bindings.Add(() =>
            {
                ReserveMapHud();
                ReserveMapControl(_canvas.Panel);
                PlaceMapMarker(marker, PlacementReady ? _world.GhostTop : null, Tokens.TouchGap, tip.rectTransform);
            });
            return (x, y, rotation, tint, state) =>
            {
                tip.color = edge.color = tint;
                label.text = Loc.Get(state) + "\nX " + N(x) + " · Y " + N(y) + " · " + N(rotation) + "°";
                marker.sizeDelta = new Vector2(Mathf.Ceil(label.preferredWidth) + 24, Mathf.Ceil(label.preferredHeight) + 12);
            };
        }

        void BuildConstruction(Transform body, SliceSnapshot snapshot)
        {
            if (snapshot.ConfigVersion != 1) { Label(body, Loc.Get("ui.local_p1.quote.UnsupportedVersion")); return; }
            int generation = _placementGeneration = _generation;
            bool Current() => generation == _generation && PlacementReady && SameCheckpoint(snapshot, _ctx.GameState.Snapshot);
            var def = string.IsNullOrEmpty(_buildDefinition) ? null : BuildingCatalog.P1.Get(_buildDefinition);
            if (def == null)
            {
                BuildCatalog(body, snapshot, Current);
                return;
            }

            bool layoutOnly = _layoutPreviewOnly;
            if (layoutOnly)
            {
                Label(body, Loc.Get("ui.layout_preview.title"), true, "auth.layout.title");
                Label(body, Loc.Get("ui.layout_preview.hint"), id: "auth.layout.hint");
                Button(body, Loc.Get("ui.layout_preview.exit"), "auth.layout.exit", () => ClearSelection());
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
            var showMarker = BuildDraftMarker();
            var tools = Ui.Node("PlacementControls", body);
            Ui.WrapRow(tools, Tokens.TouchGap);
            var rotations = new List<(UiButton Button, int Value)>();
            var steps = new List<(UiButton Button, bool X, int Delta)>();
            Action update = null;
            InputField xField = null, yField = null;
            bool noSpace = _buildX.Length == 0 && _buildY.Length == 0;
            (int X, int Y)[] nearby = null;
            int firstX = 0, firstY = 0, index = 0;

            void SetAnchor(int x, int y, bool focus, bool browsing = false)
            {
                string sx = x.ToString(CultureInfo.InvariantCulture), sy = y.ToString(CultureInfo.InvariantCulture);
                if (!focus && !noSpace && sx == _buildX && sy == _buildY) return;
                noSpace = false;
                if (!browsing) nearby = null;
                xField.SetTextWithoutNotify(_buildX = sx);
                yField.SetTextWithoutNotify(_buildY = sy);
                update();
                if (focus) FocusDraft(def.Footprint, x, y);
            }

            var suggest = Button(tools, Loc.Get("ui.local_p1.find_space"), "auth.build.find", () =>
            {
                if (!Current()) return;
                if (nearby == null && LocalConstructionPresentation.Coordinate(_buildX, out firstX) &&
                    LocalConstructionPresentation.Coordinate(_buildY, out firstY))
                {
                    nearby = LocalBuildPlacement.Nearby(snapshot, def.TypeId, _buildRotation, firstX, firstY);
                    index = 0;
                }
                _panMap = false;
                SyncPlacementInput();
                if (nearby != null && nearby.Length > 0)
                {
                    var candidate = nearby[index];
                    index = (index + 1) % nearby.Length;
                    SetAnchor(candidate.X, candidate.Y, true, true);
                }
                else if (nearby == null && LocalBuildPlacement.TrySuggest(snapshot, def.TypeId, _buildRotation, out int x, out int y))
                    SetAnchor(x, y, true);
                else
                {
                    // The current cell may be the only usable footprint.
                    noSpace = nearby == null || LocalBuildPlacement.Check(snapshot, def.TypeId,
                        firstX, firstY, _buildRotation, out _) != LocalPlacementState.Clear;
                    update();
                }
            });
            var restore = Button(tools, Loc.Get("ui.local_p1.restore_cell"), "auth.build.restore", () =>
            {
                if (Current() && nearby?.Length > 0) SetAnchor(firstX, firstY, true);
            });
            Ui.FitWidth(restore, Tokens.TouchMin);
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
                    { _buildX = value; nearby = null; noSpace = false; update?.Invoke(); });
                else yField = Input(column, _buildY, "auth.build.y", 12, value =>
                    { _buildY = value; nearby = null; noSpace = false; update?.Invoke(); });
                var stepRow = Ui.Node("Nudge", column);
                Ui.Row(stepRow, Tokens.TouchGap);
                foreach (int delta in new[] { -1, 1 })
                {
                    bool isX = axis == "x";
                    var nudge = Button(stepRow, delta < 0 ? "−" : "+",
                        "auth.build." + axis + (delta < 0 ? ".minus" : ".plus"), () =>
                        {
                            if (!Current() || !LocalConstructionPresentation.Coordinate(_buildX, out int x) ||
                                !LocalConstructionPresentation.Coordinate(_buildY, out int y) ||
                                !LocalBuildPlacement.CanNudge(isX ? x : y, delta, def.Footprint)) return;
                            SetAnchor(isX ? x + delta : x, isX ? y : y + delta, true);
                        });
                    steps.Add((nudge, isX, delta));
                }
            }
            Label(body, Loc.Get("ui.local_p1.choose_rotation"));
            var row = Ui.Node("Rotation", body);
            Ui.WrapRow(row, Tokens.TouchGap);
            foreach (int rotation in new[] { 0, 90, 180, 270 })
            {
                var button = Button(row, N(rotation) + "°", "auth.build.rotate:" + rotation,
                    () => { if (!Current()) return; _buildRotation = rotation; update(); });
                rotations.Add((button, rotation));
            }
            var costs = layoutOnly ? null : Label(body, "", id: "auth.build.cost");
            var review = layoutOnly ? null : Button(body, Loc.Get("ui.local_p1.review_build"), "auth.build.review", () =>
            {
                if (!Current() || _layoutPreviewOnly) return;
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
                suggest.SetLabel(Loc.Get(nearby?.Length > 0 ? "ui.local_p1.next_cell" : "ui.local_p1.find_space"));
                Ui.FitWidth(suggest, Tokens.TouchMin);
                suggest.gameObject.SetActive(nearby == null || nearby.Length > 1);
                restore.gameObject.SetActive(nearby?.Length > 0);
                var input = LocalConstructionPresentation.DraftAnchor(snapshot, def.TypeId, _buildX, _buildY,
                    _buildRotation, out int x, out int y);
                bool hasAnchor = input == LocalBuildInput.None;
                LocalP1Command command = null;
                if (hasAnchor && !layoutOnly)
                    LocalConstructionPresentation.Draft(snapshot, def.TypeId, _buildX, _buildY, _buildRotation, out command);
                string blocked = !hasAnchor ? Loc.Get("ui.local_p1.input." + input)
                    : layoutOnly ? PlacementProblem(snapshot, def.TypeId, x, y, _buildRotation)
                    : CommandReason(snapshot, command, true);
                foreach (var step in steps)
                {
                    bool enabled = PlacementReady && hasAnchor &&
                        LocalBuildPlacement.CanNudge(step.X ? x : y, step.Delta, def.Footprint);
                    step.Button.SetEnabled(enabled, enabled ? null : !hasAnchor ? blocked :
                        !PlacementReady ? T("read_only") : Loc.Get("ui.local_p1.grid_edge"));
                }
                if (noSpace)
                {
                    var map = LocalBuildPlacement.MapState(snapshot, def.TypeId, _buildRotation);
                    blocked = map == LocalPlacementState.Unpublished ? Loc.Get("ui.local_p1.quote.UnpublishedConstruction")
                        : map == LocalPlacementState.Unknown ? Loc.Get("ui.local_p1.space_unknown") : Loc.Get("ui.local_p1.no_space");
                }
                if (costs != null)
                {
                    string costText = command != null && LocalBuildingQuote.TryGet(snapshot, command, out var quote)
                        ? CostsText(snapshot, quote) : "";
                    costs.text = costText;
                    costs.gameObject.SetActive(costText.Length != 0);
                }
                status.text = blocked ?? Loc.Format("ui.local_p1.space_clear", ("size", N(def.Footprint)));
                if (!noSpace && nearby?.Length == 0) status.text += "\n" + Loc.Get("ui.local_p1.only_cell");
                if (nearby?.Length > 1) status.text += "\n" + Loc.Format("ui.local_p1.nearby_cell",
                    ("i", N(index == 0 ? nearby.Length : index)), ("count", N(nearby.Length)));
                status.color = blocked == null ? Tokens.TextPrimary : Tokens.TextSecondary;
                review?.SetEnabled(blocked == null, blocked);
                if (!PlacementReady || input != LocalBuildInput.None)
                {
                    if (_world.GhostTop.HasValue) _world.HideGhost();
                    return;
                }
                var stateOfCell = LocalBuildPlacement.Check(snapshot, def.TypeId, x, y, _buildRotation, out _);
                bool conflict = stateOfCell == LocalPlacementState.Occupied || stateOfCell == LocalPlacementState.Outside;
                var tint = conflict ? new Color(1f, .24f, .15f) : blocked == null ? new Color(.15f, .95f, .63f) : new Color(1f, .77f, .22f);
                const int origin = BuildingCatalog.IslandSize / 2;
                string mesh = BuildingShapes.Types.Contains(def.TypeId) ? def.TypeId : null;
                _world.ShowGhost(def.Footprint, x + origin, y + origin, _buildRotation, blocked == null, 0, mesh, tint);
                showMarker(x, y, _buildRotation, tint, stateOfCell == LocalPlacementState.Occupied ? "ui.local_p1.marker_taken" :
                    stateOfCell == LocalPlacementState.Outside ? "ui.local_p1.marker_outside" :
                    blocked == null ? "ui.local_p1.marker_clear" : "ui.local_p1.marker_locked");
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
