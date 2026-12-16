#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        // Local visual preference only. No account identifiers, inventory,
        // commands or session tokens are stored as preference values.
        readonly Dictionary<string, (int X, int Z)> _preferredHomes = new Dictionary<string, (int, int)>();
        List<SceneBuildingVM> _visibleBuildings;
        (int X, int Z)? _restDraft;
        string _restNotice;
        bool _focusAfterRest;
        GameObject _restRing;
        Material _restRingMaterial;

        static string RestKey(string uid, string dragon)
            => "Dravio.Local.Rest.v1." + Hash128.Compute(uid.Length + "|" + uid + "|" + dragon);

        void ReadRestPreferences(SliceSnapshot snapshot)
        {
            _preferredHomes.Clear();
            if (snapshot.ConfigVersion != 1 || snapshot.CompletedSteps.Length != 11 ||
                !snapshot.ServerReady || string.IsNullOrEmpty(snapshot.Uid)) return;
            const int side = BuildingCatalog.IslandSize;
            foreach (var row in snapshot.ActiveDragons)
            {
                if (string.IsNullOrWhiteSpace(row?.Id)) continue;
                int packed = PlayerPrefs.GetInt(RestKey(snapshot.Uid, row.Id), -1);
                if (packed >= 0 && packed < side * side)
                    _preferredHomes[row.Id] = (packed / side, packed % side);
            }
        }

        bool CanChooseRest(SliceSnapshot read) => OwnsSurface && _panelOpen && _confirmAction == null &&
            !_ctx.Bus.LocalBusy && !_ctx.Bus.BattlePending && _ctx.GameState.CanWrite &&
            read != null && read.ServerReady && !string.IsNullOrEmpty(read.Uid) && _kind == "dragon" &&
            _islandDragons.Any(d => d.DragonId == _id) && SameCheckpoint(read, _ctx.GameState.Snapshot);

        void RestControl(Transform body, SliceSnapshot snapshot, string id)
        {
            if (_restNotice != null) Label(body, Loc.Get(_restNotice), id: "auth.rest.notice");
            bool saved = _preferredHomes.TryGetValue(id, out var spot);
            var active = _islandDragons.FirstOrDefault(d => d.DragonId == id);
            if (saved && active != null && (active.X != spot.X || active.Z != spot.Z))
                Label(body, Loc.Get("ui.local_p1.rest_fallback"));
            var edit = Button(body, Loc.Get(saved ? "ui.local_p1.rest_change" : "ui.local_p1.rest_choose"),
                "auth.rest.choose", () =>
                {
                    if (id != _id || !CanChooseRest(snapshot)) return;
                    _restDraft = null;
                    _restNotice = null;
                    OpenPanel(PanelView.Rest);
                    // Open a wider view with the current spot beside the selector.
                    var offset = Quaternion.Euler(0, IslandCamera.Yaw, 0) * Vector3.right * 6f;
                    _world.Camera.MoveTo(new Vector3(active.X, 0, active.Z) - offset, IslandCamera.MidDistance,
                        instant: DisplaySettings.ReducedMotion);
                });
            bool ready = active != null && CanChooseRest(snapshot);
            edit.SetEnabled(ready, ready ? null : BusyReason() ?? T("read_only"));
        }

        bool RestSpaceAvailable(SliceSnapshot snapshot) => _restDraft.HasValue &&
            AuthoritativeIslandProjection.CanRestAt(snapshot, _visibleBuildings, _islandDragons,
                _id, _restDraft.Value.X, _restDraft.Value.Z);

        void PickRest(Vector2 screen)
        {
            if (!CanChooseRest(_shown) || !Screen.safeArea.Contains(screen) || !_world.Camera.Ground(screen, out var hit)) return;
            _generation++; // Retire the previous Save target before rendering a new one.
            _restDraft = (Mathf.RoundToInt(hit.x), Mathf.RoundToInt(hit.z));
            _restNotice = null;
            Invalidate();
        }

        void BuildRestPanel(Transform body, SliceSnapshot snapshot)
        {
            Label(body, Loc.Get("ui.local_p1.rest_choose"), true);
            Label(body, Loc.Get("ui.local_p1.rest_hint"));
            bool allowed = CanChooseRest(snapshot);
            bool valid = allowed && RestSpaceAvailable(snapshot);
            if (_restNotice != null) Label(body, Loc.Get(_restNotice));
            if (allowed && _restDraft.HasValue)
            {
                Label(body, Loc.Get(valid ? "ui.local_p1.rest_ready" : "ui.local_p1.rest_blocked"), id: "auth.rest.status");
                var point = _restDraft.Value;
                if (_restRing == null)
                {
                    _restRing = WorldKit.Flat("RestCandidate", _world.transform, Vector3.zero,
                        2f * (WorldDragon.WanderRadius + .5f), Color.white, WorldKit.RingTexture());
                    _restRingMaterial = _restRing.GetComponent<Renderer>().sharedMaterial;
                }
                _restRing.transform.localPosition = new Vector3(point.X, .06f, point.Z);
                _restRingMaterial.color = valid ? new Color(.1f, .85f, .6f) : new Color(1, .18f, .12f);
            }
            else HideRestRing();
            var unavailable = allowed ? null : BusyReason() ?? T("read_only");
            string reason = unavailable ?? (valid ? null : Loc.Get(_restDraft.HasValue
                ? "ui.local_p1.rest_blocked" : "ui.local_p1.rest_hint"));
            Button(body, Loc.Get("ui.local_p1.rest_save"), "auth.rest.save",
                () => SaveRest(snapshot, false), true).SetEnabled(valid, reason);
            if (_preferredHomes.ContainsKey(_id))
                Button(body, Loc.Get("ui.local_p1.rest_auto"), "auth.rest.auto",
                    () => SaveRest(snapshot, true)).SetEnabled(allowed, unavailable);
            Button(body, Loc.Get("ui.btn.cancel"), "auth.rest.cancel", CancelRest);
        }

        void SaveRest(SliceSnapshot snapshot, bool reset)
        {
            if (_panelView != PanelView.Rest || !CanChooseRest(snapshot) || (!reset && !RestSpaceAvailable(snapshot))) return;
            var key = RestKey(snapshot.Uid, _id);
            try
            {
                if (reset) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetInt(key, _restDraft.Value.X * BuildingCatalog.IslandSize + _restDraft.Value.Z);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                _restNotice = "ui.local_p1.rest_failed";
                Invalidate();
                return;
            }
            _dirty = true;
            _focusAfterRest = true;
            OpenPanel(PanelView.Overview);
            _restNotice = reset ? null : "ui.local_p1.rest_saved";
        }

        void CancelRest()
        {
            OpenPanel(PanelView.Overview);
            if (_kind == "dragon" && _id != null) _world.FocusDragon(_id);
        }

        void HideRestRing()
        {
            if (_restRing != null) { _restRing.SetActive(false); Object.Destroy(_restRing); }
            if (_restRingMaterial != null) Object.Destroy(_restRingMaterial);
            _restRing = null;
            _restRingMaterial = null;
        }

        void ClearRestDraft()
        {
            _restDraft = null;
            _restNotice = null;
            HideRestRing();
        }
    }
}
#endif
