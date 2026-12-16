using System;

namespace Dravio.Core.Procedural
{
    /// <summary>Rồng dựng bằng code tách phần để lớp cảnh tạo chuyển động: thân (cả đầu, chân), cánh trái/phải, đuôi.</summary>
    public sealed class DragonModel
    {
        public string FamilyId;
        public ProcMesh Body = new ProcMesh();
        /// <summary>Tùy chọn tách đầu khỏi thân. Điểm xoay hàm nằm trong hệ tọa độ đầu.</summary>
        public ProcMesh Head, Jaw;
        public V3 HeadPivot, JawPivot;
        /// <summary>Null với họ không cánh.</summary>
        public ProcMesh WingL, WingR;
        public ProcMesh Tail = new ProcMesh();
        /// <summary>Điểm xoay cánh (vai) và đuôi (gốc đuôi), tọa độ của mô hình.</summary>
        public V3 WingLPivot, WingRPivot, TailPivot;
        /// <summary>Đỉnh đầu (neo huy hiệu) và tâm thân (vùng chạm).</summary>
        public V3 HeadTop, Middle;
    }

    /// <summary>
    /// Rồng low-poly theo 6 họ (AN01 §1: dáng đặc trưng phải đọc được ở zoom đảo):
    /// FAM_001 Lâm long thấp tròn, sừng lá · FAM_002 Dực long cánh màng · FAM_003 Thạch long chân trụ, giáp đá ·
    /// FAM_004 Xà long thân dài uốn S, mào · FAM_005 Vũ long hai chân, lông vũ · FAM_006 Hải long thân thuôn, vây, đuôi chèo.
    /// Mặt hướng +z, chân chạm y = 0, cỡ trưởng thành ~1,4 m. Tuổi: đầu to hơn ở rồng con (AN01 §4: 1,30 / 1,12 / 1,00).
    /// Khóa màu: main (màu hệ), belly, accent (sáng hơn hệ), dark (móng, sừng tối), horn, membrane (màng cánh/vây), eye.
    /// </summary>
    public static class DragonShapes
    {
        public static readonly string[] Families = { "FAM_001", "FAM_002", "FAM_003", "FAM_004", "FAM_005", "FAM_006" };

        /// <summary>Tỷ lệ đầu theo tuổi: 0 sơ sinh, 1 thiếu niên, 2 trưởng thành.</summary>
        public static float HeadScale(int age) => age <= 0 ? 1.3f : age == 1 ? 1.12f : 1f;

        static V3 P(float x, float y, float z) => new V3(x, y, z);

        public static DragonModel Build(string familyId, int age) => Build(familyId, age, false);

        public static DragonModel Build(string familyId, int age, bool poseableHead)
        {
            var d = new DragonModel { FamilyId = familyId };
            if (poseableHead) { d.Head = new ProcMesh(); d.Jaw = new ProcMesh(); }
            float hsc = HeadScale(age);
            switch (familyId)
            {
                case "FAM_002": Winged(d, hsc); break;
                case "FAM_003": Heavy(d, hsc); break;
                case "FAM_004": Serpent(d, hsc); break;
                case "FAM_005": Feathered(d, hsc); break;
                case "FAM_006": Aquatic(d, hsc); break;
                default: Woodland(d, hsc); break;
            }
            return d;
        }

