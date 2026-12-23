using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dravio.UI.World
{
    /// <summary>Static procedural building bodies and their soft contacts are
    /// batched into one shared island batch per material. Keep original transforms/colliders and
    /// cached palette meshes, exclude moving/animated/imported bodies. Only
    /// rebuild when source mesh, transform or membership really changes.</summary>
    internal sealed class IslandBuildingBatch : IDisposable
    {
        const int Side = 1;
        const float Cell = 64f;
        readonly Transform _root;
        readonly Bucket[] _solid = new Bucket[Side * Side];
        readonly Bucket[] _contact = new Bucket[Side * Side];

        sealed class Bucket : IDisposable
        {
            readonly Transform _root;
            readonly Mesh _mesh;
            readonly MeshRenderer _renderer;
            readonly List<MeshRenderer> _old = new List<MeshRenderer>(), _next = new List<MeshRenderer>();
            readonly List<CombineInstance> _previous = new List<CombineInstance>(), _pending = new List<CombineInstance>();

            public Bucket(Transform parent, string name, Material material, bool shadow)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                _root = go.transform;
                _mesh = new Mesh { name = name + " mesh", indexFormat = IndexFormat.UInt32 };
                _renderer = OrganicIslandMesh.Attach(go, _mesh, material);
                IslandAtmosphere.Caster(_renderer, shadow);
                _renderer.enabled = false;
            }

            public void Begin() { _next.Clear(); _pending.Clear(); }

            public void Add(MeshRenderer source)
            {
                if (source == null || !source.gameObject.activeInHierarchy ||
                    source.sharedMaterial != _renderer.sharedMaterial) return;
                var mesh = source.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null || mesh.subMeshCount != 1 || !mesh.isReadable) return;
                _next.Add(source);
                _pending.Add(new CombineInstance { mesh = mesh, subMeshIndex = 0,
                    transform = _root.worldToLocalMatrix * source.transform.localToWorldMatrix });
            }

            public void Commit()
            {
                bool same = _old.Count == _next.Count;
                for (int i = 0; same && i < _old.Count; i++)
                    same = _old[i] == _next[i] && _previous[i].mesh == _pending[i].mesh &&
                        _previous[i].transform.Equals(_pending[i].transform);
                if (same) return;

                foreach (var source in _old) if (source != null) source.enabled = true;
                _renderer.enabled = false;
                _mesh.Clear();
                if (_pending.Count > 0)
                {
                    // Sources already have one submesh + the same material;
                    // preserve vertex colors, normals, UVs and the y-gradient.
                    _mesh.CombineMeshes(_pending.ToArray(), true, true, false);
                    _mesh.RecalculateBounds();
                    foreach (var source in _next) source.enabled = false;
                    _renderer.enabled = true;
                }
                _old.Clear(); _old.AddRange(_next);
                _previous.Clear(); _previous.AddRange(_pending);
            }

            public void SuppressSources()
            {
                foreach (var source in _old) if (source != null) source.enabled = false;
            }

            public void Dispose()
            {
                foreach (var source in _old) if (source != null) source.enabled = true;
                if (_renderer != null) _renderer.enabled = false;
                if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
                if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            }
        }

        public IslandBuildingBatch(Transform root) { _root = root; }

        public void Refresh(Dictionary<string, WorldBuilding>.ValueCollection buildings)
        {
            foreach (var b in _solid) b?.Begin();
            foreach (var b in _contact) b?.Begin();
            foreach (var building in buildings)
            {
                if (building == null || !building.isActiveAndEnabled) continue;
                var p = building.Center;
                int i = Mathf.Clamp(Mathf.FloorToInt(p.x / Cell), 0, Side - 1) +
                    Side * Mathf.Clamp(Mathf.FloorToInt(p.z / Cell), 0, Side - 1);
                var model = building.StaticBatchModel;
                if (model != null && MeshKit.IslandPalette != null && model.sharedMaterial == MeshKit.IslandPalette)
                {
                    if (_solid[i] == null) _solid[i] = new Bucket(_root, "BuildingBatch_" + i, MeshKit.IslandPalette, true);
                    _solid[i].Add(model);
                }
                var contact = building.StaticContact;
                if (contact != null)
                {
                    if (_contact[i] == null) _contact[i] = new Bucket(_root, "BuildingContactBatch_" + i, WorldKit.ContactShadowMaterial(), false);
                    _contact[i].Add(contact);
                }
            }
            foreach (var b in _solid) b?.Commit();
            foreach (var b in _contact) b?.Commit();
            // A relocated building may move from a late bucket to an early
            // one. Finish all releases before suppressing the final membership.
            foreach (var b in _solid) b?.SuppressSources();
            foreach (var b in _contact) b?.SuppressSources();
        }

        public void Dispose()
        {
            foreach (var b in _solid) b?.Dispose();
            foreach (var b in _contact) b?.Dispose();
        }
    }

    // Moving quads share the original texture, tint and height. Keep the source
    // transforms so turning, scaling and visibility still follow the actor.
    internal sealed class DragonContactBatch : IDisposable
    {
        readonly Mesh _mesh = new Mesh { name = "Dragon contacts" };
        readonly MeshRenderer _renderer;
        readonly Transform _root;
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _indices = new List<int>();

        public DragonContactBatch(Transform parent)
        {
            var go = new GameObject("DragonContactBatch");
            _root = go.transform;
            _root.SetParent(parent, false);
            _mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = WorldKit.ContactShadowMaterial();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        public void Refresh(Dictionary<string, WorldDragon>.ValueCollection actors, bool overview)
        {
            if (overview || actors.Count == 0) { _renderer.enabled = false; return; }
            var inverse = _root.worldToLocalMatrix;
            _vertices.Clear();
            foreach (var actor in actors)
            {
                var contact = actor.Contact;
                if (!contact.gameObject.activeInHierarchy) continue;
                var m = inverse * contact.localToWorldMatrix;
                _vertices.Add(m.MultiplyPoint3x4(new Vector3(-.5f, -.5f, 0)));
                _vertices.Add(m.MultiplyPoint3x4(new Vector3(-.5f,  .5f, 0)));
                _vertices.Add(m.MultiplyPoint3x4(new Vector3( .5f,  .5f, 0)));
                _vertices.Add(m.MultiplyPoint3x4(new Vector3( .5f, -.5f, 0)));
            }
            _renderer.enabled = _vertices.Count != 0;
            if (_vertices.Count == 0) return;
            bool resize = _uv.Count != _vertices.Count;
            if (resize)
            {
                _mesh.Clear();
                _uv.Clear();
                _indices.Clear();
                for (int i = 0; i < _vertices.Count; i += 4)
                {
                    _uv.Add(Vector2.zero); _uv.Add(Vector2.up);
                    _uv.Add(Vector2.one); _uv.Add(Vector2.right);
                    _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
                    _indices.Add(i); _indices.Add(i + 2); _indices.Add(i + 3);
                }
            }
            _mesh.SetVertices(_vertices);
            if (resize)
            {
                _mesh.SetUVs(0, _uv);
                _mesh.SetTriangles(_indices, 0, false);
            }
            _mesh.RecalculateBounds();
        }

        public void Dispose()
        {
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}
