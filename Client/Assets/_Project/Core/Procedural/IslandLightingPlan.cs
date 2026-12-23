using System;
using System.Collections.Generic;

namespace Dravio.Core.Procedural
{
    public enum IslandShadowTier { Blob, Hard, Soft }
    public readonly struct IslandShadowPlan
    {
        public readonly IslandShadowTier Tier;
        public readonly int Resolution, Cascades;
        public readonly float Distance;
        public IslandShadowPlan(IslandShadowTier tier, int resolution, int cascades, float distance)
        { Tier = tier; Resolution = resolution; Cascades = cascades; Distance = distance; }
    }

    /// <summary>Visual-only settings, aligned with the three art budget tiers.
    /// Not a device classifier, gameplay config or measured performance result.</summary>
    public static class IslandLightingPlan
    {
        public static IslandShadowPlan Shadows(string quality)
        {
            switch (quality)
            {
                case "Medium": return new IslandShadowPlan(IslandShadowTier.Hard, 1024, 1, 105f);
                case "High": case "Very High": case "Ultra":
                    return new IslandShadowPlan(IslandShadowTier.Soft, 2048, 2, 145f);
                default: return new IslandShadowPlan(IslandShadowTier.Blob, 0, 1, 0);
            }
        }
        public static float FogStart(float cameraDistance) => Math.Max(140f, cameraDistance + 60f);
        public static float FogEnd(float cameraDistance) => Math.Max(360f, FogStart(cameraDistance) + 220f);
        public static float RealtimeWeight(IslandShadowPlan plan, float cameraDistance)
        {
            if (plan.Tier == IslandShadowTier.Blob) return 0;
            float t = Math.Max(0f, Math.Min(1f, (plan.Distance - cameraDistance - 5f) / 30f));
            return t * t * (3f - 2f * t);
        }
    }

    public enum GroundDetailKind { Grass, Flower, Pebble }
    public readonly struct GroundDetail
    {
        public readonly GroundDetailKind Kind;
        public readonly float X, Z, Scale, Yaw;
        public GroundDetail(GroundDetailKind kind, float x, float z, float scale, float yaw)
        { Kind = kind; X = x; Z = z; Scale = scale; Yaw = yaw; }
    }
    public readonly struct VisualClearance
    {
        public readonly float X, Z, Half;
        public VisualClearance(float x, float z, float half) { X = x; Z = z; Half = half; }
        public bool Covers(GroundDetail d) => Math.Abs(d.X - X) <= Half + .35f && Math.Abs(d.Z - Z) <= Half + .35f;
    }
    /// <summary>A decorative footpath between actual rendered buildings; no grid or collision semantics.</summary>
    public readonly struct VisualPath
    {
        public readonly float X1, Z1, X2, Z2;
        public const float HalfWidth = .42f;
        public VisualPath(float x1, float z1, float x2, float z2)
        { X1 = x1; Z1 = z1; X2 = x2; Z2 = z2; }

        public bool Covers(GroundDetail detail)
        {
            float x = X2 - X1, z = Z2 - Z1;
            float t = Math.Max(0, Math.Min(1, ((detail.X - X1) * x + (detail.Z - Z1) * z) / (x*x + z*z)));
            float dx = detail.X - X1 - t*x, dz = detail.Z - Z1 - t*z;
            float radius = HalfWidth + .22f;
            return dx*dx + dz*dz <= radius*radius;
        }
    }

