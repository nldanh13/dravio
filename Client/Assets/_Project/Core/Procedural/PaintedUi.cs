using System;

namespace Dravio.Core.Procedural
{
    /// <summary>
    /// Chất liệu vẽ bằng code cho khung cửa sổ và bản đồ PvE: vân giấy, vân gỗ, bản đồ đảo. Không dùng ảnh ngoài.
    /// Trả về RGBA32, hàng dưới lên trên (đúng thứ tự Texture2D). Cùng đầu vào luôn ra cùng ảnh, không dùng Random.
    /// </summary>
    public static class PaintedUi
    {
        public const int PaperSize = 128, WoodWidth = 128, WoodHeight = 64, MapWidth = 384, MapHeight = 288;

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static int Wrap(int v, int period) => period <= 0 ? v : (v % period + period) % period;
        static float Smooth(float t) => t * t * (3 - 2 * t);
        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Step(float from, float to, float v) => Smooth(Clamp01((v - from) / (to - from)));

        /// <summary>Nhiễu mượt 0–1; <paramref name="px"/>, <paramref name="py"/> là chu kỳ lặp (0 = không lặp).</summary>
        static float Noise(float x, float y, int px, int py, int seed)
        {
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = Smooth(x - ix), fy = Smooth(y - iy);
            int x0 = Wrap(ix, px), x1 = Wrap(ix + 1, px), y0 = Wrap(iy, py), y1 = Wrap(iy + 1, py);
            float a = Hash(x0, y0, seed) + (Hash(x1, y0, seed) - Hash(x0, y0, seed)) * fx;
            float b = Hash(x0, y1, seed) + (Hash(x1, y1, seed) - Hash(x0, y1, seed)) * fx;
            return a + (b - a) * fy;
        }

        static byte ToByte(float v) => (byte)(Clamp01(v) * 255 + 0.5f);

        /// <summary>Vân giấy lặp được: màu nâu, độ đậm nằm ở kênh alpha để đặt trên mọi nền kem.</summary>
        public static byte[] Paper()
        {
            var px = new byte[PaperSize * PaperSize * 4];
            for (int y = 0; y < PaperSize; y++)
            for (int x = 0; x < PaperSize; x++)
            {
                float cloud = Noise(x / 32f, y / 32f, 4, 4, 3);
                float fibre = Noise(x / 16f, y / 2f, 8, 64, 7);
                float speck = Hash(x, y, 11);
                float a = 0.05f * cloud + 0.05f * Step(0.55f, 0.95f, fibre) + (speck > 0.985f ? 0.09f : 0.02f * speck);
                Put(px, (y * PaperSize + x) * 4, 0.45f, 0.29f, 0.13f, a);
            }
            return px;
        }

        /// <summary>Vân gỗ chạy ngang, lặp được: nâu đậm trong suốt, đặt trên màu gỗ của skin.</summary>
        public static byte[] Wood()
        {
            var px = new byte[WoodWidth * WoodHeight * 4];
            for (int y = 0; y < WoodHeight; y++)
            for (int x = 0; x < WoodWidth; x++)
            {
                float bend = 5f * Noise(x / 32f, y / 16f, 4, 4, 21);
                float line = Noise(x / 64f, (y + bend) / 4f, 2, 16, 23);
                float fine = Noise(x / 32f, y, 4, 64, 29);
                Put(px, (y * WoodWidth + x) * 4, 0.36f, 0.20f, 0.07f, 0.17f * Step(0.5f, 0.85f, line) + 0.08f * fine);
            }
            return px;
        }

        static void Put(byte[] px, int at, float r, float g, float b, float a)
        {
            px[at] = ToByte(r);
            px[at + 1] = ToByte(g);
            px[at + 2] = ToByte(b);
            px[at + 3] = ToByte(a);
        }

        public const int EggWidth = 160, EggHeight = 200, RaysSize = 256;

