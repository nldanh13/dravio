#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // A visit and a harvest delivery share the same actor, shadow and route.
    // Only the caller that reconciles the harvest can load the basket.
    public sealed partial class IslandWorld
    {
        IReadOnlyList<SceneDragonVM> _visitModels;
        WorldDragon _visitor;
        WorldBuilding _visitTarget;
        Vector3 _visitSite;
        int _visitCameraGesture;
        Vector3 _visitLastPosition, _visitReturnFocus;
        float _visitReturnDistance;

        public void FrameWorkChoices(Vector3 center)
        {
            if (_authoritative && SceneVisible && Camera != null && Camera.Cam != null)
                FocusBesidePanel(center, IslandCamera.MidDistance);
        }

        bool TripActive => _visitor != null && _visitor.Visiting;
        public bool WorkPreviewActive => TripActive && !_visitor.IsCourier;
        public bool WorkPreviewOnSite => WorkPreviewActive && _visitor.OnSite;
        public bool CourierActive => TripActive && _visitor.IsCourier;
        public bool CourierOnSite => CourierActive && _visitor.OnSite;
        public bool CourierReturning => CourierActive && _visitor.Returning;
        public float CourierProgress => CourierActive ? _visitor.LegProgress : 0f;
        public bool CanCheerCourier => SceneVisible && CourierActive && _visitor.CanSprint &&
            _visitTarget != null && _visitTarget.isActiveAndEnabled && !_visitTarget.Busy && _visitTarget.Center == _visitSite;

        public bool CheerCourier()
        {
            if (!CanCheerCourier) return false;
            _visitor.Sprint();
            return true;
        }

        public bool StartCourier(SliceSnapshot snapshot, string dragonId, string buildingId,
            LocalIslandLandscape scenery = null) => StartTrip(snapshot, dragonId, buildingId, scenery, true);

        internal void CelebrateDelivery(string dragon, string site)
        {
            if (_authoritative || !SceneVisible || DisplaySettings.ReducedMotion ||
                Dravio.UI.Kit.NightBorder.Level > .6f) return;
            if (_dragons.TryGetValue(dragon, out var actor) && actor != null && !actor.Working &&
                _buildings.TryGetValue(site, out var target) && target != null)
                actor.WatchHarvest(target.Center);
        }

        public void ReturnCourier(string resource)
        {
            if (!CourierOnSite) return;
            _visitor.LoadBasket(resource);
            if (!TripActive) StopTrip();
        }

        public void StopCourier()
        {
            if (CourierActive) StopTrip();
        }

        public bool StartWorkPreview(SliceSnapshot snapshot, string dragonId, string buildingId,
            LocalIslandLandscape scenery = null) => StartTrip(snapshot, dragonId, buildingId, scenery, false);

        bool StartTrip(SliceSnapshot snapshot, string dragonId, string buildingId, LocalIslandLandscape scenery, bool courier)
        {
            if (!_authoritative || !SceneVisible || Camera == null || Camera.Cam == null || TripActive ||
                string.IsNullOrEmpty(dragonId) || string.IsNullOrEmpty(buildingId)) return false;
            if (!_dragons.TryGetValue(dragonId, out var actor)) return false;
            if (!_buildings.TryGetValue(buildingId, out var target)) return false;
            if (actor == null || !actor.isActiveAndEnabled || actor.Working ||
                target == null || !target.isActiveAndEnabled || target.Busy) return false;
            var route = courier
                ? LocalDragonVisit.PlanCourier(snapshot, _visitModels, dragonId, buildingId, scenery)
                : LocalDragonVisit.Plan(snapshot, _visitModels, dragonId, buildingId, scenery);
            return Launch(actor, target, route, courier);
        }

        internal bool StartDelivery(IslandDelivery delivery)
        {
            if (_authoritative || !SceneVisible || Camera == null || Camera.Cam == null || TripActive ||
                delivery == null || !_dragons.TryGetValue(delivery.Dragon, out var actor) ||
                !_buildings.TryGetValue(delivery.Building, out var target) ||
                actor == null || !actor.isActiveAndEnabled || actor.Working ||
                target == null || !target.isActiveAndEnabled || target.Busy) return false;
            return Launch(actor, target, delivery.Route, true);
        }

        bool Launch(WorldDragon actor, WorldBuilding target, LocalDragonVisit route, bool courier)
        {
            if (route == null || (target.Center - Point(route.LookAt)).sqrMagnitude > .001f ||
                (actor.Home - Point(route.Sample(0, out _))).sqrMagnitude > .001f) return false;
            _visitor = actor;
            _visitTarget = target;
            _visitSite = target.Center;
            _visitReturnFocus = Camera.Focus;
            _visitReturnDistance = Camera.Distance;
            _visitCameraGesture = Camera.ManualViewChange;
            actor.BeginVisit(route, courier);
            FrameVisit();
            return true;
        }

        static Vector3 Point(V3 p) => new Vector3(p.X, 0, p.Z);

        public void StopWorkPreview()
        {
            if (WorkPreviewActive) StopTrip();
        }

        void StopTrip()
        {
            if (_visitor != null)
            {
                _visitor.EndVisit();
                if (Camera != null && Camera.Cam != null && Camera.ManualViewChange == _visitCameraGesture)
                    Camera.MoveTo(_visitReturnFocus, _visitReturnDistance, instant: DisplaySettings.ReducedMotion);
            }
            _visitor = null;
            _visitTarget = null;
        }

        partial void FollowVisit()
        {
            if (_visitor == null) return;
            if (!TripActive || _visitTarget == null || _visitTarget.Busy || !_visitTarget.isActiveAndEnabled ||
                _visitTarget.Center != _visitSite)
            {
                StopTrip();
                return;
            }
            if (_visitor.transform.localPosition != _visitLastPosition) FrameVisit();
        }

        void FrameVisit()
        {
            // A manual pan or zoom takes ownership until the end of the trip.
            if (Camera == null || Camera.Cam == null || Camera.ManualViewChange != _visitCameraGesture) return;
            var here = _visitLastPosition = _visitor.transform.localPosition;
            var to = (_visitor.Returning ? _visitor.Home : _visitSite) - here;
            var aim = here + Vector3.ClampMagnitude(to, 2f) * .5f;
            if (_visitor.IsCourier) Camera.MoveTo(aim, IslandCamera.NearDistance);
            else FocusBesidePanel(aim, IslandCamera.NearDistance);
        }
    }

    public sealed partial class WorldDragon
    {
        const float VisitPause = 3f;
        const float LoadSeconds = .42f, UnloadSeconds = .38f;
        LocalDragonVisit _visit;
        float _visitTime;
        bool _stillVisit;
        CourierBasket _basket;
        CourierTrail _trail;
        float[] _waypoints;
        int _nextWaypoint;
        float _sprintLeft, _carry;
        bool _cheered;
        internal bool IsCourier { get; private set; }
        internal bool Returning { get; private set; }

        internal bool Visiting => _visit != null;
        internal bool OnSite => Visiting && !Returning && _visitTime >= _visit.WalkSeconds &&
            (IsCourier || _visitTime < _visit.WalkSeconds + VisitPause);
        internal float LegProgress => Mathf.Clamp01((_visitTime - (Returning ? LoadSeconds : 0f)) / _visit.WalkSeconds);

        internal bool CanSprint => IsCourier && _moving && !_cheered && !_stillVisit && !DisplaySettings.ReducedMotion &&
            _visitTime >= (Returning ? LoadSeconds : 0f) && _visitTime < _visit.WalkSeconds + (Returning ? LoadSeconds : 0f);

        internal void Sprint()
        {
            if (!CanSprint) return;
            _cheered = true;
            _sprintLeft = .75f;
        }

        internal void BeginVisit(LocalDragonVisit route, bool courier)
        {
            _visit = route;
            IsCourier = courier;
            _visitTime = -(transform.localPosition - Home).magnitude / LocalDragonVisit.Speed;
            _hold = _happy = _eat = _play = _beg = 0;
            _stillVisit = DisplaySettings.ReducedMotion;
            if (courier && !_stillVisit)
            {
                _basket = new CourierBasket(_model, _middleY, _islandShadow);
                // Home is a grid vertex. Count backwards from the destination
                // by whole cells to retain the shorter diagonal first segment.
                int steps = Mathf.CeilToInt(route.WalkSeconds * LocalDragonVisit.Speed);
                _waypoints = new float[steps + 1];
                for (int i = 1; i <= steps; i++)
                    _waypoints[i] = route.WalkSeconds - (steps - i) / LocalDragonVisit.Speed;
                _nextWaypoint = 1;
                _trail = CourierTrail.Create(transform.parent, route, _waypoints);
                if (_overview) _trail.gameObject.SetActive(false);
            }
            AdvanceVisit(0);
        }

        internal void LoadBasket(string resource)
        {
            if (!IsCourier || !OnSite) return;
            if (_stillVisit || DisplaySettings.ReducedMotion || _basket == null || !_basket.Fill(resource, _islandShadow))
            {
                EndVisit();
                return;
            }
            Returning = true;
            _nextWaypoint = _waypoints.Length - 2;
            _cheered = false;
            _visitTime = _carry = _sprintLeft = 0;
            AdvanceVisit(0);
        }

        internal void EndVisit()
        {
            if (_visit == null) return;
            _visit = null;
            IsCourier = Returning = _cheered = false;
            _carry = _sprintLeft = 0;
            _waypoints = null;
            ClearTrail();
            _basket?.Remove();
            _basket = null;
            _moving = false;
            _wait = 1.5f;
            transform.localPosition = _target = Home;
            transform.localRotation = FaceCamera(0);
        }

        static Vector3 GroundPoint(V3 p) => new Vector3(p.X, 0, p.Z);

        void ClearTrail()
        {
            if (_trail != null) _trail.Remove();
            _trail = null;
        }

        // Only advance the route clock faster. Turning, the actor's gait,
        // the pickup window and the basket still use real frame deltas.
        void AdvanceCourierClock(float dt)
        {
            if (dt <= 0) return;
            float start = Returning ? LoadSeconds : 0f;
            if (_visitTime < start)
            {
                _visitTime = Mathf.Min(start, _visitTime + dt);
                return;
            }
            if (_visitTime >= start + _visit.WalkSeconds)
            {
                _visitTime += dt;
                return;
            }
            float extra = Mathf.Min(dt, _sprintLeft);
            _sprintLeft -= extra;
            float next = _waypoints[_nextWaypoint];
            float stop = Returning ? start + (_visit.WalkSeconds - next) : next;
            float time = _visitTime + dt + extra + _carry;
            _visitTime = Mathf.Min(time, stop);
            _carry = 0;
            if (time < stop) return;

            // Show every turn even after a hitch. Carry a bounded remainder
            // along the path only, never into pickup or unloading.
            _nextWaypoint += Returning ? -1 : 1;
            if (_nextWaypoint >= 0 && _nextWaypoint < _waypoints.Length)
                _carry = Mathf.Min(.12f, time - stop);
            else _sprintLeft = 0;
        }

        void AdvanceVisit(float dt)
        {
            float arrive = _visit.WalkSeconds;
            float depart = IsCourier ? float.PositiveInfinity : arrive + VisitPause;
            _stillVisit |= DisplaySettings.ReducedMotion;
            if (IsCourier && !_stillVisit)
            {
                AdvanceCourierClock(dt);
                if (!_overview && _trail != null) _trail.Draw(LegProgress * arrive, Returning, _sprintLeft > 0);
            }
            else
            {
                _visitTime += dt;
                if (_stillVisit) ClearTrail();
            }
            if (Returning)
            {
                AdvanceDelivery(dt, arrive);
                return;
            }
            if (_stillVisit && _visitTime < arrive) _visitTime = arrive;
            if (_visitTime >= depart + arrive || (_stillVisit && _visitTime >= depart))
            {
                EndVisit();
                return;
            }

            Vector3 direction;
            _moving = _visitTime < arrive || _visitTime >= depart;
            if (_visitTime < 0)
            {
                // Gather from the current wander pose inside its clear home radius.
                direction = Home - transform.localPosition;
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, Home, LocalDragonVisit.Speed * dt);
            }
            else if (_moving)
            {
                bool returning = _visitTime >= depart;
                float t = returning ? arrive - (_visitTime - depart) : _visitTime;
                transform.localPosition = GroundPoint(_visit.Sample(t, out var heading));
                direction = GroundPoint(heading) * (returning ? -1f : 1f);
            }
            else
            {
                transform.localPosition = GroundPoint(_visit.Destination);
                direction = GroundPoint(_visit.LookAt) - transform.localPosition;
            }
            if (direction.sqrMagnitude < .0001f) return;
            var face = Quaternion.LookRotation(direction);
            transform.localRotation = _stillVisit ? face : Quaternion.RotateTowards(transform.localRotation, face, 540f * dt);
        }

        void AdvanceDelivery(float dt, float walk)
        {
            if (_stillVisit) { EndVisit(); return; }
            // Turn while the bundle drops into the pannier, retrace the same
            // collision-free path, then ease out at the original resting spot.
            float elapsed = _visitTime - LoadSeconds;
            float unload = Mathf.Clamp01((elapsed - walk) / UnloadSeconds);
            _moving = elapsed >= 0 && elapsed < walk;
            transform.localPosition = GroundPoint(_visit.Sample(Mathf.Clamp(walk - elapsed, 0, walk), out var heading));
            var face = elapsed < walk ? Quaternion.LookRotation(-GroundPoint(heading)) : FaceCamera(0);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, face, 540f * dt);
            _basket.Pose(Mathf.Clamp01(_visitTime / LoadSeconds), unload, _motionPhase);
            if (unload < 1f) return;
            EndVisit();
            _hold = _happy = .9f;
        }
    }
}
#endif
