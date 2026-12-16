#if UNITY_EDITOR
using System;
using Dravio.Core.Network;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dravio.App
{
    // One non-interactive overlay for the local EXP_001 board. Bake once per
    // displayed read, never once per pointer movement or per occupied cell.
    sealed class IslandPlanningGrid : IDisposable
    {
        readonly GameObject _plane;
        readonly Material _material;
        readonly Texture2D _texture;
        const int Cells = LocalBuildPlacement.GridSize;
        const int Pixels = 16;
        const int Origin = BuildingCatalog.IslandSize / 2;

        public IslandPlanningGrid(Transform root, SliceSnapshot snapshot)
        {
            var taken = new bool[Cells, Cells];
            foreach (var building in snapshot.Buildings)
            {
                if (building == null || !LocalBuildPlacement.TryFootprint(building.DefinitionId, out int size)) continue;
                for (int dx = 0; dx < size; dx++)
                for (int dz = 0; dz < size; dz++)
                {
                    int x = building.X + Cells / 2 + dx, z = building.Y + Cells / 2 + dz;
                    if (x >= 0 && x < Cells && z >= 0 && z < Cells) taken[x, z] = true;
                }
            }

            const int side = Cells * Pixels;
            var colors = new Color32[side * side];
            for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                bool border = x < 2 || z < 2 || x >= side - 2 || z >= side - 2;
                bool line = x % Pixels == 0 || z % Pixels == 0;
                bool occupied = taken[x / Pixels, z / Pixels];
                colors[z * side + x] = border ? new Color32(255, 223, 116, 255)
                    : occupied ? new Color32(126, 44, 25, (byte)(line || (x + z) % 8 < 2 ? 185 : 95))
                    : line ? new Color32(17, 55, 46, 127) : new Color32(33, 71, 42, 15);
            }
            _texture = new Texture2D(side, side, TextureFormat.RGBA32, true)
            {
                name = "LocalBoard", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            _texture.SetPixels32(colors);
            _texture.Apply(true, true);
            _plane = WorldKit.Flat("LocalPlanningGrid", root, new Vector3(Origin, .022f, Origin), Cells, Color.white, _texture);
            _material = _plane.GetComponent<Renderer>().sharedMaterial;
            // Unity's Quad looks down -Z. A +90 degree pitch maps +V to +Z.
            _material.renderQueue = 2990;
        }

        public void Dispose()
        {
            if (_plane != null) { _plane.SetActive(false); Object.Destroy(_plane); }
            if (_material != null) Object.Destroy(_material);
            if (_texture != null) Object.Destroy(_texture);
        }
    }
}
#endif
