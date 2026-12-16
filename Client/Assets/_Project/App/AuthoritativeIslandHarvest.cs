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

        void BuildProductionDetails(Transform body, SliceSnapshot snapshot, SliceSnapshot.BuildingRow row)
        {
            var production = LocalProductionPresentation.Build(snapshot, row);
            string amount = N(row.BufferAmount);
            if (production != null) amount += " / " + N(production.Capacity);
            Label(body, Loc.Format("ui.auth_island.stored_resource", ("resource", Loc.Get("res." + row.BufferResource)),
                ("n", amount)), id: "auth.building.production.amount");
            if (production == null) return;

            var bar = ProductionBar(body, production, 8);
            Ui.Size(bar, height: 8, flexW: 1);
            Label(body, Loc.Format("ui.local_p1.production_rate", ("n", N(production.BasePerHour))),
                id: "auth.building.production.rate");
            if (production.Full)
                Label(body, Loc.Get("ui.local_p1.production_full"), id: "auth.building.production.full");
        }

        static ProgressBar ProductionBar(Transform parent, LocalProductionPresentation production, float height)
        {
            var bar = Ui.Bar(parent, "Production", production.Full ? Tokens.BrandPrimary : Tokens.Info, height);
            bar.Set(production.Fill01);
            return bar;
        }

        void BuildHarvestMarkers(SliceSnapshot snapshot, bool shown)
        {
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
                    if (_ctx.Bus.SendLocalP1(command))
                    {
                        sent = true;
                        Invalidate();
                    }
                });
                var marker = (RectTransform)button.transform;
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

        static RectTransform StyleHarvest(UiButton button, string resource, LocalProductionPresentation production)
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
            float lift = production == null ? 0 : 3;
            Ui.Place(ResourceIcon.Create(marker, resource, 28), Ui.MiddleLeft, new Vector2(10, lift), new Vector2(28, 28));
            var label = button.Label;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
            var caption = Ui.Text(marker, "Collect", Loc.Get("ui.local_p1.collect"), Tokens.TypeCaption,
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

        bool PlaceMapMarker(RectTransform marker, Vector3? top, float gap = 4f, RectTransform tip = null)
        {
            var camera = _world.Camera.Cam;
            bool visible = false;
            if (camera != null && top.HasValue)
            {
                var screen = camera.WorldToScreenPoint(top.Value);
                if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    MapMarkerLayer, screen, null, out var point) && MapMarkerLayer.rect.Contains(point))
                {
                    visible = TryPlaceMapMarker(marker, point, Vector2.up, gap, tip);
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
