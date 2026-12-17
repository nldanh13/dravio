#if UNITY_EDITOR
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.UI.World;
using UnityEngine;

namespace Dravio.App
{
    public sealed partial class AuthoritativeIslandView
    {
        LocalIslandLandscape _garden;
        IslandLandscapeMesh _gardenMesh;

        void SyncLandscape(SliceSnapshot snapshot)
        {
            _garden = LocalIslandLandscape.Plan(snapshot, _islandDragons);
            if (_garden == null) DisposeLandscape();
        }

        void SetLandscapeVisible(bool enabled)
        {
            bool show = enabled && _garden != null && OwnsSurface && _world != null && _world.SceneVisible &&
                (_ctx.GameState.CanWrite || (_courier?.AwaitingReceipt == true && _ctx.Bus.LocalBusy)) &&
                CanShow(_shown) && _shown.ServerReady &&
                _panelView != PanelView.Build && _panelView != PanelView.Rest &&
                _planningGrid == null && !_world.GhostTop.HasValue;
            if (show)
            {
                if (_gardenMesh == null) _gardenMesh = IslandLandscapeMesh.Create(_world);
                _gardenMesh.Refresh(_garden);
            }
            if (_gardenMesh != null && _gardenMesh.gameObject.activeSelf != show)
                _gardenMesh.gameObject.SetActive(show);
        }

        void DisposeLandscape()
        {
            _garden = null;
            if (_gardenMesh == null) return;
            _gardenMesh.gameObject.SetActive(false);
            Object.Destroy(_gardenMesh.gameObject);
            _gardenMesh = null;
        }
    }
}
#endif