    public static class VisualPathLayout
    {
        public const int Limit = 12;
        public static VisualPath[] Create(IReadOnlyList<VisualClearance> footprints)
        {
            var ordered = new List<VisualClearance>(footprints.Count);
            foreach (var b in footprints) ordered.Add(b);
            ordered.Sort((a,b) => {
                int c = a.X.CompareTo(b.X);
                if (c == 0) c = a.Z.CompareTo(b.Z);
                return c != 0 ? c : a.Half.CompareTo(b.Half);
            });
            var possible = new List<(int A, int B, float Cost, VisualPath Path)>();
            for (int i = 0; i < ordered.Count; i++)
            for (int j = i + 1; j < ordered.Count; j++)
            {
                var a = ordered[i]; var b = ordered[j];
                float dx = b.X-a.X, dz = b.Z-a.Z;
                float major = Math.Max(Math.Abs(dx), Math.Abs(dz));
                if (major <= a.Half+b.Half+1.1f || major > 18f) continue;
                // Trim to the expanded footprint boundaries, including trail width.
                float t0 = (a.Half + VisualPath.HalfWidth + .05f) / major;
                float t1 = 1 - (b.Half + VisualPath.HalfWidth + .05f) / major;
                if (t1 <= t0) continue;
                var p = new VisualPath(a.X+dx*t0, a.Z+dz*t0, a.X+dx*t1, a.Z+dz*t1);
                bool blocked = false;
                for (int k = 0; k < ordered.Count; k++)
                    if (k != i && k != j && Intersects(p, ordered[k])) { blocked = true; break; }
                if (!blocked) possible.Add((i, j, dx*dx+dz*dz, p));
            }
            possible.Sort((a,b) => {
                int c = a.Cost.CompareTo(b.Cost);
                if (c == 0) c = a.A.CompareTo(b.A);
                return c != 0 ? c : a.B.CompareTo(b.B);
            });
            var parent = new int[ordered.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Root(int i) { while (parent[i] != i) i = parent[i]; return i; }
            var result = new List<VisualPath>(Limit);
            foreach (var edge in possible)
            {
                int a = Root(edge.A), b = Root(edge.B);
                if (a == b) continue;
                parent[a] = b;
                result.Add(edge.Path);
                if (result.Count == Limit) break;
            }
            return result.ToArray();
        }

        // Segment / expanded axis-aligned box, conservatively accounting for trail width.
        static bool Intersects(VisualPath p, VisualClearance b)
        {
            float half = b.Half + VisualPath.HalfWidth + .05f, lo = 0, hi = 1;
            return Clip(p.X1, p.X2-p.X1, b.X-half, b.X+half, ref lo, ref hi) &&
                   Clip(p.Z1, p.Z2-p.Z1, b.Z-half, b.Z+half, ref lo, ref hi);
        }
        static bool Clip(float start, float delta, float min, float max, ref float lo, ref float hi)
        {
            if (Math.Abs(delta) < .0001f) return start >= min && start <= max;
            float a = (min-start)/delta, b = (max-start)/delta;
            lo = Math.Max(lo, Math.Min(a,b));
            hi = Math.Min(hi, Math.Max(a,b));
            return lo <= hi;
        }
    }
    /// <summary>One low, rounded stepping stone, decorative only. Radii in island metres.</summary>
    public readonly struct VisualStone
    {
        public readonly float X, Z, Along, Across, Yaw, Height;
        public readonly int Tone;
        public VisualStone(float x, float z, float along, float across, float yaw, float height, int tone)
        { X = x; Z = z; Along = along; Across = across; Yaw = yaw; Height = height; Tone = tone; }
        public float Radius => Math.Max(Along, Across);
    }

    /// <summary>Scatter warm, bevelled ovals within the existing clearance
    /// corridor. Stable under input reordering; no Unity RNG, collider or
    /// gameplay route changes. Keep the whole path in one decorative mesh.</summary>
    public static class VisualStoneLayout
    {
        public const int MaxPerPath = 32, Sides = 12;
        public const int TriangleLimit = VisualPathLayout.Limit * MaxPerPath * Sides * 3;
        const float Spacing = .70f, LateralLimit = .075f;

        public static VisualStone[] Create(IReadOnlyList<VisualPath> paths)
        {
            var result = new List<VisualStone>();
            for (int p = 0; p < paths.Count && p < VisualPathLayout.Limit; p++)
            {
                var path = paths[p];
                float dx = path.X2 - path.X1, dz = path.Z2 - path.Z1;
                float length = (float)Math.Sqrt(dx * dx + dz * dz);
                if (length < .01f) continue;
                float ux = dx / length, uz = dz / length;
                // The seed follows the route rather than its array index, so
                // nearby construction does not reshuffle unaffected stones.
                int seed = unchecked((int)(path.X1 * 1009) * 397 ^ (int)(path.Z1 * 1009) * 31 ^
                    (int)(path.X2 * 1013) * 17 ^ (int)(path.Z2 * 1013));
                var rng = new Random(seed);
                int intervals = length < Spacing ? 0 : Math.Min(MaxPerPath - 1,
                    Math.Max(1, (int)Math.Ceiling(length / .78f)));
                float step = intervals == 0 ? Spacing : length / intervals;
                float bow = (float)(rng.NextDouble() * 2 - 1) * .05f;
                for (int i = 0; i <= intervals; i++)
                {
                    float t = intervals == 0 ? .5f : (float)i / intervals;
                    float lateral = bow * (float)Math.Sin(Math.PI * t) +
                        (float)(rng.NextDouble() * 2 - 1) * .025f;
                    float radiusCap = Math.Min(VisualPath.HalfWidth - LateralLimit, step * .44f);
                    float along = Math.Min(radiusCap, .28f + .055f * (float)rng.NextDouble());
                    float across = Math.Min(radiusCap, .22f + .075f * (float)rng.NextDouble());
                    float yaw = (float)Math.Atan2(-uz, ux) * (180f / (float)Math.PI) +
                        (float)(rng.NextDouble() * 2 - 1) * 22f;
                    var stone = new VisualStone(path.X1 + dx*t - uz*lateral, path.Z1 + dz*t + ux*lateral,
                        along, across, yaw, .033f + .021f * (float)rng.NextDouble(), rng.Next(3));
                    // Two branches at a V can converge near the same model.
                    // Keep the first whole stone instead of intersecting ovals
                    // or doubled faces. The cap also bounds the dense case.
                    bool crowded = false;
                    foreach (var other in result)
                    {
                        float x = stone.X - other.X, z = stone.Z - other.Z;
                        float safe = stone.Radius + other.Radius + .018f;
                        if (x*x + z*z < safe*safe) { crowded = true; break; }
                    }
                    if (!crowded) result.Add(stone);
                }
            }
            return result.ToArray();
        }