        /// <summary>Khoảng cách gần đúng tới mép trứng (dp ảnh, dương ở trong). Đầu nhọn quay lên.</summary>
        static float EggInside(int x, int y, out float u, out float v)
        {
            u = ((x + 0.5f) / EggWidth * 2 - 1) * 1.04f;
            v = ((y + 0.5f) / EggHeight * 2 - 1) * 1.04f;
            float w = 0.98f * (1 - 0.17f * v);
            return (1 - MathF.Sqrt(u / w * (u / w) + v * v)) * EggWidth / 2;
        }

        /// <summary>Vỏ trứng kem ấm có khối sáng tối.</summary>
        public static byte[] EggShell()
        {
            var px = new byte[EggWidth * EggHeight * 4];
            for (int y = 0; y < EggHeight; y++)
            for (int x = 0; x < EggWidth; x++)
            {
                float inside = EggInside(x, y, out float u, out float v);
                float lit = Clamp01(0.62f - 0.34f * u + 0.3f * v);
                float shine = Step(0.34f, 0.05f, MathF.Sqrt((u + 0.36f) * (u + 0.36f) * 1.6f + (v - 0.42f) * (v - 0.42f)));
                float rim = Step(9, 0, inside) * 0.16f;
                float grain = 0.02f * (Noise(x / 7f, y / 7f, 0, 0, 23) - 0.5f);
                Put(px, (y * EggWidth + x) * 4, 0.84f + 0.16f * lit + 0.1f * shine - rim + grain,
                    0.70f + 0.25f * lit + 0.12f * shine - rim * 1.3f + grain, 0.52f + 0.32f * lit + 0.2f * shine - rim * 1.5f + grain,
                    Clamp01(inside + 0.5f));
            }
            return px;
        }

        static readonly float[] EggSpotData =
            { -0.52f, -0.28f, 0.17f, 0.10f, -0.52f, 0.21f, 0.55f, -0.08f, 0.15f, -0.08f, 0.02f, 0.12f, -0.38f, 0.40f, 0.12f, 0.30f, 0.44f, 0.16f, -0.02f, 0.70f, 0.09f, -0.30f, -0.72f, 0.12f, 0.56f, -0.50f, 0.10f };

        /// <summary>Đốm trên vỏ, trắng để nơi gọi tô theo nguyên tố.</summary>
        public static byte[] EggSpots()
        {
            var px = new byte[EggWidth * EggHeight * 4];
            for (int y = 0; y < EggHeight; y++)
            for (int x = 0; x < EggWidth; x++)
            {
                float inside = EggInside(x, y, out float u, out float v), a = 0;
                for (int i = 0; i < EggSpotData.Length; i += 3)
                {
                    float dx = u - EggSpotData[i], dy = (v - EggSpotData[i + 1]) * EggHeight / EggWidth;
                    a = MathF.Max(a, Clamp01((EggSpotData[i + 2] - MathF.Sqrt(dx * dx + dy * dy)) * 40 + 0.5f));
                }
                Put(px, (y * EggWidth + x) * 4, 1, 1, 1, a * Clamp01(inside - 1));
            }
            return px;
        }

        static readonly float[] EggCrackData =
        {
            -0.92f, 0.10f, -0.66f, -0.06f, -0.44f, 0.16f, -0.20f, -0.08f, 0.04f, 0.18f, 0.26f, -0.04f, 0.50f, 0.17f, 0.70f, 0.00f, 0.92f, 0.12f,
        };

        /// <summary>Vết nứt chạy ngang vỏ và hai nhánh ngắn, trắng để nơi gọi tô.</summary>
        public static byte[] EggCrack()
        {
            var px = new byte[EggWidth * EggHeight * 4];
            for (int y = 0; y < EggHeight; y++)
            for (int x = 0; x < EggWidth; x++)
            {
                float inside = EggInside(x, y, out float u, out float v), d = 9;
                for (int i = 0; i + 3 < EggCrackData.Length; i += 2)
                    d = MathF.Min(d, Segment(u, v, EggCrackData[i], EggCrackData[i + 1], EggCrackData[i + 2], EggCrackData[i + 3]));
                d = MathF.Min(d, Segment(u, v, -0.44f, 0.16f, -0.34f, 0.38f));
                d = MathF.Min(d, Segment(u, v, 0.26f, -0.04f, 0.20f, -0.30f));
                Put(px, (y * EggWidth + x) * 4, 1, 1, 1, Clamp01(2.2f - d * EggWidth / 2) * Clamp01(inside));
            }
            return px;
        }

