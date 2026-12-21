using System;
using System.Collections.Generic;

namespace Dravio.Core.Procedural
{
    /// <summary>
    /// Biểu tượng hình học cho từng nguyên tố (UX07 §1.4, D21.29): không thông tin nào chỉ dựa vào màu.
    /// Mỗi nguyên tố có một hình tách biệt (ngọn lửa, chiếc lá, ngọn núi, tia sét, giọt nước, bông tuyết, làn gió,
    /// mặt trời, trăng khuyết) để người mù màu đỏ–xanh lá vẫn phân biệt được Hỏa, Mộc và Phong.
    /// Đường gấp khúc trên lưới 24 đơn vị, trục Y hướng xuống, cùng quy ước với icon HUD vẽ bằng code.
    /// Asset skin đã duyệt luôn thắng; đây là hình tạm nguyên bản.
    /// </summary>
    public static class ElementGlyphs
    {
        public const float Grid = 24f;

        public static readonly string[] Ids = { "fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark" };

        static readonly Dictionary<string, float[][]> Table = Build();

        /// <summary>Các đường gấp khúc (x0, y0, x1, y1, …) của nguyên tố, hoặc null khi id lạ.</summary>
        public static float[][] Paths(string elementId)
            => elementId != null && Table.TryGetValue(elementId, out var p) ? p : null;

        public static bool Has(string elementId) => elementId != null && Table.ContainsKey(elementId);

        static Dictionary<string, float[][]> Build()
        {
            var d = new Dictionary<string, float[][]>(StringComparer.Ordinal)
            {
                ["fire"] = new[]
                {
                    new float[] { 12, 2, 16, 7, 18.5f, 12, 18, 17, 15, 21, 12, 22, 9, 21, 6, 17, 5.5f, 13, 7.5f, 9, 9.5f, 12, 12, 2 },
                    new float[] { 12, 13, 14.5f, 16.5f, 14, 19.5f, 12, 21, 10, 19.5f, 9.5f, 16.5f, 12, 13 },
                },
                ["wood"] = new[]
                {
                    new float[] { 4, 20, 5, 12, 9, 7, 15, 4.5f, 20.5f, 3.5f, 20, 9, 17, 15, 11, 19, 4, 20 },
                    new float[] { 4, 20, 16, 8 },
                    new float[] { 9, 15, 13, 15.5f },
                    new float[] { 12, 12, 12.5f, 8 },
                },
                ["earth"] = new[]
                {
                    new float[] { 2, 20, 9, 7, 13, 13.5f, 16, 10, 22, 20, 2, 20 },
                    new float[] { 7, 10.5f, 9, 12, 11, 10.5f },
                },
                ["lightning"] = new[]
                {
                    new float[] { 14, 2, 6, 13.5f, 11.5f, 13.5f, 9, 22, 18, 10, 12.5f, 10, 14, 2 },
                },
                ["water"] = new[]
                {
                    new float[] { 12, 2, 16.5f, 9, 18.5f, 14, 17.5f, 18, 15, 20.8f, 12, 21.8f, 9, 20.8f, 6.5f, 18, 5.5f, 14, 7.5f, 9, 12, 2 },
                    new float[] { 9, 14.5f, 9.6f, 17.2f, 11.5f, 18.6f },
                },
                ["ice"] = Snowflake(),
                ["wind"] = new[]
                {
                    new float[] { 2, 8, 15, 8, 17.5f, 7, 18.5f, 4.8f, 17.2f, 3.2f, 15, 3.4f },
                    new float[] { 2, 13, 19, 13, 21.5f, 14.2f, 22, 16.6f, 20.4f, 18.4f, 18.2f, 18 },
                    new float[] { 2, 18, 11, 18 },
                },
                ["light"] = Sun(),
                ["dark"] = Crescent(),
            };
            return d;
        }

