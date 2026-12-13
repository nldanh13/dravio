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