        // Đầu: sọ tròn + mõm + mắt + sừng theo kiểu.
        static V3 Head(DragonModel d, V3 at, float s, string horns)
        {
            var m = d.Head ?? d.Body;
            if (d.Head != null)
            {
                d.HeadPivot = at;
                at = V3.Zero;
                d.JawPivot = P(0, -0.14f, 0.2f) * s;
            }
            m.Ellipsoid("main", at, P(0.24f, 0.21f, 0.26f) * s, 8, 5);
            m.Segment("main", at + P(0, -0.03f, 0.12f) * s, at + P(0, -0.07f, 0.4f) * s, 0.15f * s, 0.1f * s, 6);
            (d.Jaw ?? m).Box("belly", at + P(0, -0.14f, 0.3f) * s - d.JawPivot, P(0.16f, 0.05f, 0.2f) * s);
            foreach (var sx in new[] { -1, 1 })
            {
                // Raised eye socket and contrasting catchlight make the face
                // readable at island zoom; use the existing palette/submeshes.
                m.Ellipsoid("accent", at + P(sx * 0.15f, 0.055f, 0.175f) * s, P(0.065f, 0.079f, 0.055f) * s, 6, 3, sx * 20);
                m.Ellipsoid("eye", at + P(sx * 0.165f, 0.055f, 0.215f) * s, P(0.039f, 0.052f, 0.03f) * s, 6, 3, sx * 20);
                m.Box("horn", at + P(sx * 0.166f, 0.078f, 0.244f) * s, P(0.019f, 0.019f, 0.009f) * s, sx * 20);
                m.Box("dark", at + P(sx * 0.048f, -0.045f, 0.402f) * s, P(0.025f, 0.022f, 0.012f) * s);
                switch (horns)
                {
                    case "leaf":
                        m.Sheet("accent", at + P(sx * 0.1f, 0.16f, -0.05f) * s, at + P(sx * 0.28f, 0.42f, -0.2f) * s, at + P(sx * 0.12f, 0.3f, -0.28f) * s);
                        m.Segment("main", at + P(sx * 0.11f, 0.18f, -0.065f) * s,
                            at + P(sx * 0.25f, 0.38f, -0.195f) * s, 0.016f * s, 0.008f * s, 4);
                        break;
                    case "short":
                        m.Cone("horn", at + P(sx * 0.11f, 0.15f, -0.08f) * s, 0.05f * s, 0.22f * s, 5, P(sx * 0.3f, 1f, -0.6f));
                        break;
                    case "stone":
                        m.Cone("dark", at + P(sx * 0.15f, 0.12f, -0.06f) * s, 0.08f * s, 0.18f * s, 4, P(sx * 0.8f, 0.6f, -0.3f));
                        break;
                    case "fin":
                        m.Sheet("membrane", at + P(sx * 0.2f, 0.02f, -0.08f) * s, at + P(sx * 0.42f, 0.12f, -0.22f) * s, at + P(sx * 0.2f, -0.06f, -0.22f) * s);
                        break;
                }
            }
            if (horns == "crest")
                m.Sheet("accent", at + P(0, 0.18f, 0.05f) * s, at + P(0, 0.48f, -0.15f) * s, at + P(0, 0.34f, -0.35f) * s, at + P(0, 0.15f, -0.22f) * s);
            return d.HeadPivot + at + P(0, 0.24f * s + (horns == "crest" ? 0.25f * s : 0.12f * s), 0);
        }

        static void Leg(ProcMesh m, V3 hip, float r, float footLen)
        {
            m.Segment("main", hip, P(hip.X, 0.08f, hip.Z), r, r * 0.8f, 6);
            m.Box("dark", P(hip.X, 0.05f, hip.Z + footLen * 0.3f), P(r * 2.2f, 0.1f, footLen));
        }

        static void SegTail(ProcMesh t, V3 root, V3 dir, int n, float len, float r0, string tip)
        {
            var p = root;
            float r = r0;
            for (int i = 0; i < n; i++)
            {
                var q = p + dir * (len / n) + P(0, -0.02f * i, 0);
                float rn = r0 * (1f - (i + 1f) / (n + 1f));
                t.Segment("main", p, q, r, Math.Max(0.02f, rn), 6);
                p = q;
                r = rn;
            }
            switch (tip)
            {
                case "spade": t.Sheet("accent", p + P(0, 0.1f, 0), p + P(0.14f, 0, -0.1f), p + P(0, -0.1f, 0), p + P(-0.14f, 0, -0.1f)); t.Sheet("accent", p + P(-0.14f, 0, -0.1f), p + P(0, 0.06f, -0.25f), p + P(0.14f, 0, -0.1f)); break;
                case "paddle": t.Sheet("membrane", p + P(0, 0.22f, 0.05f), p + P(0, 0.05f, -0.32f), p + P(0, -0.2f, 0.05f)); break;
                case "feather":
                    for (int k = -1; k <= 1; k++) t.Sheet("accent", p, p + P(k * 0.16f, 0.12f, -0.35f), p + P(k * 0.1f, 0.02f, -0.4f));
                    break;
                case "leaf": t.Sheet("accent", p + P(0, 0.08f, 0.04f), p + P(0, 0, -0.22f), p + P(0, -0.08f, 0.04f)); break;
            }
        }

