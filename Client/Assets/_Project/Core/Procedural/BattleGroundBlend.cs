using System;

namespace Dravio.Core.Procedural
{
    /// <summary>Rounded sand-to-meadow verge. Units are replay visual metres;
    /// independent of topology or a triangle's color key. No gameplay bounds.</summary>
    public static class BattleGroundBlend
    {
        public static float Edge(float x, float z, float front, float back)
        {
            float dx = Math.Max(0, Math.Abs(x) - 5.65f);
            float dz = Math.Max(0, Math.Max(z - (back + 1.1f), front - 1.1f - z));
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            float t = Math.Max(0, Math.Min(1, (distance - .05f) / 1.65f));
            return t * t * (3 - 2 * t);
        }

        public static float Wash(float x, float z) => .03f + .06f * (.5f +
            .5f * (float)(Math.Sin(x * 1.13f + z * .7f) * Math.Cos(z * .79f - x * .39f)));
    }
}
