using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    public sealed partial class IslandWorld
    {
        DragonRoutineMap _routineMap;
        readonly List<V3> _stops = new List<V3>();
        internal bool SeekShelter { get; private set; }

        // Same actors, picking, LOD icons and receipt gestures as the rest of the island.
        public void SyncCampaignDragons(IslandState state, long now, P1Rules rules,
            List<SceneDragonVM> models, string selectedId)
        {
            foreach (var model in models)
                model.IdleStyle = IslandPresenter.CampaignPose(state.Dragon(model.DragonId), rules);
            SyncDragons(models, selectedId);

            bool changed = _routineMap == null || !_routineMap.Matches(state);
            if (changed) _routineMap = new DragonRoutineMap(state, rules.Buildings);
            var phase = state.Core.Phase(state, now);
            SeekShelter = phase == CorePhase.Warning || phase == CorePhase.Storm;
            foreach (var actor in _dragons.Values)
                actor.JoinIsland(this, changed);
        }

        internal LocalDragonVisit Walk(WorldDragon actor, DragonRoutine activity, int turn, out WorldDragon friend)
        {
            friend = null;
            float nearest = float.PositiveInfinity;
            _stops.Clear();
            foreach (var other in _dragons.Values)
            {
                if (other == actor) continue;
                _stops.Add(WorldDragon.Ground(other.Home));
                if (other.Routine != null) _stops.Add(other.Routine.Destination);
                if (activity != DragonRoutine.Socialize || !other.CanGreet) continue;
                float distance = (other.Home - actor.Home).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                friend = other;
            }
            if (activity == DragonRoutine.Socialize && friend == null) return null;
            return _routineMap.Plan(WorldDragon.Ground(actor.Home), activity, turn,
                friend == null ? V3.Zero : WorldDragon.Ground(friend.Home), _stops);
        }
    }

    public sealed partial class WorldDragon
    {
        IslandWorld _routineWorld;
        WorldDragon _peer;
        DragonRoutine _activity;
        int _turn;
        float _walked, _pause;
        bool _headingHome;
        internal LocalDragonVisit Routine { get; private set; }
        internal static V3 Ground(Vector3 p) => new V3(p.x, 0, p.z);
        public bool Sheltered => Routine != null && _activity == DragonRoutine.Shelter &&
            !_headingHome && _walked >= Routine.WalkSeconds;
        internal bool CanGreet => _routineWorld != null && isActiveAndEnabled && !_working && !_selected &&
            _style == DragonIdleStyle.Playful && _hold <= 0 && !Happy && !Playing && !Eating &&
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            !Visiting &&
#endif
            Routine == null && _peer == null;

        internal void JoinIsland(IslandWorld world, bool layoutChanged)
        {
            _routineWorld = world;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (Visiting) return;
#endif
            if (layoutChanged) ResetRoutine();
        }

        void LeavePair()
        {
            if (_peer != null && _peer._peer == this) _peer._peer = null;
            _peer = null;
        }

        void ResetRoutine()
        {
            LeavePair();
            if (Routine == null) return;
            Routine = null;
            _moving = _headingHome = false;
            _walked = _pause = 0;
            _wait = 1.4f + (float)_rng.NextDouble() * 2.6f;
            transform.localPosition = Home;
        }

        void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < .0001f) return;
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation,
                Quaternion.LookRotation(direction), 310f * dt);
        }

        void BeginRoutine(bool storm)
        {
            bool hungry = _style == DragonIdleStyle.Hungry;
            _activity = storm ? DragonRoutine.Shelter : hungry ? DragonRoutine.SeekFood :
                _turn % 3 == 0 ? DragonRoutine.Tend : _turn % 3 == 1 ? DragonRoutine.Socialize : DragonRoutine.Wander;
            int seed = _activity == DragonRoutine.Tend ? _turn / 3 : _rng.Next(8);
            Routine = _routineWorld.Walk(this, _activity, seed, out var friend);
            if (!storm && !hungry) _turn++;
            if (Routine == null && !storm)
            {
                _activity = DragonRoutine.Wander;
                Routine = _routineWorld.Walk(this, _activity, _rng.Next(8), out friend);
            }
            if (Routine == null)
            {
                _wait = 3f;
                return;
            }
            if (_activity == DragonRoutine.Socialize)
            {
                _peer = friend;
                friend._peer = this;
            }
        }

        void FollowRoute(float dt, float speed)
        {
            float end = Routine.WalkSeconds;
            _walked = Mathf.MoveTowards(_walked, _headingHome ? 0 : end, dt * speed / LocalDragonVisit.Speed);
            var p = Routine.Sample(_walked, out var heading);
            transform.localPosition = new Vector3(p.X, 0, p.Z);
            Face(new Vector3(heading.X, 0, heading.Z) * (_headingHome ? -1 : 1), dt);
            _moving = true;
            if (_headingHome && _walked <= 0) ResetRoutine();
        }