        static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Clamp01(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
            float ex = x - ax - dx * t, ey = (y - ay - dy * t) * EggHeight / EggWidth;
            return MathF.Sqrt(ex * ex + ey * ey);
        }

        /// <summary>Chùm tia nắng mềm tỏa từ tâm, trắng, tắt hẳn trước mép ảnh.</summary>
        public static byte[] Rays()
        {
            var px = new byte[RaysSize * RaysSize * 4];
            for (int y = 0; y < RaysSize; y++)
            for (int x = 0; x < RaysSize; x++)
            {
                float u = (x + 0.5f) / RaysSize * 2 - 1, v = (y + 0.5f) / RaysSize * 2 - 1;
                float r = MathF.Sqrt(u * u + v * v), angle = MathF.Atan2(v, u);
                float beam = Step(-0.1f, 0.9f, MathF.Cos(angle * 12) + 0.35f * MathF.Cos(angle * 5 + 1));
                Put(px, (y * RaysSize + x) * 4, 1, 1, 1, beam * Step(0.12f, 0.34f, r) * Step(1, 0.35f, r));
            }
            return px;
        }

        struct Rgb
        {
            public float R, G, B;
            public Rgb(int hex)
            {
                R = (hex >> 16 & 255) / 255f;
                G = (hex >> 8 & 255) / 255f;
                B = (hex & 255) / 255f;
            }
            public void Mix(Rgb to, float t)
            {
                R += (to.R - R) * t;
                G += (to.G - G) * t;
                B += (to.B - B) * t;
            }
            public void Light(float k) { R *= k; G *= k; B *= k; }
        }

        static float Coast(float u, float v)
        {
            float x = (u - 0.5f) * 2, y = (v - 0.5f) * 2;
            float land = 0.93f - MathF.Pow(MathF.Pow(MathF.Abs(x), 3.4f) + MathF.Pow(MathF.Abs(y), 3.4f), 1 / 3.4f);
            land += 0.26f * (Noise(u * 5, v * 4, 0, 0, 41) - 0.5f) + 0.09f * (Noise(u * 14, v * 11, 0, 0, 43) - 0.5f);
            // Vịnh nhỏ bên phải: có biển và bãi cát ngay giữa bản đồ, không chỉ ở mép.
            float bx = (u - 1.0f) / 0.30f, by = (v - 0.36f) / 0.13f;
            land -= 0.55f * MathF.Max(0, 1 - bx * bx - by * by);
            return land;
        }

