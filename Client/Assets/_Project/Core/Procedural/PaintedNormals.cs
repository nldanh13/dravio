using System;
using System.Collections.Generic;

namespace Dravio.Core.Procedural
{
    /// <summary>Shade the existing triangle soup as rounded surfaces without
    /// adding vertices, welding material boundaries, or changing colliders.
    /// Coincident corners share normals only across a <=60 degree crease;
    /// roof and box edges remain readable. Runs once when a mesh is built.</summary>
    public static class PaintedNormals
    {
        static (int, int, int) Key(V3 p) => ((int)Math.Round(p.X * 10000),
            (int)Math.Round(p.Y * 10000), (int)Math.Round(p.Z * 10000));

        public static V3[] Calculate(IReadOnlyList<V3> vertices)
        {
            if (vertices == null || vertices.Count % 3 != 0) throw new ArgumentException("Triangle vertices required.");
            int count = vertices.Count;
            var faces = new V3[count];
            var next = new int[count];
            var heads = new Dictionary<(int, int, int), int>();
            var result = new V3[count];
            for (int i = 0; i < count; i += 3)
            {
                var n = V3.Cross(vertices[i + 1] - vertices[i], vertices[i + 2] - vertices[i]).Normalized;
                for (int j = i; j < i + 3; j++)
                {
                    faces[j] = n;
                    var key = Key(vertices[j]);
                    next[j] = heads.TryGetValue(key, out int head) ? head : -1;
                    heads[key] = j;
                }
            }
            for (int i = 0; i < count; i++)
            {
                var sum = V3.Zero;
                for (int j = heads[Key(vertices[i])]; j >= 0; j = next[j])
                    if (V3.Dot(faces[i], faces[j]) >= .5f) sum += faces[j];
                result[i] = sum.Normalized;
            }
            return result;
        }
    }
}
