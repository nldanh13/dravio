using System;

namespace Dravio.Core.Procedural
{
    /// <summary>
    /// Công trình low-poly dựng bằng code (PRODUCTION_PLAN §1: asset 3D stylized dựng procedural), thay khối màu giữ chỗ.
    /// Gốc ở tâm chân, mặt tiền hướng +z (lớp cảnh quay về phía camera). Chiếm trong ô footprint, chừa 0,25 m mỗi bên.
    /// Cấp cao thêm chi tiết (tầng, tháp, kho hàng) để thấy công trình lớn lên khi chưa có mô hình theo cấp.
    /// Khóa màu: wall, roof, trim, door, window, stone, wood, straw, crop, leaf, gold, flag, metal, crystal, paving.
    /// </summary>
    public static class BuildingShapes
    {
        public static readonly string[] Types = { "BLD_001", "BLD_003", "BLD_004", "BLD_005", "BLD_006", "BLD_007", "BLD_008" };

        public static ProcMesh Build(string typeId, int footprint, int level)
        {
            var m = new ProcMesh();
            float hs = Math.Max(0.5f, (footprint - 0.5f) / 2f);
            level = Math.Max(1, level);
            switch (typeId)
            {
                case "BLD_001": MainHall(m, hs, level); break;
                case "BLD_003": Nest(m, hs, level); break;
                case "BLD_004": Farm(m, hs, level); break;
                case "BLD_005": LumberMill(m, hs, level); break;
                case "BLD_006": Quarry(m, hs, level); break;
                case "BLD_007": GoldMine(m, hs, level); break;
                case "BLD_008": Warehouse(m, hs, level); break;
                default: Cottage(m, hs, level); break;
            }
            return m;
        }

        /// <summary>Chiều cao nóc (m) để neo nhãn/bong bóng: đỉnh hộp bao.</summary>
        public static float TopOf(ProcMesh m) => m.Bounds().max.Y;

        static V3 P(float x, float y, float z) => new V3(x, y, z);

        static void Windows(ProcMesh m, float w, float y, float z, int n, float size = 0.32f)
        {
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2 + w * (i + 0.5f) / n;
                m.Box("window", P(x, y, z), P(size, size, 0.06f));
                m.Box("trim", P(x, y - size / 2 - 0.04f, z + 0.02f), P(size + 0.12f, 0.06f, 0.08f));
            }
        }

        // Raised ridge and eave trim remain in the existing roof/trim submeshes.
        static void RoofDetails(ProcMesh m, V3 at, float w, float d, float h, float overhang)
        {
            float z = d + overhang * 2;
            float x = w / 2 + overhang;
            m.Box("roof", at + P(0, h + 0.025f, 0), P(0.12f, 0.08f, z));
            foreach (int side in new[] { -1, 1 })
                m.Box("trim", at + P(side * (x - 0.025f), -0.025f, 0), P(0.09f, 0.08f, z));
        }