        static void Wings(DragonModel d, V3 shoulder, float span, float chord, string key)
        {
            d.WingLPivot = P(-shoulder.X, shoulder.Y, shoulder.Z);
            d.WingRPivot = shoulder;
            d.WingL = new ProcMesh();
            d.WingR = new ProcMesh();
            foreach (var (m, sx) in new[] { (d.WingL, -1f), (d.WingR, 1f) })
            {
                // Tọa độ cánh tính từ vai (pivot), lớp cảnh đặt Transform tại pivot rồi vỗ quanh trục z.
                var tip = P(sx * span, 0.35f, -chord * 0.4f);
                var elbow = P(sx * span * 0.45f, 0.28f, 0.05f);
                m.Segment("dark", P(0, 0, 0), elbow, 0.04f, 0.035f, 5);
                m.Segment("dark", elbow, tip, 0.035f, 0.015f, 5);
                var outer = P(sx * span * 0.7f, 0.05f, -chord * 0.9f);
                var inner = P(sx * span * 0.3f, 0, -chord * 0.75f);
                m.Sheet(key, P(0, 0, 0), elbow, tip, outer, inner, P(0, 0, -chord * 0.4f));
                if (key == "membrane")
                {
                    // Two lightweight struts on each membrane, attached to
                    // the same pivot as the wing itself.
                    m.Segment("dark", elbow, outer, 0.022f, 0.008f, 4);
                    m.Segment("dark", elbow, inner, 0.018f, 0.007f, 4);
                }
                else
                {
                    // Feathered wings keep a distinct layered trailing edge.
                    for (int i = 0; i < 3; i++)
                    {
                        float k = 0.18f + 0.23f * i;
                        var root = P(sx * span * k, 0.10f, -chord * 0.28f);
                        var end = P(sx * span * (k + 0.12f), 0.025f, -chord * 0.82f);
                        m.Sheet("main", root, end, end + P(-sx * span * 0.1f, 0.025f, chord * 0.13f));
                    }
                }
            }
        }

        // Lâm long: thấp, tròn, chân ngắn, sừng lá, đuôi lá; không cánh.
        static void Woodland(DragonModel d, float hs)
        {
            var m = d.Body;
            m.Ellipsoid("main", P(0, 0.5f, 0), P(0.42f, 0.34f, 0.55f), 8, 5);
            m.Ellipsoid("belly", P(0, 0.42f, 0.12f), P(0.33f, 0.24f, 0.42f), 8, 4);
            for (int i = 0; i < 3; i++) m.Sheet("accent", P(0, 0.82f - i * 0.02f, 0.2f - i * 0.22f), P(0, 1.0f - i * 0.03f, 0.08f - i * 0.22f), P(0, 0.8f - i * 0.02f, -0.05f - i * 0.22f));
            m.Segment("main", P(0, 0.62f, 0.38f), P(0, 0.88f, 0.55f), 0.18f, 0.15f, 6);
            d.HeadTop = Head(d, P(0, 0.98f, 0.68f), hs, "leaf");
            foreach (var (x, z) in new[] { (-0.26f, 0.3f), (0.26f, 0.3f), (-0.26f, -0.28f), (0.26f, -0.28f) })
                Leg(m, P(x, 0.38f, z), 0.1f, 0.22f);
            d.TailPivot = P(0, 0.5f, -0.48f);
            SegTail(d.Tail, V3.Zero, P(0, -0.15f, -1).Normalized, 4, 0.75f, 0.16f, "leaf");
            d.Middle = P(0, 0.5f, 0);
        }

