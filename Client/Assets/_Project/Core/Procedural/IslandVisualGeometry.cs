using System;

namespace Dravio.Core.Procedural
{
    /// <summary>Presentation-only, deterministic geometry in the existing 1m-per-cell coordinates.
    /// Never used to authorize a placement or to derive unlocked cells from a server snapshot.</summary>
    public sealed class IslandVisualGeometry
    {
        public const int Segments = 128, GroundDivisions = 32;
        public const float WaterY = -1.10f, DeepWaterY = WaterY - .035f, FoamY = WaterY + .025f;
        public readonly int Size, Seed;
        public readonly V3[] Boundary, Grass, Cliff, Shore, Shallows;
        public IslandVisualGeometry(int size, int seed)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size; Seed = seed;
            Boundary = new V3[Segments]; Grass = new V3[Segments]; Cliff = new V3[Segments];
            Shore = new V3[Segments]; Shallows = new V3[Segments];
            float half = size / 2f;
            for (int i = 0; i < Segments; i++)
            {
                int side = i / GroundDivisions;
                float t = (i % GroundDivisions) * (size / (float)GroundDivisions);
                var p = side == 0 ? new V3(0, 0, t) : side == 1 ? new V3(t, 0, size)
                    : side == 2 ? new V3(size, 0, size - t) : new V3(size - t, 0, 0);
                Boundary[i] = p;
                var dir = (p - new V3(half, 0, half)).Normalized;
                // More apron along the sides than the corners rounds the silhouette
                // without ever cutting into the square logical map.
                float sideBulge = 3.8f * (1f - (Math.Min(Math.Abs(dir.X), Math.Abs(dir.Z)) * 1.414214f));
                float n = Noise(dir.X * 3.2f + 8.1f, dir.Z * 3.2f + 6.7f, seed);
                float detail = Noise(dir.X * 11f + 13.5f, dir.Z * 11f + 4.3f, seed + 1);
                float apron = 1.6f + sideBulge + 1.8f * (n + 1f) + 0.65f * detail;
                Grass[i] = Offset(p, dir, apron, 0);
                Cliff[i] = Offset(p, dir, apron + 1.1f + 0.65f * (detail + 1f), -.78f - .14f * (n + 1f));
                Shore[i] = Offset(p, dir, apron + 3.0f + 0.75f * (detail + 1f), WaterY - .005f);
                Shallows[i] = Offset(p, dir, apron + 10f + 0.75f * (detail + 1f), WaterY);
            }
        }
        static V3 Offset(V3 p, V3 dir, float distance, float y) =>
            new V3(p.X + dir.X * distance, y, p.Z + dir.Z * distance);
        public V3 Offshore(int i, float distance, float height)
        {
            var p = Shore[i % Segments];
            var dir = new V3(p.X - Size / 2f, 0, p.Z - Size / 2f).Normalized;
            return Offset(p, dir, distance, height);
        }

        // Seeded gradient (Perlin-style) noise, no Unity random state or time.
        static uint Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }
        static float Gradient(int x, int z, int seed, float dx, float dz)
        {
            switch (Hash(x, z, seed) & 7u)
            {
                case 0: return dx; case 1: return -dx;
                case 2: return dz; case 3: return -dz;
                case 4: return (dx + dz) * 0.707107f;
                case 5: return (dx - dz) * 0.707107f;
                case 6: return (-dx + dz) * 0.707107f;
                default: return (-dx - dz) * 0.707107f;
            }
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static float Clamp01(float t) => Math.Max(0f, Math.Min(1f, t));
        public static float Noise(float x, float z, int seed)
        {
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            float dx = x - ix, dz = z - iz;
            return Lerp(Lerp(Gradient(ix, iz, seed, dx, dz), Gradient(ix + 1, iz, seed, dx - 1, dz), Fade(dx)),
                Lerp(Gradient(ix, iz + 1, seed, dx, dz - 1), Gradient(ix + 1, iz + 1, seed, dx - 1, dz - 1), Fade(dx)), Fade(dz));
        }
        public static float SignedEdge(float x, float z, int size, int open) =>
            Math.Max(Math.Abs(x - size / 2f), Math.Abs(z - size / 2f)) - open / 2f;
        public static float MeadowWeight(float x, float z, int size, int open, int seed)
        {
            // Unknown authoritative unlock extent: one neutral color, no implied ownership.
            if (open <= 0) return 0.55f;
            float edge = SignedEdge(x, z, size, open) + Noise(x * .25f, z * .25f, seed) * 3f;
            float t = Clamp01((edge + 3f) / 6f);
            return 1f - t * t * (3f - 2f * t);
        }
        public static float GridRadius(int footprint) => Math.Max(6f, Math.Min(10f, footprint + 4f));
    }
}
