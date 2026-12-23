using System;
using Dravio.Core.Media;
using Dravio.Core.Procedural;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dravio.UI.World
{
    /// <summary>
    /// Vẽ một <see cref="VfxBuffer"/> bằng đúng một mesh và một draw call. Mỗi chấm là hình lục giác mềm có màu theo đỉnh;
    /// mảng đỉnh cấp một lần rồi dùng lại, không ParticleSystem, không collider và không bản sao vật liệu.
    /// </summary>
    internal sealed class SoftParticles : IDisposable
    {
        const int Sides = 6, Vertices = Sides + 1, Indices = Sides * 3;
        static readonly float[] CosOf = new float[Sides], SinOf = new float[Sides];
        readonly Vector3[] _points;
        readonly Color32[] _colors;
        readonly int[] _indices;
        readonly Mesh _mesh;
        readonly MeshRenderer _renderer;
        int _shown;

        static SoftParticles()
        {
            for (int i = 0; i < Sides; i++)
            {
                CosOf[i] = Mathf.Cos(i * 2 * Mathf.PI / Sides);
                SinOf[i] = Mathf.Sin(i * 2 * Mathf.PI / Sides);
            }
        }

        public SoftParticles(GameObject node, int capacity, Material shared)
        {
            _points = new Vector3[capacity * Vertices];
            _colors = new Color32[capacity * Vertices];
            _indices = new int[capacity * Indices];
            for (int i = 0; i < capacity; i++)
            for (int j = 0; j < Sides; j++)
            {
                int k = i * Indices + j * 3, v = i * Vertices;
                _indices[k] = v;
                _indices[k + 1] = v + 1 + (j + 1) % Sides;
                _indices[k + 2] = v + 1 + j;
            }
            _mesh = new Mesh { name = "Soft particles (owned)" };
            _mesh.MarkDynamic();
            _renderer = OrganicIslandMesh.Attach(node, _mesh, shared);
            _renderer.enabled = false;
        }

        public void Draw(VfxBuffer buffer, Color[] palette, Bounds bounds)
        {
            int count = Mathf.Min(buffer.Count, _points.Length / Vertices);
            _renderer.enabled = count > 0;
            if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                ref readonly var dot = ref buffer.Dots[i];
                int v = i * Vertices;
                var at = V(dot.At);
                var right = V(dot.Right);
                var up = V(dot.Up);
                Color tint = palette[dot.Tint];
                tint.a = dot.Core;
                _points[v] = at;
                _colors[v] = tint;
                tint.a = dot.Edge;
                Color32 edge = tint;
                for (int j = 0; j < Sides; j++)
                {
                    _points[++v] = at + right * CosOf[j] + up * SinOf[j];
                    _colors[v] = edge;
                }
            }
            _mesh.vertices = _points;
            _mesh.colors32 = _colors;
            if (count != _shown)
            {
                _shown = count;
                _mesh.SetTriangles(_indices, 0, count * Indices, 0, false);
            }
            _mesh.bounds = bounds;
        }

        public void Hide() => _renderer.enabled = false;

        static Vector3 V(V3 p) => new Vector3(p.X, p.Y, p.Z);

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
        }
    }
}