        // Dực long: thân thon, cổ dài, sừng ngắn, cánh màng lớn.
        static void Winged(DragonModel d, float hs)
        {
            var m = d.Body;
            m.Ellipsoid("main", P(0, 0.62f, 0), P(0.34f, 0.32f, 0.55f), 8, 5);
            m.Ellipsoid("belly", P(0, 0.54f, 0.1f), P(0.26f, 0.22f, 0.42f), 8, 4);
            m.Segment("main", P(0, 0.75f, 0.35f), P(0, 1.1f, 0.6f), 0.15f, 0.11f, 6);
            d.HeadTop = Head(d, P(0, 1.2f, 0.72f), hs, "short");
            foreach (var (x, z) in new[] { (-0.2f, 0.3f), (0.2f, 0.3f), (-0.2f, -0.28f), (0.2f, -0.28f) })
                Leg(m, P(x, 0.5f, z), 0.08f, 0.2f);
            Wings(d, P(0.22f, 0.85f, 0.12f), 0.95f, 0.7f, "membrane");
            d.TailPivot = P(0, 0.62f, -0.5f);
            SegTail(d.Tail, V3.Zero, P(0, -0.1f, -1).Normalized, 5, 0.95f, 0.13f, "spade");
            d.Middle = P(0, 0.62f, 0);
        }

        // Thạch long: to, nặng, chân trụ, giáp đá trên lưng, đuôi ngắn dày.
        static void Heavy(DragonModel d, float hs)
        {
            var m = d.Body;
            m.Ellipsoid("main", P(0, 0.62f, 0), P(0.5f, 0.42f, 0.62f), 8, 5);
            m.Ellipsoid("belly", P(0, 0.48f, 0.1f), P(0.42f, 0.3f, 0.5f), 8, 4);
            for (int i = 0; i < 4; i++)
                m.Ellipsoid("dark", P((i % 2 == 0 ? -0.12f : 0.12f), 0.98f, 0.3f - i * 0.2f), P(0.16f, 0.12f, 0.15f), 5, 3, i * 30);
            m.Segment("main", P(0, 0.75f, 0.45f), P(0, 0.85f, 0.65f), 0.22f, 0.2f, 6);
            d.HeadTop = Head(d, P(0, 0.88f, 0.78f), hs * 1.1f, "stone");
            foreach (var (x, z) in new[] { (-0.32f, 0.32f), (0.32f, 0.32f), (-0.32f, -0.32f), (0.32f, -0.32f) })
            {
                m.Cylinder("main", P(x, 0.05f, z), 0.15f, 0.45f, 7);
                m.Cylinder("dark", P(x, 0, z), 0.17f, 0.08f, 7);
            }
            // Side plates echo the existing stone armour without changing rig.
            foreach (float sx in new[] { -1f, 1f })
            for (int i = 0; i < 2; i++)
                m.Ellipsoid("accent", P(sx * 0.43f, 0.78f, 0.18f - i * 0.32f),
                    P(0.09f, 0.10f, 0.14f), 5, 3, sx * 20);
            d.TailPivot = P(0, 0.55f, -0.55f);
            SegTail(d.Tail, V3.Zero, P(0, -0.3f, -1).Normalized, 3, 0.55f, 0.22f, "none");
            d.Middle = P(0, 0.6f, 0);
        }

        // Xà long: thân dài uốn chữ S sát đất, đầu ngẩng, mào; không chân.
        static void Serpent(DragonModel d, float hs)
        {
            var m = d.Body;
            int n = 7;
            // u = 0 ở gốc đuôi (sau), 1 ở cổ (trước).
            V3 Body(float u) => P((float)Math.Sin(u * Math.PI * 1.5) * 0.35f, 0.2f, -0.6f + u * 1.2f);
            V3 prev = Body(0);
            for (int i = 1; i <= n; i++)
            {
                var cur = Body(i / (float)n);
                float r = 0.13f + 0.06f * (float)Math.Sin(Math.PI * i / n);
                m.Segment("main", prev, cur, r, r, 7);
                prev = cur;
            }
            // Cổ dựng lên phía trước.
            var neckTop = P(prev.X * 0.5f, 0.85f, 0.75f);
            m.Segment("main", prev, neckTop, 0.15f, 0.12f, 7);
            m.Segment("belly", prev + P(0, -0.02f, 0.05f), neckTop + P(0, -0.04f, 0.06f), 0.11f, 0.09f, 7);
            d.HeadTop = Head(d, neckTop + P(0, 0.1f, 0.12f), hs, "crest");
            d.TailPivot = Body(0);
            SegTail(d.Tail, V3.Zero, P(-0.2f, 0, -1).Normalized, 4, 0.7f, 0.13f, "leaf");
            d.Middle = P(0, 0.35f, 0.1f);
        }

