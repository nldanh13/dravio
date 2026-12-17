#if UNITY_EDITOR
using System.Collections.Generic;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // Rehearse with the existing actor, shadow, selection and hit test. No
    // second copy of the dragon and no job, persistence or transport hooks.
    public sealed partial class IslandWorld
    {
        IReadOnlyList<SceneDragonVM> _visitModels;
        WorldDragon _visitor;
        WorldBuilding _visitTarget;
        int _visitCameraGesture;
        Vector3 _visitLastPosition, _visitReturnFocus;
        float _visitReturnDistance;

        public void FrameWorkChoices(Vector3 center)
        {
            if (_authoritative && SceneVisible && Camera != null && Camera.Cam != null)
                FocusBesidePanel(center, IslandCamera.MidDistance);
        }

        public bool WorkPreviewActive => _visitor != null && _visitor.Visiting;
        public bool WorkPreviewOnSite => WorkPreviewActive && _visitor.OnSite;

        public bool StartWorkPreview(SliceSnapshot snapshot, string dragonId, string buildingId,
            LocalIslandLandscape scenery = null)
        {
            if (!_authoritative || !SceneVisible || Camera == null || Camera.Cam == null || WorkPreviewActive ||
                string.IsNullOrEmpty(dragonId) || string.IsNullOrEmpty(buildingId)) return false;
            if (!_dragons.TryGetValue(dragonId, out var actor)) return false;
            if (!_buildings.TryGetValue(buildingId, out var target)) return false;
            if (actor == null || !actor.isActiveAndEnabled || actor.Working ||
                target == null || !target.isActiveAndEnabled || target.Busy) return false;
            var route = LocalDragonVisit.Plan(snapshot, _visitModels, dragonId, buildingId, scenery);
            if (route == null || (target.Center - Point(route.LookAt)).sqrMagnitude > .001f ||
                (actor.Home - Point(route.Sample(0, out _))).sqrMagnitude > .001f) return false;
            _visitor = actor;
            _visitTarget = target;
            _visitReturnFocus = Camera.Focus;
            _visitReturnDistance = Camera.Distance;
            _visitCameraGesture = Camera.ManualViewChange;
            actor.BeginVisit(route);
            FrameVisit();
            return true;
        }

        static Vector3 Point(V3 p) => new Vector3(p.X, 0, p.Z);

        public void StopWorkPreview()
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

        void LateUpdate()
        {
            if (_visitor == null) return;
            if (!WorkPreviewActive || _visitTarget == null || _visitTarget.Busy || !_visitTarget.isActiveAndEnabled)
            {
                StopWorkPreview();
                return;
            }
            if (_visitor.transform.localPosition != _visitLastPosition) FrameVisit();
        }

        void FrameVisit()
        {
            // Follow to the right of the detail panel, yielding permanently
            // to the first manual pan or zoom in this rehearsal.
            if (Camera == null || Camera.Cam == null || Camera.ManualViewChange != _visitCameraGesture) return;
            var here = _visitLastPosition = _visitor.transform.localPosition;
            var to = _visitTarget.Center - here;
            var aim = here + Vector3.ClampMagnitude(to, 2f) * .5f;
            FocusBesidePanel(aim, IslandCamera.NearDistance);
        }
    }

    public sealed partial class WorldDragon
    {
        const float VisitPause = 3f;
        LocalDragonVisit _visit;
        float _visitTime;
        bool _stillVisit;

        internal bool Visiting => _visit != null;
        internal bool OnSite => Visiting && !_moving;

        internal void BeginVisit(LocalDragonVisit route)
        {
            _visit = route;
            _visitTime = -(transform.localPosition - Home).magnitude / LocalDragonVisit.Speed;
            _hold = _happy = _eat = _play = _beg = 0;
            _stillVisit = DisplaySettings.ReducedMotion;
            AdvanceVisit(0);
        }

        internal void EndVisit()
        {
            if (_visit == null) return;
            _visit = null;
            _moving = false;
            _wait = 1.5f;
            transform.localPosition = _target = Home;
            transform.localRotation = FaceCamera(0);
        }

        static Vector3 GroundPoint(V3 p) => new Vector3(p.X, 0, p.Z);

        void AdvanceVisit(float dt)
        {
            float arrive = _visit.WalkSeconds;
            float depart = arrive + VisitPause;
            _visitTime += dt;
            _stillVisit |= DisplaySettings.ReducedMotion;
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
    }
}
#endif