        /// <summary>Shallow, upward-facing bevel and rounded top; no cylinders,
        /// boxes, extra objects or heavy shadows for individual stones.</summary>
        public static void AppendMesh(ProcMesh mesh, IReadOnlyList<VisualStone> stones)
        {
            foreach (var stone in stones)
            {
                mesh.Offset = new V3(stone.X, 0, stone.Z);
                mesh.YawDeg = stone.Yaw;
                var top = new V3(0, stone.Height, 0);
                const float baseY = .012f;
                V3 Ring(int i, float scale, float y)
                {
                    double angle = i * Math.PI * 2 / Sides;
                    // Slightly irregular outline, always inside the radius.
                    float shape = .965f + .035f * (float)Math.Cos(angle * 3 + stone.Tone * 1.7);
                    return new V3((float)Math.Cos(angle) * stone.Along * scale * shape, y,
                        (float)Math.Sin(angle) * stone.Across * scale * shape);
                }
                string color = stone.Tone == 0 ? "stoneWarm" : stone.Tone == 1 ? "stoneSand" : "stonePale";
                var inside = new V3(0, baseY, 0);
                for (int i = 0; i < Sides; i++)
                {
                    var a = Ring(i, .81f, stone.Height);
                    var b = Ring(i + 1, .81f, stone.Height);
                    mesh.Tri(color, top, b, a);
                    mesh.QuadOut("stoneEdge", Ring(i, 1, baseY), Ring(i + 1, 1, baseY), b, a, inside);
                }
            }
            mesh.Offset = V3.Zero;
            mesh.YawDeg = 0;
        }
    }

    public static class GroundDetailLayout
    {
        public const int GrassCount = 144, FlowerCount = 40, PebbleCount = 28;
        public const int Total = GrassCount + FlowerCount + PebbleCount;
        public static GroundDetail[] Create(int size, int span, int seed)
        {
            if (size < 4 || span < 4 || span > size) throw new ArgumentOutOfRangeException(nameof(span));
            var result = new GroundDetail[Total];
            var rng = new Random(seed);
            // One candidate in each shuffled 15x15 stratum: sparse, repeatable,
            // independent of gameplay occupancy and Unity's random generator.
            const int n = 15;
            var indices = new int[n * n];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            for (int i = indices.Length - 1; i > 0; i--)
            { int j = rng.Next(i + 1); int k = indices[i]; indices[i] = indices[j]; indices[j] = k; }
            float lo = (size - span) / 2f + .7f, step = (span - 1.4f) / n;
            for (int i = 0; i < result.Length; i++)
            {
                int cell = indices[i];
                var kind = i < GrassCount ? GroundDetailKind.Grass : i < GrassCount + FlowerCount ? GroundDetailKind.Flower : GroundDetailKind.Pebble;
                float x = lo + (cell % n + .17f + .66f * (float)rng.NextDouble()) * step;
                float z = lo + (cell / n + .17f + .66f * (float)rng.NextDouble()) * step;
                result[i] = new GroundDetail(kind, x, z, .8f + .35f * (float)rng.NextDouble(), (float)rng.NextDouble() * 360f);
            }
            return result;
        }
        public static bool Visible(GroundDetail detail, IReadOnlyList<VisualClearance> bounds)
        {
            for (int i = 0; i < bounds.Count; i++) if (bounds[i].Covers(detail)) return false;
            return true;
        }
    }
}