        // Vũ long: đứng hai chân, thân nghiêng, cánh nhỏ lông vũ, mào, đuôi lông.
        static void Feathered(DragonModel d, float hs)
        {
            var m = d.Body;
            m.Ellipsoid("main", P(0, 0.78f, 0), P(0.3f, 0.36f, 0.42f), 8, 5, 0);
            m.Ellipsoid("belly", P(0, 0.72f, 0.12f), P(0.24f, 0.28f, 0.3f), 8, 4);
            m.Segment("main", P(0, 0.95f, 0.22f), P(0, 1.2f, 0.35f), 0.13f, 0.1f, 6);
            d.HeadTop = Head(d, P(0, 1.3f, 0.45f), hs, "crest");
            foreach (var sx in new[] { -1f, 1f })
            {
                m.Segment("main", P(sx * 0.14f, 0.6f, 0), P(sx * 0.16f, 0.3f, 0.08f), 0.09f, 0.06f, 6);
                m.Segment("dark", P(sx * 0.16f, 0.3f, 0.08f), P(sx * 0.16f, 0.06f, 0), 0.04f, 0.035f, 5);
                for (int k = -1; k <= 1; k++)
                    m.Box("dark", P(sx * 0.16f + k * 0.06f, 0.03f, 0.1f), P(0.04f, 0.04f, 0.18f), k * 25);
            }
            Wings(d, P(0.25f, 0.92f, 0.05f), 0.5f, 0.45f, "accent");
            d.TailPivot = P(0, 0.75f, -0.38f);
            SegTail(d.Tail, V3.Zero, P(0, -0.2f, -1).Normalized, 3, 0.45f, 0.1f, "feather");
            d.Middle = P(0, 0.8f, 0);
        }

        // Hải long: thân thuôn sát đất, bốn vây làm chân, vây lưng, đuôi chèo.
        static void Aquatic(DragonModel d, float hs)
        {
            var m = d.Body;
            m.Ellipsoid("main", P(0, 0.38f, 0), P(0.34f, 0.26f, 0.72f), 9, 5);
            m.Ellipsoid("belly", P(0, 0.3f, 0.1f), P(0.27f, 0.17f, 0.55f), 9, 4);
            m.Sheet("membrane", P(0, 0.6f, 0.3f), P(0, 0.95f, -0.05f), P(0, 0.6f, -0.35f));
            m.Segment("main", P(0, 0.45f, 0.55f), P(0, 0.58f, 0.75f), 0.16f, 0.14f, 6);
            d.HeadTop = Head(d, P(0, 0.62f, 0.88f), hs, "fin");
            foreach (var (x, z) in new[] { (-0.3f, 0.35f), (0.3f, 0.35f), (-0.3f, -0.35f), (0.3f, -0.35f) })
            {
                float sx = Math.Sign(x);
                m.Sheet("membrane", P(x, 0.3f, z + 0.1f), P(x + sx * 0.3f, 0.04f, z + 0.12f), P(x + sx * 0.28f, 0.04f, z - 0.15f), P(x, 0.28f, z - 0.1f));
            }
            d.TailPivot = P(0, 0.36f, -0.68f);
            SegTail(d.Tail, V3.Zero, P(0, -0.05f, -1).Normalized, 4, 0.8f, 0.17f, "paddle");
            d.Middle = P(0, 0.4f, 0);
        }
    }
}
