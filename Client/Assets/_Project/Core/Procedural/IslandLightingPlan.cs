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