        static float[][] Snowflake()
        {
            var paths = new List<float[]>();
            for (int k = 0; k < 3; k++)
            {
                double a = Math.PI / 2 + k * Math.PI / 3;
                float dx = (float)Math.Cos(a) * 10f, dy = (float)Math.Sin(a) * 10f;
                paths.Add(new[] { 12 - dx, 12 - dy, 12 + dx, 12 + dy });
                // Nhánh chữ V gần hai đầu, để không lẫn với dấu cộng hay ngôi sao.
                foreach (int sign in new[] { -1, 1 })
                {
                    float bx = 12 + sign * dx * 0.62f, by = 12 + sign * dy * 0.62f;
                    double side = a + Math.PI / 4;
                    double side2 = a - Math.PI / 4;
                    float s = sign * 3.2f;
                    paths.Add(new[]
                    {
                        bx + (float)Math.Cos(side) * s, by + (float)Math.Sin(side) * s, bx, by,
                        bx + (float)Math.Cos(side2) * s, by + (float)Math.Sin(side2) * s,
                    });
                }
            }
            return paths.ToArray();
        }

        static float[][] Sun()
        {
            var paths = new List<float[]> { Arc(12, 12, 4.5f, 0, 360, 16) };
            for (int k = 0; k < 8; k++)
            {
                double a = k * Math.PI / 4;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                paths.Add(new[] { 12 + c * 7f, 12 + s * 7f, 12 + c * 10f, 12 + s * 10f });
            }
            return paths.ToArray();
        }

        static float[][] Crescent()
        {
            // Cung ngoài bán kính 9 quanh (12, 12) đi qua bên trái; cung trong quanh (17, 12) bán kính 7 quay ngược,
            // hai đầu chạm nhau thành trăng khuyết quay lưng sang trái (khác hẳn vòng tròn mặt trời).
            var outer = Arc(12, 12, 9f, 50, 310, 18);
            var inner = Arc(17, 12, 7f, 277, 83, 14);
            var path = new float[outer.Length + inner.Length];
            Array.Copy(outer, path, outer.Length);
            Array.Copy(inner, 0, path, outer.Length, inner.Length);
            return new[] { path };
        }

        /// <summary>Cung tròn từ góc from tới to (độ); to nhỏ hơn from thì đi ngược chiều.</summary>
        static float[] Arc(float cx, float cy, float r, float fromDeg, float toDeg, int segments)
        {
            float span = toDeg - fromDeg;
            var pts = new float[(segments + 1) * 2];
            for (int i = 0; i <= segments; i++)
            {
                double a = (fromDeg + span * i / segments) * Math.PI / 180.0;
                pts[i * 2] = cx + (float)Math.Cos(a) * r;
                pts[i * 2 + 1] = cy + (float)Math.Sin(a) * r;
            }
            return pts;
        }
    }

    /// <summary>Quan hệ của một vùng lãnh thổ với người đang xem (bản đồ thế giới S72, phase sau).</summary>
    public enum TerritoryRelation
    {
        Own,
        Ally,
        Neutral,
        Enemy,
    }

    /// <summary>
    /// Kiểu đường viền lãnh thổ phân biệt ta/địch bằng nét, không chỉ bằng màu liên minh (UX07 §1.4):
    /// của mình và đồng minh nét liền (đồng minh mảnh hơn), trung lập chấm, đối địch nét đứt dày.
    /// Độ dài tính bằng dp trên bản đồ; renderer lặp mẫu Dash/Gap dọc theo đường viền.
    /// </summary>
    public readonly struct TerritoryStroke
    {
        public readonly float WidthDp, DashDp, GapDp;

        TerritoryStroke(float width, float dash, float gap)
        {
            WidthDp = width;
            DashDp = dash;
            GapDp = gap;
        }

        public bool Solid => GapDp <= 0f;

        public static TerritoryStroke For(TerritoryRelation relation)
        {
            switch (relation)
            {
                case TerritoryRelation.Own: return new TerritoryStroke(3f, 0f, 0f);
                case TerritoryRelation.Ally: return new TerritoryStroke(2f, 0f, 0f);
                case TerritoryRelation.Enemy: return new TerritoryStroke(3f, 10f, 6f);
                default: return new TerritoryStroke(2f, 2f, 4f);
            }
        }
    }
}