        /// <summary>
        /// Bản đồ đảo nhìn từ trên, màu nhạt để số màn và đường nối nổi lên: biển, bọt sóng, bãi cát, cỏ, rừng, núi đá ở phía trên.
        /// </summary>
        public static byte[] IslandMap()
        {
            var sea = new Rgb(0x8CCBD6);
            var shallow = new Rgb(0xBDE6E2);
            var foam = new Rgb(0xF4FBF3);
            var sand = new Rgb(0xF3E0B0);
            var wet = new Rgb(0xE2CB95);
            var grass = new Rgb(0xC5DA94);
            var meadow = new Rgb(0xB2CD7F);
            var rock = new Rgb(0xD3C6A4);
            var peak = new Rgb(0xEFE7D2);
            var px = new byte[MapWidth * MapHeight * 4];
            for (int y = 0; y < MapHeight; y++)
            for (int x = 0; x < MapWidth; x++)
            {
                float u = (x + 0.5f) / MapWidth, v = (y + 0.5f) / MapHeight;
                float land = Coast(u, v);
                Rgb c;
                if (land < 0)
                {
                    c = sea;
                    c.Mix(shallow, Step(-0.30f, -0.02f, land));
                    // Hai vệt sóng song song bờ, vệt xa mờ hơn.
                    c.Mix(foam, 0.75f * (1 - Step(0.004f, 0.016f, MathF.Abs(land + 0.028f))));
                    c.Mix(foam, 0.30f * (1 - Step(0.004f, 0.016f, MathF.Abs(land + 0.095f))));
                }
                else
                {
                    c = wet;
                    c.Mix(sand, Step(0, 0.03f, land));
                    float edge = land + 0.05f * (Noise(u * 18, v * 14, 0, 0, 51) - 0.5f);
                    float green = Step(0.10f, 0.135f, edge);
                    var ground = grass;
                    ground.Mix(meadow, Step(0.35f, 0.7f, Noise(u * 6, v * 5, 0, 0, 53)));
                    // Dãy núi đá thoải phía trên (các màn cuối), sườn trái sáng, sườn phải tối.
                    float hx = u * 7, hy = v * 6;
                    float high = Step(0.58f, 0.86f, v + 0.24f * (Noise(hx, hy, 0, 0, 61) - 0.5f)) * Step(0.12f, 0.2f, edge);
                    float slope = Noise(hx + 0.22f, hy - 0.12f, 0, 0, 67) - Noise(hx, hy, 0, 0, 67);
                    var stone = rock;
                    stone.Mix(peak, Step(0.55f, 0.85f, Noise(hx, hy, 0, 0, 67)));
                    stone.Light(1 + 0.42f * slope);
                    ground.Mix(stone, 0.8f * high);
                    c.Mix(ground, green);
                }
                float grain = 1 + 0.022f * (Hash(x, y, 71) - 0.5f) + 0.05f * (Noise(u * 24, v * 18, 0, 0, 73) - 0.5f);
                c.Light(grain);
                Put(px, (y * MapWidth + x) * 4, c.R, c.G, c.B, 1);
            }
            Trees(px);
            return px;
        }

        /// <summary>Tán cây tròn mọc thành cụm trên cỏ, vẽ từ xa tới gần để cây trước che cây sau; có bóng đổ và đốm nắng.</summary>
        static void Trees(byte[] px)
        {
            const int cell = 9;
            for (int row = MapHeight / cell; row >= 0; row--)
            for (int col = 0; col <= MapWidth / cell; col++)
            {
                float cx = (col + 0.2f + 0.6f * Hash(col, row, 81)) * cell, cy = (row + 0.2f + 0.6f * Hash(col, row, 83)) * cell;
                float u = cx / MapWidth, v = cy / MapHeight;
                float grove = 0.65f * Noise(u * 8, v * 6, 0, 0, 57) + 0.35f * Noise(u * 17, v * 13, 0, 0, 59);
                if (grove < 0.60f || Coast(u, v) < 0.17f || v > 0.80f) continue;
                float r = 4.2f + 2.6f * Hash(col, row, 87);
                var leaf = new Rgb(Hash(col, row, 89) > 0.5f ? 0x9CC273 : 0x8FB868);
                Disc(px, cx + 1, cy - 2.5f, r, new Rgb(0x6F8F52), 0.35f, false);
                Disc(px, cx, cy, r, leaf, 1, true);
            }
        }

        static void Disc(byte[] px, float cx, float cy, float r, Rgb paint, float alpha, bool lit)
        {
            for (int y = Math.Max(0, (int)(cy - r - 1)); y <= Math.Min(MapHeight - 1, (int)(cy + r + 1)); y++)
            for (int x = Math.Max(0, (int)(cx - r - 1)); x <= Math.Min(MapWidth - 1, (int)(cx + r + 1)); x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float a = alpha * Clamp01(r + 0.5f - MathF.Sqrt(dx * dx + dy * dy));
                if (a <= 0) continue;
                var c = paint;
                if (lit) c.Light(1 + 0.13f * (dy - dx) / r);
                int at = (y * MapWidth + x) * 4;
                px[at] = ToByte(px[at] / 255f + (c.R - px[at] / 255f) * a);
                px[at + 1] = ToByte(px[at + 1] / 255f + (c.G - px[at + 1] / 255f) * a);
                px[at + 2] = ToByte(px[at + 2] / 255f + (c.B - px[at + 2] / 255f) * a);
            }
        }
    }
}
