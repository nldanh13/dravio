using System;
using Dravio.Core.Procedural;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Chuyển động trang trí của đảo: khói ống khói, hạt sáng quanh công trình đầy hàng, cánh hoa và lá bay.
    /// Chỉ là hàm của thời gian, không giữ trạng thái và không dùng số ngẫu nhiên của game.
    /// </summary>
    public static class IslandLife
    {
        public const int Smoke = 0, Glow = 1, Spark = 2, Petal = 3, PetalLight = 4, Leaf = 5, Tints = 6;
        public const int Puffs = 6, Motes = 5, Petals = 9, MaxHarvests = 10;
        public const int Capacity = Puffs + Motes * 2 * MaxHarvests + Petals;
        /// <summary>Cạnh (m) của ô vuông lặp quanh điểm nhìn mà cánh hoa bay trong đó.</summary>
        public const float PetalField = 34f;
        const float Tau = 2 * (float)Math.PI, PuffSeconds = 4.6f;

        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Frac(float v) => v - (float)Math.Floor(v);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Làn khói mảnh: mỗi cụm nở dần, trôi theo gió rồi tan; đầu và cuối vòng đều trong suốt.</summary>
        public static void AddSmoke(VfxBuffer into, V3 chimney, float time, float strength, V3 right, V3 up)
        {
            for (int i = 0; i < Puffs; i++)
            {
                float k = Frac(time / PuffSeconds + i / (float)Puffs);
                float sway = .10f * Sin(k * 5f + i * 1.7f) * k;
                var at = chimney + new V3(.55f * k * k + sway, 1.75f * k, -.20f * k * k);
                float size = .11f + .27f * k;
                float alpha = .52f * strength * Clamp01(k / .12f) * (1 - k) * (1 - .35f * k);
                into.Add(at, right * size, up * size, alpha, 0, Smoke);
            }
        }

        /// <summary>
        /// Vòng hạt sáng quanh nóc công trình đang đầy hàng. Khi giảm chuyển động, <paramref name="time"/> đứng yên
        /// nên hạt vẫn hiện để báo "đầy" mà không xoay.
        /// </summary>
        public static void AddHarvest(VfxBuffer into, V3 center, float radius, float top, float time, V3 right, V3 up)
        {
            for (int i = 0; i < Motes; i++)
            {
                float a = Tau * (i / (float)Motes + time / 9f);
                float beat = .5f + .5f * Sin(time * 2.1f + i * 2.4f);
                var at = center + new V3(radius * Cos(a), top * .82f + .22f * Sin(time * 1.1f + i * 1.9f), radius * Sin(a));
                float glow = .25f + .06f * beat, core = .075f + .025f * beat;
                into.Add(at, right * glow, up * glow, .40f + .18f * beat, 0, Glow);
                into.Add(at, right * core, up * core, 1, .55f, Spark);
            }
        }

        /// <summary>
        /// Vài cánh hoa, lá bay ngang tầm mắt. Vị trí neo theo mặt đảo (kéo camera thì cánh hoa không trôi theo),
        /// mờ dần ở rìa ô lặp và ở mép đảo để không hiện hay mất đột ngột.
        /// </summary>
        public static void AddPetals(VfxBuffer into, V3 focus, float island, float time, float strength, V3 right, V3 up)
        {
            for (int i = 0; i < Petals; i++)
            {
                float s = Frac(i * .618034f + .13f), q = Frac(i * .754878f + .41f), speed = .75f + .45f * s;
                float u = Frac((s * PetalField + time * speed - focus.X) / PetalField + .5f) - .5f;
                float v = Frac((q * PetalField - time * speed * .42f - focus.Z) / PetalField + .5f) - .5f;
                float x = focus.X + u * PetalField, z = focus.Z + v * PetalField;
                float rim = .5f - Math.Max(Math.Abs(u), Math.Abs(v));
                float shore = Math.Min(Math.Min(x, island - x), Math.Min(z, island - z));
                float alpha = .85f * strength * Clamp01(rim / .08f) * Clamp01(shore / 3f);
                float t = time * (1.1f + .5f * q) + i * 2.1f;
                var at = new V3(x + .35f * Sin(t), 1.7f + 1.4f * q + .30f * Sin(t * .7f), z);
                float spin = t * .8f, c = Cos(spin), n = Sin(spin);
                float flip = .30f + .70f * Math.Abs(Sin(t * 1.3f)); // lật mặt khi rơi
                into.Add(at, (right * c + up * n) * .135f, (up * c - right * n) * (.075f * flip), alpha, alpha * .9f,
                    i % 3 == 0 ? Leaf : i % 3 == 1 ? Petal : PetalLight);
            }
        }
    }
}