#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        // A real courier starts at Home. Retrace any longer ambient walk first, instead of
        // letting the default short approach cut diagonally through buildings.
        bool ReturnForCourier(float dt)
        {
            LeavePair();
            if (Routine == null) return false;
            _headingHome = true;
            FollowRoute(dt, LocalDragonVisit.Speed);
            if (Routine == null) _visitTime = 0;
            return true;
        }
#endif

        // Returns a visual work pose only. Working, orders and reward eligibility are server-owned.
        bool AdvanceRoutine(float dt)
        {
            if (_working || DisplaySettings.ReducedMotion)
            {
                ResetRoutine();
                Wander();
                return _working;
            }
            bool night = NightBorder.Level > .6f;
            bool storm = _routineWorld.SeekShelter;
            bool rest = _style == DragonIdleStyle.Rest || (night && !storm);
            if (night) _hold = _happy = _eat = _beg = _play = 0;
            if (_hold > 0 || _selected && !storm && !rest)
            {
                LeavePair();
                _hold = Mathf.Max(0, _hold - dt);
                _moving = false;
                return false;
            }
            if (rest || storm || _style != DragonIdleStyle.Playful) LeavePair();
            if (Routine == null)
            {
                _moving = false;
                if (rest) return false;
                if (_peer != null)
                {
                    Face(_peer.transform.localPosition - transform.localPosition, dt);
                    return false;
                }
                _wait -= dt;
                if (_wait > 0)
                {
                    transform.localRotation = Quaternion.RotateTowards(transform.localRotation, FaceCamera(0), 180f * dt);
                    return false;
                }
                BeginRoutine(storm);
                if (Routine == null) return false;
            }

            if (rest || storm != (_activity == DragonRoutine.Shelter) ||
                _activity == DragonRoutine.Socialize && _peer == null ||
                _activity == DragonRoutine.SeekFood && _style != DragonIdleStyle.Hungry ||
                _activity == DragonRoutine.Tend && _style != DragonIdleStyle.Playful)
                _headingHome = true;
            if (_headingHome || _walked < Routine.WalkSeconds)
            {
                if (_headingHome) LeavePair();
                FollowRoute(dt, storm || rest ? 2.5f : 1.05f + .6f * _scale);
                return false;
            }

            _moving = false;
            var focus = Routine.LookAt;
            Face(new Vector3(focus.X, 0, focus.Z) - transform.localPosition, dt);
            if (storm) return false;
            float last = _pause;
            _pause += dt;
            if (last < .45f && _pause >= .45f)
            {
                // Hunger can request food. Only WorldDragon.Fed, after a receipt, can start eating.
                if (_activity == DragonRoutine.SeekFood) _beg = BegSeconds;
                if (_peer != null) _peer._play = _play = PlaySeconds;
                else if (_activity == DragonRoutine.Wander && _style == DragonIdleStyle.Playful) _play = PlaySeconds;
            }
            if (_pause > (_activity == DragonRoutine.Tend ? 4.5f : 2.7f)) _headingHome = true;
            return _activity == DragonRoutine.Tend;
        }
    }
}