        // Framed windows on the two visible side walls; the shared window
        // material still receives the existing day/night glow.
        static void SideWindows(ProcMesh m, V3 at, float w, float d, float y, float size)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * w / 2;
                m.Box("wood", at + P(x + side * 0.025f, y, 0), P(0.06f, size + 0.10f, size + 0.10f));
                m.Box("window", at + P(x + side * 0.06f, y, 0), P(0.04f, size, size));
                m.Box("trim", at + P(x + side * 0.08f, y - size / 2 - 0.035f, 0), P(0.10f, 0.06f, Math.Min(d * 0.8f, size + 0.15f)));
            }
        }

        // Decorative entry paving is part of the building mesh, not a road
        // entity. Leave gaps between slabs and never extend past its footprint.
        static void EntryPaving(ProcMesh m, float x, float start, float end, float width)
        {
            float length = end - start;
            if (length < 0.20f || width < 0.15f) return;
            int rows = Math.Min(5, Math.Max(1, (int)Math.Ceiling(length / 0.30f)));
            float depth = length / rows;
            for (int i = 0; i < rows; i++)
            {
                float z = start + (i + 0.5f) * depth;
                // Alternate the central seam for a hand-laid stone look.
                float left = width * (i % 2 == 0 ? 0.42f : 0.58f);
                float right = width - left;
                float edge = x - width / 2f;
                m.Box("paving", P(edge + left / 2f, 0.045f, z),
                    P(left * 0.92f, 0.06f, depth * 0.90f));
                m.Box("stone", P(edge + left + right / 2f, 0.045f, z),
                    P(right * 0.92f, 0.06f, depth * 0.90f));
            }
        }

        // Stylized wing-and-egg heraldic crest on the visible gable.
        // Existing palette, no new material slot or gameplay affiliation.
        static void HallCrest(ProcMesh m, float w, float d, float wallH)
        {
            float s = Math.Min(0.42f, w * 0.22f);
            var at = P(0, 0.3f + wallH + 0.42f, d / 2 + 0.24f);
            V3 C(float x, float y, float z = 0) => at + P(x * s, y * s, z);
            m.Sheet("wood", C(0, 0.95f), C(-1.45f, 0.38f), C(-1.10f, -0.65f),
                C(0, -0.95f), C(1.10f, -0.65f), C(1.45f, 0.38f));
            foreach (int side in new[] { -1, 1 })
            {
                m.Sheet("gold", C(side * 0.25f, 0.05f, 0.015f),
                    C(side * 1.19f, 0.46f, 0.015f),
                    C(side * 0.92f, -0.13f, 0.015f),
                    C(side * 0.48f, -0.39f, 0.015f));
            }
            m.Ellipsoid("gold", C(0, -0.10f, 0.025f), P(s * 0.25f, s * 0.41f, s * 0.10f), 6, 3);
        }

        static void HallRoofAccents(ProcMesh m, float w, float d, float baseY)
        {
            float eave = w / 2 + 0.22f;
            float end = d / 2 + 0.22f;
            foreach (int side in new[] { -1, 1 })
            {
                // Pale bargeboards frame the front/back roof silhouette.
                foreach (int edge in new[] { -1, 1 })
                    m.Segment("trim", P(side * eave, baseY + 0.015f, edge * end),
                        P(0, baseY + 1.22f, edge * end), 0.035f, 0.035f, 4);
            }
            // Twin ridge finials make the hall readable even from overhead.
            foreach (int edge in new[] { -1, 1 })
            {
                var basePoint = P(0, baseY + 1.24f, edge * end * 0.82f);
                m.Cylinder("wood", basePoint, 0.065f, 0.12f, 6);
                m.Cone("gold", basePoint + V3.Up * 0.12f, 0.11f, 0.23f, 5);
            }
        }

        // Nhà chính (5 × 5): nền đá, nhà hai tầng mái hai dốc, ống khói, cửa vòm, cờ; cấp 3+ tháp canh, cấp 6+ tháp thứ hai.
        static void MainHall(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.5f, d = hs * 1.1f, wallH = 1.6f + Math.Min(level, 12) * 0.05f;
            m.Box("stone", P(0, 0.15f, 0), P(w + 0.5f, 0.3f, d + 0.5f));
            m.Box("wall", P(0, 0.3f + wallH / 2, 0), P(w, wallH, d));
            // Dầm gỗ ngang giữa hai tầng và bốn cột góc.
            m.Box("trim", P(0, 0.3f + wallH * 0.52f, d / 2 + 0.03f), P(w + 0.08f, 0.1f, 0.08f));
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("trim", P(sx * w / 2, 0.3f + wallH / 2, sz * d / 2), P(0.14f, wallH, 0.14f));
            m.GableRoof("roof", "wall", P(0, 0.3f + wallH, 0), w, d, 1.2f, 0.22f);
            RoofDetails(m, P(0, 0.3f + wallH, 0), w, d, 1.2f, 0.22f);
            HallRoofAccents(m, w, d, 0.3f + wallH);
            HallCrest(m, w, d, wallH);
            SideWindows(m, P(0, 0.3f, 0), w, d, wallH * 0.72f, Math.Min(0.38f, d * 0.4f));
            // Entry steps stay within the original stone foundation.
            m.Box("stone", P(0, 0.07f, d / 2 + 0.20f), P(0.75f, 0.14f, 0.32f));
            m.Box("stone", P(0, 0.16f, d / 2 + 0.10f), P(0.65f, 0.16f, 0.22f));
            EntryPaving(m, 0, d / 2 + 0.36f, hs - 0.04f, Math.Min(0.92f, hs * 0.65f));
            // A small planter beside the entry on the larger hall footprint.
            // Keep the flag and doorway clear and use existing wood/leaf keys.
            if (hs >= 1.5f)
            {
                var planter = P(hs * 0.70f, 0, hs * 0.78f);
                m.Box("wood", planter + P(0, 0.10f, 0), P(hs * 0.30f, 0.20f, hs * 0.25f));
                m.Box("trim", planter + P(0, 0.20f, 0), P(hs * 0.32f, 0.06f, hs * 0.27f));
                for (int i = -1; i <= 1; i++)
                    m.Ellipsoid("leaf", planter + P(i * hs * 0.075f, 0.28f, 0),
                        P(hs * 0.065f, 0.14f, hs * 0.075f), 5, 3, i * 20);
            }
            m.Box("stone", P(w * 0.28f, 0.3f + wallH + 0.8f, -d * 0.15f), P(0.32f, 1.1f, 0.32f));      // ống khói
            m.Box("stone", P(w * 0.28f, 0.3f + wallH + 1.31f, -d * 0.15f), P(0.42f, 0.08f, 0.42f));
            m.Box("door", P(0, 0.3f + 0.45f, d / 2 + 0.02f), P(0.55f, 0.9f, 0.06f));
            // Framed porch with gold lintel and two stout carved supports.
            foreach (int side in new[] { -1, 1 })
            {
                m.Box("wood", P(side * 0.34f, 0.77f, d / 2 + 0.09f), P(0.12f, 0.94f, 0.12f));
                m.Box("stone", P(side * 0.34f, 0.38f, d / 2 + 0.09f), P(0.17f, 0.16f, 0.17f));
            }
            m.Box("trim", P(0, 1.24f, d / 2 + 0.09f), P(0.80f, 0.12f, 0.13f));
            m.GableRoof("roof", "roof", P(0, 0.3f + 0.95f, d / 2 + 0.12f), 0.8f, 0.3f, 0.25f, 0.05f);  // mái hiên cửa
            Windows(m, w * 0.9f, 0.3f + wallH * 0.78f, d / 2 + 0.02f, 3);
            // Cột cờ trước sân.
            m.Cylinder("trim", P(-hs + 0.25f, 0, hs - 0.3f), 0.05f, 2.8f, 6);
            m.Sheet("flag", P(-hs + 0.27f, 2.75f, hs - 0.3f), P(-hs + 0.95f, 2.55f, hs - 0.3f), P(-hs + 0.27f, 2.3f, hs - 0.3f));
            if (level >= 3) Tower(m, P(-w / 2 - 0.15f, 0, -d / 2 + 0.2f), wallH + 0.9f);
            if (level >= 6) Tower(m, P(w / 2 + 0.15f, 0, -d / 2 + 0.2f), wallH + 0.9f);
        }

        static void Tower(ProcMesh m, V3 at, float h)
        {
            m.Segment("stone", at, at + V3.Up * h, 0.5f, 0.45f, 8);
            m.Box("window", at + P(0, h * 0.7f, 0.44f), P(0.18f, 0.3f, 0.06f));
            m.Cone("roof", at + V3.Up * h, 0.62f, 0.9f, 8);
        }

        // Tổ rồng (3 × 3): vòng đá thấp, ổ rơm, trứng; cấp 4+ thêm cổng gỗ.
        static void Nest(ProcMesh m, float hs, int level)
        {
            int stones = 10;
            for (int i = 0; i < stones; i++)
            {
                double a = 2 * Math.PI * i / stones;
                float r = hs * 0.82f;
                m.Ellipsoid("stone", P((float)Math.Cos(a) * r, 0.27f, (float)Math.Sin(a) * r), P(0.32f, 0.3f, 0.28f), 6, 3, (float)(a * 57.3));
            }
            m.Segment("straw", P(0, 0, 0), P(0, 0.32f, 0), hs * 0.72f, hs * 0.6f, 10);
            m.Segment("wood", P(0, 0.3f, 0), P(0, 0.36f, 0), hs * 0.5f, hs * 0.5f, 10);
            // Short straw strands around the eggs, within the stone ring.
            for (int i = 0; i < 10; i++)
            {
                double a = 2 * Math.PI * (i + 0.35) / 10;
                float x = (float)Math.Cos(a), z = (float)Math.Sin(a);
                m.Segment(i % 2 == 0 ? "straw" : "wood",
                    P(x * hs * 0.38f, 0.35f, z * hs * 0.38f),
                    P(x * hs * 0.65f, 0.39f, z * hs * 0.65f),
                    0.035f, 0.018f, 4);
            }
            m.Ellipsoid("crystal", P(-0.22f, 0.62f, 0.05f), P(0.22f, 0.3f, 0.22f), 7, 5);
            m.Ellipsoid("gold", P(0.25f, 0.58f, -0.12f), P(0.2f, 0.27f, 0.2f), 7, 5);
            if (level >= 4)
            {
                m.Cylinder("wood", P(-0.6f, 0, hs - 0.1f), 0.08f, 1.4f, 6);
                m.Cylinder("wood", P(0.6f, 0, hs - 0.1f), 0.08f, 1.4f, 6);
                m.Box("wood", P(0, 1.4f, hs - 0.1f), P(1.5f, 0.14f, 0.16f));
            }
        }

        // Nông trại (3 × 3): kho thóc nhỏ, ruộng luống, hàng rào.
        static void Farm(ProcMesh m, float hs, int level)
        {
            float bw = hs * 0.85f, bd = hs * 0.8f, bh = 0.9f + Math.Min(level, 12) * 0.03f;
            var bc = P(-hs * 0.45f, 0, -hs * 0.45f);
            m.Box("wall", bc + P(0, bh / 2, 0), P(bw, bh, bd));
            m.GableRoof("roof", "wall", bc + P(0, bh, 0), bw, bd, 0.6f, 0.12f);
            RoofDetails(m, bc + P(0, bh, 0), bw, bd, 0.6f, 0.12f);
            SideWindows(m, bc, bw, bd, bh * 0.60f, Math.Min(0.25f, bd * 0.36f));
            m.Box("door", bc + P(0, 0.3f, bd / 2 + 0.02f), P(0.35f, 0.6f, 0.05f));
            // Ruộng: đất + 3 luống cây (cao dần theo cấp).
            var field = P(hs * 0.35f, 0, hs * 0.3f);
            m.Box("wood", field + P(0, 0.05f, 0), P(hs * 1.1f, 0.1f, hs * 1.1f));
            int rows = 3;
            for (int r = 0; r < rows; r++)
            {
                float z = field.Z - hs * 0.4f + r * hs * 0.4f;
                // Dark furrows distinguish each crop row without new materials.
                m.Box("door", P(field.X, 0.105f, z), P(hs * 0.96f, 0.02f, hs * 0.22f));
                for (int c = 0; c < 4; c++)
                {
                    float x = field.X - hs * 0.42f + c * hs * 0.28f;
                    m.Cone(r == 1 ? "gold" : "crop", P(x, 0.12f, z), Math.Min(0.12f, hs * 0.14f), 0.35f + Math.Min(level, 10) * 0.01f, 5, null, c * 17);
                }
            }
            // Leave an entrance aligned with the shed door; the decorative
            // paving follows the empty strip beside the crop bed.
            float gate = bc.X, halfGate = hs * 0.20f;
            float fenceZ = hs;
            EntryPaving(m, gate, bc.Z + bd / 2 + 0.055f, hs - 0.04f, hs * 0.29f);
            foreach (float x in new[] { -hs, gate - halfGate, gate + halfGate, hs * 0.45f, hs })
                m.Box("wood", P(x, 0.2f, fenceZ), P(0.08f, 0.4f, 0.08f));
            float leftEnd = gate - halfGate, rightStart = gate + halfGate;
            m.Box("wood", P((-hs + leftEnd) / 2f, 0.3f, fenceZ), P(leftEnd + hs, 0.06f, 0.05f));
            m.Box("wood", P((rightStart + hs) / 2f, 0.3f, fenceZ), P(hs - rightStart, 0.06f, 0.05f));
        }

        // Xưởng gỗ (3 × 3): lán gỗ mái lệch, đống gỗ tròn, gốc cây có rìu.
        static void LumberMill(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.2f, d = hs * 0.9f, h = 1.1f + Math.Min(level, 12) * 0.03f;
            var c = P(0, 0, -hs * 0.3f);
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("wood", c + P(sx * w / 2, (h + (sz < 0 ? 0.35f : 0)) / 2, sz * d / 2), P(0.14f, h + (sz < 0 ? 0.35f : 0), 0.14f));
            m.Box("wall", c + P(0, h * 0.45f, -d / 2), P(w, h * 0.9f, 0.1f));
            // Mái lệch: tấm nghiêng từ sau cao xuống trước.
            m.Box("roof", c + P(0, h + 0.18f, 0), P(w + 0.3f, 0.1f, d + 0.4f), 0);
            // Đống gỗ: 3 + 2 + 1 khúc nằm ngang.
            var pile = P(hs * 0.2f, 0, hs * 0.55f);
            int[] rowsN = { 3, 2, 1 };
            for (int r = 0; r < rowsN.Length; r++)
            for (int i = 0; i < rowsN[r]; i++)
            {
                float x = pile.X + (i - (rowsN[r] - 1) / 2f) * 0.3f;
                float y = 0.14f + r * 0.25f;
                m.Segment("wood", P(x, y, pile.Z - 0.55f), P(x, y, pile.Z + 0.55f), 0.14f, 0.14f, 6);
            }
            m.Cylinder("wood", P(-hs * 0.6f, 0, hs * 0.55f), 0.25f, 0.35f, 7);
            m.Segment("metal", P(-hs * 0.6f, 0.35f, hs * 0.55f), P(-hs * 0.45f, 0.75f, hs * 0.55f), 0.03f, 0.03f, 4);
            m.Box("metal", P(-hs * 0.45f, 0.75f, hs * 0.55f), P(0.06f, 0.18f, 0.22f));
            if (level >= 5) m.Cylinder("leaf", P(hs * 0.75f, 0, -hs * 0.75f), 0.12f, 0.6f, 6);
        }

        // Mỏ đá (3 × 3): đống đá góc cạnh, giàn gỗ, xe goòng.
        static void Quarry(ProcMesh m, float hs, int level)
        {
            var rocks = new (float x, float z, float s)[] { (-0.4f, -0.4f, 0.75f), (0.45f, -0.3f, 0.6f), (-0.05f, 0.1f, 0.5f), (-0.6f, 0.35f, 0.4f) };
            int n = Math.Min(rocks.Length, 2 + level / 3);
            for (int i = 0; i < n; i++)
            {
                var r = rocks[i];
                m.Ellipsoid("stone", P(r.x * hs, r.s * 0.55f, r.z * hs), P(r.s, r.s * 0.8f, r.s * 0.9f), 6, 3, i * 37);
            }
            // Giàn gỗ chữ A.
            m.Segment("wood", P(hs * 0.55f, 0, hs * 0.2f), P(hs * 0.55f, 1.6f, hs * 0.5f), 0.06f, 0.06f, 5);
            m.Segment("wood", P(hs * 0.55f, 0, hs * 0.8f), P(hs * 0.55f, 1.6f, hs * 0.5f), 0.06f, 0.06f, 5);
            m.Segment("metal", P(hs * 0.55f, 1.6f, hs * 0.5f), P(hs * 0.55f, 0.7f, hs * 0.5f), 0.015f, 0.015f, 4);
            m.Box("stone", P(hs * 0.55f, 0.6f, hs * 0.5f), P(0.25f, 0.2f, 0.25f));
            Cart(m, P(-hs * 0.3f, 0, hs * 0.6f), "stone");
        }

        // Mỏ vàng (3 × 3): đồi đá có cửa hầm khung gỗ, ray, xe goòng chở vàng.
        static void GoldMine(ProcMesh m, float hs, int level)
        {
            float mh = 0.75f + Math.Min(level, 12) * 0.03f;
            m.Segment("stone", P(0, 0, -hs * 0.25f), P(0, 0.3f, -hs * 0.25f), hs * 0.98f, hs * 0.9f, 8);
            m.Ellipsoid("stone", P(0, 0.3f + mh * 0.6f, -hs * 0.25f), P(hs * 0.9f, mh, hs * 0.72f), 8, 4);
            var door = P(0, 0, hs * 0.38f);
            m.Box("door", door + P(0, 0.45f, 0), P(0.7f, 0.9f, 0.1f));
            m.Box("wood", door + P(-0.4f, 0.5f, 0.05f), P(0.12f, 1.0f, 0.14f));
            m.Box("wood", door + P(0.4f, 0.5f, 0.05f), P(0.12f, 1.0f, 0.14f));
            m.Box("wood", door + P(0, 1.02f, 0.05f), P(1.0f, 0.14f, 0.16f));
            // Ray hai thanh ra phía trước.
            m.Box("metal", P(-0.18f, 0.03f, hs * 0.75f), P(0.05f, 0.05f, hs * 0.9f));
            m.Box("metal", P(0.18f, 0.03f, hs * 0.75f), P(0.05f, 0.05f, hs * 0.9f));
            Cart(m, P(0, 0, hs * 0.85f), "gold");
            for (int i = 0; i < 3; i++)
                m.Ellipsoid("gold", P(-hs * 0.7f + i * 0.2f, 0.08f, hs * 0.7f), P(0.1f, 0.08f, 0.1f), 5, 3, i * 40);
        }

        static void Cart(ProcMesh m, V3 at, string loadKey)
        {
            m.Box("wood", at + P(0, 0.32f, 0), P(0.5f, 0.28f, 0.7f));
            m.Ellipsoid(loadKey, at + P(0, 0.48f, 0), P(0.22f, 0.12f, 0.3f), 6, 3);
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Segment("metal", at + P(sx * 0.28f, 0.13f, sz * 0.22f), at + P(sx * 0.34f, 0.13f, sz * 0.22f), 0.12f, 0.12f, 6);
        }

        // Kho (3 × 3): nhà kho rộng mái bốn dốc, thùng gỗ và thùng tròn; cấp 5+ thêm chồng thùng.
        static void Warehouse(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.6f, d = hs * 1.1f, h = 1.2f + Math.Min(level, 12) * 0.04f;
            var c = P(0, 0, -hs * 0.2f);
            m.Box("wall", c + P(0, h / 2, 0), P(w, h, d));
            m.Box("trim", c + P(0, h * 0.5f, d / 2 + 0.03f), P(w + 0.06f, 0.1f, 0.06f));
            m.Box("door", c + P(0, 0.42f, d / 2 + 0.02f), P(0.8f, 0.84f, 0.06f));
            m.Box("trim", c + P(0, 0.42f, d / 2 + 0.05f), P(0.06f, 0.84f, 0.04f));
            m.GableRoof("roof", "wall", c + P(0, h, 0), w, d, 0.7f, 0.18f);
            var crate = P(-hs * 0.55f, 0, hs * 0.65f);
            m.Box("wood", crate + P(0, 0.2f, 0), P(0.4f, 0.4f, 0.4f), 12);
            m.Box("wood", crate + P(0.45f, 0.17f, 0.05f), P(0.34f, 0.34f, 0.34f), -8);
            if (level >= 5) m.Box("wood", crate + P(0.15f, 0.55f, 0), P(0.32f, 0.3f, 0.32f), 25);
            m.Cylinder("trim", P(hs * 0.6f, 0, hs * 0.65f), 0.18f, 0.45f, 8);
            m.Cylinder("metal", P(hs * 0.6f, 0.3f, hs * 0.65f), 0.19f, 0.05f, 8);
        }

        // Công trình chưa có mẫu riêng: nhà nhỏ mái hai dốc.
        static void Cottage(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.4f, d = hs * 1.2f, h = 1.0f + Math.Min(level, 12) * 0.03f;
            m.Box("wall", P(0, h / 2, 0), P(w, h, d));
            m.GableRoof("roof", "wall", P(0, h, 0), w, d, 0.7f, 0.15f);
            m.Box("door", P(0, 0.32f, d / 2 + 0.02f), P(0.36f, 0.64f, 0.05f));
        }
    }
}
