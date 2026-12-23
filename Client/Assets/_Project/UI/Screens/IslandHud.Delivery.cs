#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.Screens
{
    public sealed partial class IslandHud
    {
        IslandDelivery _trip;
        UiButton _tripButton, _cheer;
        float _arrived;
        bool _sent;
        long _cargo;

        void BuildDelivery()
        {
            _cheer = Ui.Button(_leftContent, ButtonKind.Secondary, Loc.Get("ui.courier.cheer"), "courier.cheer");
            _cheer.Clicked += () => { if (_trip != null) Ctx.Root.World.CheerCourier(); };
            _cheer.transform.SetAsFirstSibling();
            _cheer.gameObject.SetActive(false);
            _tripButton = Ui.Button(_leftContent, ButtonKind.Primary, "", "courier.trip");
            _tripButton.Clicked += () =>
            {
                if (_trip == null) return;
                if (!_sent) EndDelivery();
                else if (_cargo > 0) Ctx.Root.World.FocusDragon(_trip.Dragon);
            };
            _tripButton.transform.SetAsFirstSibling();
            _tripButton.gameObject.SetActive(false);
        }

        internal bool BeginDelivery(IslandDelivery trip)
        {
            if (!Ctx.Campaign || _trip != null || !isActiveAndEnabled || Ctx.Root.CurrentDialog != null ||
                Ctx.Root.SystemShown.HasValue || Ctx.Root.StackDepth != 0 ||
                !trip.Current(Ctx.State, Ctx.Now, Ctx.Rules) || !Ctx.Root.World.StartDelivery(trip)) return false;
            _trip = trip;
            _arrived = -1;
            _sent = false;
            _cargo = 0;
            Ctx.Root.ClosePanel();
            _campaign.gameObject.SetActive(false);
            _tripButton.gameObject.SetActive(true);
            var scroll = _leftDock.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1;
            UpdateDelivery();
            return true;
        }

        void UpdateDelivery()
        {
            var site = Ctx.State.Building(_trip.Building);
            string label = _cargo > 0 ? DeliveryLabel("ui.courier.return") :
                _sent ? Loc.Get("ui.courier.wait") :
                Loc.Format(_arrived < 0 ? "ui.courier.go" : "ui.courier.pick",
                    ("site", Ctx.Rules.Buildings.Get(site.TypeId).Name.Get(Loc.Current)));
            _tripButton.SetLabel(label);
            _tripButton.SetEnabled(!_sent || _cargo > 0);
            _cheer.gameObject.SetActive(Ctx.Root.World.CanCheerCourier);
            LayoutHud();
        }

        string DeliveryLabel(string key) => Loc.Format(key,
            ("n", Fmt.Number(_cargo, NumberStyle.Full, Loc.Current)), ("resource", Loc.Get("res." + _trip.Resource)));

        void Update()
        {
            if (_trip == null) return;
            var root = Ctx.Root;
            var world = root.World;
            if (!Ctx.State.Online || root.CurrentDialog != null || root.OpenPanelId != null ||
                root.StackDepth > 0 || root.SystemShown.HasValue || !world.SceneVisible ||
                (!_sent && !_trip.Current(Ctx.State, Ctx.Now, Ctx.Rules)))
            {
                EndDelivery();
                return;
            }
            if (!world.CourierActive)
            {
                if (_cargo > 0)
                {
                    root.Toast(DeliveryLabel("ui.courier.delivered"), ToastKind.Success);
                    world.CelebrateDelivery(_trip.Dragon, _trip.Building);
                }
                EndDelivery();
                return;
            }

            if (_cheer.gameObject.activeSelf != world.CanCheerCourier) UpdateDelivery();
            if (_sent || !world.CourierOnSite) return;
            if (_arrived < 0)
            {
                _arrived = Time.unscaledTime;
                UpdateDelivery();
            }
            if (!DisplaySettings.ReducedMotion && Time.unscaledTime - _arrived < .75f) return;
            var trip = _trip;
            _sent = true;
            UpdateDelivery();
            // The same operation and pending key as manual harvest. If this HUD
            // is dismissed, CommandBus still applies the committed state once.
            if (!Ctx.Bus.Send(BuildingPresenter.CollectEndpoint, trip.Building, "collect:" + trip.Building, r =>
            {
                if (this == null || !isActiveAndEnabled || _trip != trip) return;
                if (!r.Accepted || !world.CourierOnSite || r.CollectedResource != trip.Resource ||
                    r.CollectedAmount <= 0 || !r.CollectedMilli.TryGetValue(trip.Building, out long milli) ||
                    milli / 1000 != r.CollectedAmount)
                {
                    EndDelivery();
                    return;
                }
                _cargo = r.CollectedAmount;
                root.PlayHarvest(trip.Building, trip.Resource, _cargo);
                world.ReturnCourier(trip.Resource);
                UpdateDelivery();
            })) EndDelivery();
        }

        void OnDisable()
        {
            if (_trip != null) EndDelivery();
        }

        void EndDelivery()
        {
            _trip = null;
            if (Ctx.Root != null && Ctx.Root.World != null) Ctx.Root.World.StopCourier();
            // Opening a full-screen view disables this HUD temporarily. Reset
            // the dock now so the next visit never displays a stale trip.
            if (_tripButton != null) _tripButton.gameObject.SetActive(false);
            if (_cheer != null) _cheer.gameObject.SetActive(false);
            if (_campaign != null) _campaign.gameObject.SetActive(true);
            if (isActiveAndEnabled) LayoutHud();
        }
    }
}
#endif
