#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Screens;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        RectTransform MapMarkerLayer;
        readonly List<Rect> _mapObstacles = new List<Rect>();
        readonly Dictionary<string, RectTransform> _harvestMarkers = new Dictionary<string, RectTransform>();
        LocalP1Command _collectSelection;
        (int Frame, string BuildingId) _harvestCue;

        bool SendImmediate(LocalP1Command command)
        {
            if (!_ctx.Bus.SendLocalP1(command)) return false;
            _collectSelection = command.Action == LocalP1Action.CollectBuilding ? command.Copy() : null;
            return true;
        }

        // Called once by the reward queue, before this frame rebinds the HUD.
        // Returning false leaves the verified receipt in the normal dialog.
        internal bool TryPresentHarvest(RewardReceipt reward)
        {
            if (PresentCourier(reward)) return true;
            var sent = _collectSelection;
            _collectSelection = null;
            if (sent == null || !OwnsSurface || _confirmAction != null || _ctx.Bus.BattlePending ||
                DisplaySettings.ReducedMotion || _world == null || _world.Camera.Cam == null) return false;
            var snapshot = _ctx.GameState.Snapshot;
            if (snapshot == null || !LocalHarvestPresentation.Matches(sent, _shown, snapshot,
                VisibleReceipt(snapshot), reward)) return false;

            var top = _world.TopOf(sent.TargetId);
            if (!top.HasValue) return false;
            var point = _world.Camera.Cam.WorldToScreenPoint(top.Value);
            if (point.z <= 0 || !Screen.safeArea.Contains(point)) return false;
            var entry = reward.Entries[0];
            if (!_canvas.Hud.TryPlayHarvest(point, entry.Id, entry.Amount,
                (RectTransform)_canvas.Hud.transform.parent)) return false;
            Dravio.Core.Audio.Sfx.Play(Dravio.Core.Audio.SfxCue.Harvest);
            Dravio.Core.Haptics.Play(Dravio.Core.HapticKind.Tick, Time.unscaledTimeAsDouble);
            // Observe() processes the grant just before the island binds the new
            // snapshot. Wait for those actors so newly tired dragons can rest.
            if (!_world.WorkPreviewActive) _harvestCue = (Time.frameCount, sent.TargetId);
            // No duplicate results panel after direct collection on the map.
            _dismissedReceipt = reward.RequestId;
            return true;
        }

        void BuildHarvests(Transform body, SliceSnapshot snapshot)
        {
            if (snapshot.CompletedSteps.Length != 11 || !_ctx.Bus.LocalP1Available) return;
            var ready = LocalProductionOverview.Build(snapshot).Where(s => s.HasStoredUnits).ToArray();
            // Keep the single-site shortcut for a published buffer whose level
            // or config has no reviewed capacity. Never sort it by a guessed fill.
            var other = snapshot.Buildings.Where(b => b.BufferAmount > 0 &&
                LocalConstructionPresentation.IsProducer(snapshot, b) && !ready.Any(s => s.Row.Id == b.Id))
                .OrderBy(b => b.Id, StringComparer.Ordinal).ToArray();
            int count = ready.Length + other.Length;
            if (count == 0)
                Label(body, Loc.Get("ui.jobs.harvest_empty"), id: "auth.jobs.empty");
            else
            {
                Label(body, Loc.Format("ui.jobs.harvest", ("n", N(count))), true, "auth.jobs.ready");
                if (_ctx.GameState.CanCollectAll)
                {
                    Label(body, Loc.Get("ui.jobs.harvest_scope"));
                    CommandButton(body, snapshot, LocalP1Command.At(snapshot, LocalP1Action.CollectAll),
                        Loc.Get("ui.todo.harvest_all"), "auth.jobs.collect_all", false);
                }
                foreach (var site in ready) BuildHarvestCard(body, snapshot, site.Row, site.Upgrading);
                foreach (var row in other) BuildHarvestCard(body, snapshot, row, false);
            }
            if (!_ctx.GameState.CanWrite || _ctx.Bus.BattlePending) return;
            var refresh = Button(body, T("refresh"), "auth.jobs.refresh", () =>
            {
                if (_ctx.GameState.CanWrite && !_ctx.Bus.BattlePending) RunOperation(LocalOperation.Refresh);
            });
            BindEnabled(refresh, body, BusyReason);
        }

        void BuildHarvestCard(Transform body, SliceSnapshot snapshot, SliceSnapshot.BuildingRow row, bool upgrading)
        {
            string prefix = "auth.jobs.production:" + row.Id;
            var card = BuildingCard(body, "Harvest");
            UxId.Tag(card.gameObject, prefix);
            var line = Ui.Node("Site", card);
            Ui.Row(line, Tokens.Space2);
            Ui.Size(ResourceIcon.Create(line, row.BufferResource, 32), width: 32, height: 32);
            var title = Label(line, SiteName(snapshot, row), id: prefix + ".name");
            Ui.Bold(title);
            title.color = Tokens.TextPrimary;
            if (upgrading)
                Label(card, Loc.Get("ui.reason.upgrading"), id: prefix + ".upgrading").color = Tokens.BrandPrimary;
            BuildProductionDetails(card, snapshot, row, prefix);
            CommandButton(card, snapshot, LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, row.Id),
                Loc.Get("ui.local_p1.collect"), "auth.jobs.collect:" + row.Id, false);
            if (!upgrading && snapshot.ActiveDragons.Length > 0 && CanVisit(snapshot) &&
                LocalProductionPresentation.Build(snapshot, row) != null)
                Button(card, Loc.Get("ui.courier.choose"), "auth.jobs.courier:" + row.Id, () =>
                {
                    if (!CurrentVisit(snapshot)) return;
                    Select("building", row.Id);
                    OpenPanel(PanelView.Work);
                    if (snapshot.ActiveDragons.Length == 1) ChooseWork(snapshot, snapshot.ActiveDragons[0].Id);
                    else FrameChoices(snapshot);
                });
            Button(card, Loc.Get("ui.local_p1.view_building"), "auth.jobs.view:" + row.Id, () =>
            {
                if (SameCheckpoint(snapshot, _ctx.GameState.Snapshot)) Select("building", row.Id);
            });
        }

        void BuildProductionDetails(Transform body, SliceSnapshot snapshot, SliceSnapshot.BuildingRow row,
            string prefix = "auth.building.production")
        {
            var production = LocalProductionPresentation.Build(snapshot, row);
            string amount = N(row.BufferAmount);
            if (production != null) amount += " / " + N(production.Capacity);
            Label(body, Loc.Format("ui.auth_island.stored_resource", ("resource", Loc.Get("res." + row.BufferResource)),
                ("n", amount)), id: prefix + ".amount");
            if (production == null) return;

            var bar = ProductionBar(body, production, 8);
            Ui.Size(bar, height: 8, flexW: 1);
            Label(body, Loc.Format("ui.local_p1.production_rate", ("n", N(production.BasePerHour))),
                id: prefix + ".rate");
            if (production.Full)
                Label(body, Loc.Get("ui.local_p1.production_full"), id: prefix + ".full");
        }

        static ProgressBar ProductionBar(Transform parent, LocalProductionPresentation production, float height)
        {
            var bar = Ui.Bar(parent, "Production", production.Full ? Tokens.BrandPrimary : Tokens.Info, height);
            bar.Set(production.Fill01);
            return bar;
        }

        void BuildHarvestMarkers(SliceSnapshot snapshot, bool shown)
        {
            var cue = _harvestCue;
            _harvestCue = default;
            if (cue.BuildingId != null && cue.Frame == Time.frameCount)
                _world.ReactToHarvest(cue.BuildingId, _islandDragons);

            // A response with no grant, including an empty producer, expires
            // the selection. A later reconnect keeps the normal reward flow.
            if (!_ctx.Bus.LocalBusy) _collectSelection = null;
            _harvestMarkers.Clear();
            if (MapMarkerLayer == null)
            {
                MapMarkerLayer = Ui.Stretch(Ui.Node("MapMarkers", _canvas.Hud.transform.parent));
                MapMarkerLayer.SetAsFirstSibling();
            }
            else AuthoritativeIslandCanvas.Clear(MapMarkerLayer);
            if (shown) return;

            // Bind after Reflow, before projecting any world markers. HUD controls
            // always win, then harvest actions in stable order, then status badges.
            _bindings.Add(ReserveMapHud);
            if (!snapshot.ServerReady || snapshot.CompletedSteps.Length != 11 ||
                !_ctx.Bus.LocalP1Available || !_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy) return;
            foreach (var row in snapshot.Buildings.OrderBy(b => b?.Id, StringComparer.Ordinal))
            {
                // Positive published buffers remain collectible even when this
                // client lacks the level data to draw a progress meter.
                if (row == null || row.BufferAmount <= 0 || !LocalConstructionPresentation.IsProducer(snapshot, row) ||
                    !AuthoritativeIslandProjection.TryBuilding(snapshot, row, Loc.Current, out _)) continue;
                var command = LocalP1Command.At(snapshot, LocalP1Action.CollectBuilding, row.Id);
                if (_ctx.Bus.LocalP1Block(command) != LocalP1Block.None) continue;
                bool sent = false;
                var button = Button(MapMarkerLayer, N(row.BufferAmount), "auth.map.collect:" + row.Id, () =>
                {
                    // Button also fences retired generations, confirmations and
                    // surface changes. SendLocalP1 checks write access and target.
                    if (sent || !InputEnabled || _panelOpen || _ctx.Bus.BattlePending ||
                        !SameCheckpoint(snapshot, _ctx.GameState.Snapshot)) return;
                    if (SendImmediate(command))
                    {
                        sent = true;
                        Invalidate();
                    }
                });
                var marker = (RectTransform)button.transform;
                _harvestMarkers[row.Id] = marker;
                var tip = StyleHarvest(button, row.BufferResource, LocalProductionPresentation.Build(snapshot, row));
                _bindings.Add(() =>
                {
                    // The camera is already fenced for this frame. Resolve live
                    // ownership again on click, without copying state per frame.
                    bool ready = !sent && _world.Camera.InputEnabled && !_ctx.Bus.BattlePending &&
                        !_ctx.Bus.LocalBusy && _ctx.GameState.CanWrite;
                    PlaceMapMarker(marker, ready ? _world.TopOf(row.Id) : null, Tokens.TouchGap, tip);
                });
            }
        }

        static RectTransform StyleMapMarker(UiButton button)
        {
            var marker = (RectTransform)button.transform;
            if (Skin.Sprite("frame.chip") != null)
            {
                button.Skinned = Skin.Apply(button.Background, "frame.chip");
                button.SetEnabled(true);
            }
            var tip = Ui.Image(marker, "Pointer", Tokens.BrandPrimary).rectTransform;
            tip.sizeDelta = new Vector2(10, 10);
            tip.localRotation = Quaternion.Euler(0, 0, 45);
            tip.SetAsFirstSibling();
            return tip;
        }

        static RectTransform StyleHarvest(UiButton button, string resource, LocalProductionPresentation production,
            string captionKey = "ui.local_p1.collect")
        {
            var marker = (RectTransform)button.transform;
            var tip = StyleMapMarker(button);
            float lift = production == null ? 0 : 3;
            Ui.Place(ResourceIcon.Create(marker, resource, 28), Ui.MiddleLeft, new Vector2(10, lift), new Vector2(28, 28));
            var label = button.Label;
            Ui.Bold(label);
            label.alignment = TextAnchor.MiddleLeft;
            var caption = Ui.Text(marker, "Collect", Loc.Get(captionKey), Tokens.TypeCaption,
                Tokens.BrandPrimary, style: FontStyle.Bold);
            var full = production?.Full == true
                ? Ui.Text(marker, "Full", Loc.Get("ui.dlist.full"), Tokens.TypeCaption, Tokens.BrandPrimary, style: FontStyle.Bold)
                : null;
            float numberWidth = Mathf.Ceil(label.preferredWidth) + 2;
            float width = Mathf.Max(Mathf.Ceil(caption.preferredWidth) + 2,
                numberWidth + (full != null ? Mathf.Ceil(full.preferredWidth) + 6 : 0));
            float top = Ui.TextHeight(caption, width);
            float bottom = Ui.TextHeight(label, numberWidth);
            marker.sizeDelta = new Vector2(42 + width + 12, Mathf.Max(Tokens.TouchMin, top + bottom + 12 + lift * 2));
            Ui.Place(caption.rectTransform, Ui.MiddleLeft, new Vector2(42, lift + bottom / 2), new Vector2(width, top));
            Ui.Place(label.rectTransform, Ui.MiddleLeft, new Vector2(42, lift - top / 2), new Vector2(numberWidth, bottom));
            if (full != null)
                Ui.Place(full.rectTransform, Ui.MiddleLeft, new Vector2(46 + numberWidth, lift - top / 2),
                    new Vector2(width - numberWidth - 4, bottom));
            if (production != null)
            {
                var bar = ProductionBar(marker, production, 4);
                Ui.Place((RectTransform)bar.transform, Ui.BottomCenter, new Vector2(0, 6), new Vector2(marker.sizeDelta.x - 24, 4));
            }
            return tip;
        }

        void ReserveMapHud()
        {
            _mapObstacles.Clear();
            var hud = _canvas.Hud.transform;
            for (int i = 0; i < hud.childCount; i++)
                ReserveMapControl(hud.GetChild(i) as RectTransform);
            ReserveMapControl(_canvas.JobDock);
        }

        void ReserveMapControl(RectTransform control)
        {
            if (control == null || !control.gameObject.activeInHierarchy) return;
            var min = MapMarkerLayer.InverseTransformPoint(control.TransformPoint(control.rect.min));
            var max = MapMarkerLayer.InverseTransformPoint(control.TransformPoint(control.rect.max));
            _mapObstacles.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
        }

        bool PlaceMapMarker(RectTransform marker, Vector3? top, float gap = 4f, RectTransform tip = null, RectTransform partner = null)
        {
            var camera = _world.Camera.Cam;
            bool visible = false;
            if (camera != null && top.HasValue)
            {
                var screen = camera.WorldToScreenPoint(top.Value);
                if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    MapMarkerLayer, screen, null, out var point) && MapMarkerLayer.rect.Contains(point))
                {
                    // A producer can be upgrading while its buffer remains collectible.
                    // Keep the two controls together, then fall back to the job dock.
                    if (partner != null && partner.gameObject.activeSelf)
                    {
                        var center = partner.anchoredPosition;
                        var half = partner.sizeDelta * .5f;
                        visible = TryPlaceMapMarker(marker, center + Vector2.up * half.y, Vector2.up, gap, tip) ||
                            TryPlaceMapMarker(marker, center + Vector2.right * half.x, Vector2.right, gap, tip) ||
                            TryPlaceMapMarker(marker, center + Vector2.left * half.x, Vector2.left, gap, tip);
                    }
                    if (!visible) visible = TryPlaceMapMarker(marker, point, Vector2.up, gap, tip);
                    // A side placement needs a pointer to disambiguate its owner.
                    // If crowded, leave collection in Jobs and building details.
                    if (!visible && tip != null)
                        visible = TryPlaceMapMarker(marker, point, Vector2.right, gap, tip) ||
                            TryPlaceMapMarker(marker, point, Vector2.left, gap, tip);
                }
            }
            if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
            return visible;
        }

        bool TryPlaceMapMarker(RectTransform marker, Vector2 point, Vector2 direction, float gap, RectTransform tip)
        {
            var half = marker.sizeDelta * .5f;
            var edge = Vector2.Scale(half, direction);
            var center = point + edge + direction * gap;
            var bounds = new Rect(center - half, marker.sizeDelta);
            var padded = new Rect(bounds.min - Vector2.one * Tokens.TouchGap, bounds.size + Vector2.one * (2 * Tokens.TouchGap));
            if (!MapMarkerLayer.rect.Contains(padded.min) || !MapMarkerLayer.rect.Contains(padded.max)) return false;
            foreach (var obstacle in _mapObstacles)
                if (padded.Overlaps(obstacle)) return false;
            _mapObstacles.Add(bounds);
            marker.anchoredPosition = center;
            if (tip != null) tip.anchoredPosition = -edge;
            return true;
        }
    }
}
#endif
