#if UNITY_EDITOR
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
        LocalDragonCourier _courier;
        float _courierArrival = -1, _courierHome = -1;
        string _courierSite;

        // Selecting a dragon turns eligible stores into direct orders. Keep the
        // picker available if the camera or a narrow screen hides a marker.
        void BuildCourierMarkers(SliceSnapshot read)
        {
            if (!CanVisit(read) || !_ctx.Bus.LocalP1Available || !_world.DragonTop(_id).HasValue) return;
            var dragon = read.ActiveDragons.FirstOrDefault(d => d.Id == _id);
            if (LocalDragonWork.Inspect(read, dragon)?.Block != WorkPreviewBlock.None) return;
            foreach (var site in LocalProductionOverview.Build(read))
            {
                var row = site.Row;
                if (!site.HasStoredUnits || site.Upgrading || LocalDragonVisit.PlanCourier(read, _islandDragons,
                    dragon.Id, row.Id, _showLandscape ? _garden : null) == null) continue;
                var button = Button(MapMarkerLayer, N(row.BufferAmount), "auth.map.courier:" + row.Id, () =>
                {
                    if (!InputEnabled || _panelView != PanelView.Overview || _kind != "dragon" || _id != dragon.Id) return;
                    SendCourier(read, dragon.Id, row);
                });
                var marker = (RectTransform)button.transform;
                var tip = StyleHarvest(button, row.BufferResource, site.Production, "ui.courier.map");
                // BuildDragonBadges already reserved the selected profile and HUD.
                _bindings.Add(() => PlaceMapMarker(marker, InputEnabled && !_ctx.Bus.LocalBusy &&
                    _ctx.GameState.CanWrite ? _world.TopOf(row.Id) : null, Tokens.TouchGap, tip));
            }
        }

        // Returns true when the direct action is already shown beside the route status.
        bool BuildCourierChoice(Transform body, SliceSnapshot read, LocalProductionOverview site, SliceSnapshot.DragonRow dragon)
        {
            if (!_ctx.Bus.LocalP1Available || _world.WorkPreviewActive || !site.HasStoredUnits) return false;
            var row = site.Row;
            if (LocalDragonWork.Inspect(read, dragon)?.Block != WorkPreviewBlock.None || site.Upgrading) return false;
            if (_workRouteFailed || LocalDragonVisit.PlanCourier(read, _islandDragons, dragon.Id, row.Id,
                _showLandscape ? _garden : null) == null)
            {
                Label(body, Loc.Get("ui.courier.direct_hint"), id: "auth.courier.direct_hint");
                DirectWorkCollect(body, read, row, "ui.courier.direct_collect");
                return true;
            }
            string resource = Loc.Get("res." + row.BufferResource);
            string caption = Loc.Format("ui.courier.send", ("resource", resource));
            Button(body, caption, "auth.courier.send", () =>
            {
                if (_panelView == PanelView.Work) SendCourier(read, dragon.Id, row);
            }, true);
            Label(body, Loc.Format("ui.courier.amount", ("n", N(row.BufferAmount)), ("resource", resource)));
            return false;
        }

        void SendCourier(SliceSnapshot read, string dragonId, SliceSnapshot.BuildingRow row)
        {
            if (_courier != null || !CurrentVisit(read) || _world.WorkPreviewActive || !_ctx.Bus.LocalP1Available) return;
            var trip = LocalDragonCourier.Begin(read, dragonId, row.Id);
            if (trip == null || !_world.StartCourier(read, dragonId, row.Id, _showLandscape ? _garden : null))
            {
                if (_panelView == PanelView.Overview)
                {
                    _workChoice = row.Id;
                    OpenPanel(PanelView.Work);
                }
                _workRouteFailed = true;
                Invalidate();
                return;
            }
            _courier = trip;
            _courierSite = BuildingName(read, row);
            _collectSelection = null;
            _beforeDragon = null;
            ClearSelection();
        }

        bool CourierBlocksInput()
        {
            // The delivery notice is non-modal. A tap after the dragon arrives
            // must both dismiss it and carry out the player's next action.
            if (_courierHome >= 0) InterruptCourier();
            return _courier != null;
        }

        // Only the explicitly ordered outbound trip can send a command. Once sent,
        // recovery belongs to the session even if the island loses focus.
        internal void InterruptCourier()
        {
            if (_courier == null) return;
            _courier.Cancel();
            _world?.StopCourier();
            _courier = null;
            _courierArrival = _courierHome = -1;
            _canvas.Hud.SetInteractable(_confirmAction == null);
            Invalidate();
        }

        void AdvanceCourier(SliceSnapshot read)
        {
            var trip = _courier;
            if (trip == null) return;
            if (!OwnsSurface || _world == null || _ctx.Bus.BattlePending ||
                read?.Uid != _shown?.Uid || read?.Epoch != _shown?.Epoch)
            {
                InterruptCourier();
                return;
            }
            if (trip.Outbound)
            {
                if (!_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy || !SameCheckpoint(read, _shown) ||
                    !_world.CourierActive || !_ctx.Bus.LocalP1Available)
                {
                    InterruptCourier();
                    return;
                }
                if (!_world.CourierOnSite) return;
                if (_courierArrival < 0)
                {
                    _courierArrival = Time.unscaledTime;
                    Invalidate();
                }
                // Leave time for the lifting motion and a last chance to recall.
                if (!DisplaySettings.ReducedMotion && Time.unscaledTime - _courierArrival < .75f) return;
                var command = trip.Dispatch(read);
                if (command == null || !_ctx.Bus.SendLocalP1(command)) InterruptCourier();
                else Invalidate();
                return;
            }
            if (trip.AwaitingReceipt)
            {
                // Observe consumes matching rewards before this tick. A rejected,
                // empty or interrupted pickup keeps the ordinary recovery UI.
                if (!_ctx.Bus.LocalBusy || !_world.CourierActive) InterruptCourier();
                return;
            }
            if (_world.CourierActive) return;
            if (_courierHome < 0)
            {
                _courierHome = Time.unscaledTime;
                _canvas.Hud.SetInteractable(true);
                var here = _world.DragonTop(trip.DragonId);
                if (here.HasValue && !DisplaySettings.ReducedMotion && _world.Camera.Cam != null)
                {
                    var point = _world.Camera.Cam.WorldToScreenPoint(here.Value);
                    if (point.z > 0 && Screen.safeArea.Contains(point))
                        _canvas.Hud.TryPlayHarvest(point, trip.Resource, trip.Amount, (RectTransform)_canvas.Hud.transform.parent);
                }
                Invalidate();
            }
            if (Time.unscaledTime - _courierHome >= 4f) InterruptCourier();
        }

        bool PresentCourier(RewardReceipt reward)
        {
            var trip = _courier;
            if (trip?.AwaitingReceipt != true || !OwnsSurface || !_world.CourierOnSite ||
                _ctx.Bus.BattlePending || _ctx.Bus.LocalBusy || !_ctx.GameState.CanWrite) return false;
            var current = _ctx.GameState.Snapshot;
            if (current == null || !trip.Accept(current, VisibleReceipt(current), reward)) return false;
            _dismissedReceipt = reward.RequestId;
            _world.ReturnCourier(trip.Resource);
            Invalidate();
            return true;
        }

        void BuildCourierHud(SliceSnapshot read)
        {
            var trip = _courier;
            _canvas.ShowPanel(false);
            _canvas.ShowJobs(true);
            _canvas.Hud.SetInteractable(_courierHome >= 0);
            BuildHarvestMarkers(read, true);
            // Keep Recall in a stable position at the bottom of the dock.
            // A cheer affects the current walking leg only, never the order.
            if (_world.CanCheerCourier)
            {
                bool outbound = trip.Outbound;
                Button(_canvas.Jobs, Loc.Get("ui.courier.cheer"), "auth.courier.cheer", () =>
                {
                    if (_courier != trip || trip.Outbound != outbound || trip.AwaitingReceipt ||
                        !SameCheckpoint(read, _ctx.GameState.Snapshot)) return;
                    if (_world.CheerCourier()) Invalidate();
                });
            }
            if (_courierHome >= 0 && _ctx.GameState.CanWrite && !_ctx.Bus.LocalBusy &&
                read.ActiveDragons.Any(d => d.Id == trip.DragonId))
            {
                bool food = trip.Resource == "food";
                Button(_canvas.Jobs, Loc.Get(food ? "ui.work.care" : "ui.work.open"), "auth.courier.next", () =>
                {
                    if (_courier != trip || _courierHome < 0 || !SameCheckpoint(read, _ctx.GameState.Snapshot) ||
                        !_ctx.GameState.CanWrite || _ctx.Bus.LocalBusy) return;
                    InterruptCourier();
                    Select("dragon", trip.DragonId);
                    if (!food)
                    {
                        OpenPanel(PanelView.Work);
                        FrameChoices(read);
                    }
                });
            }
            var label = trip.Outbound
                ? Loc.Format(_courierArrival < 0 ? "ui.courier.go" : "ui.courier.pick", ("site", _courierSite))
                : trip.AwaitingReceipt ? Loc.Get("ui.courier.wait")
                : Loc.Format(_courierHome < 0 ? "ui.courier.return" : "ui.courier.delivered",
                    ("n", N(trip.Amount)), ("resource", Loc.Get("res." + trip.Resource)));
            Button(_canvas.Jobs, label, "auth.courier.trip", () =>
            {
                if (trip != _courier) return;
                if (trip.Outbound || _courierHome >= 0) InterruptCourier();
                else _world.FocusDragon(trip.DragonId);
            });
            if (_courierHome >= 0) return;
            var marker = Ui.Node("Courier", MapMarkerLayer);
            UxId.Tag(marker.gameObject, "auth.courier.marker");
            marker.sizeDelta = new Vector2(60, 51);
            Ui.Stretch(Ui.Panel(marker, "Backing", Tokens.RadiusM, false).rectTransform);
            Ui.Place(ResourceIcon.Create(marker, trip.Resource, 28), Ui.Center, new Vector2(0, 5), new Vector2(28, 28));
            var bar = Ui.Bar(marker, "TripProgress", Tokens.BrandPrimary, 5);
            Ui.Place((RectTransform)bar.transform, Ui.BottomCenter, new Vector2(0, 6), new Vector2(44, 5));
            _bindings.Add(() =>
            {
                if (_courier != trip) return;
                ReserveMapHud();
                PlaceMapMarker(marker, _world.DragonTop(trip.DragonId));
                bar.Set(trip.AwaitingReceipt ? 1 : _world.CourierProgress);
            });
        }
    }
}
#endif
