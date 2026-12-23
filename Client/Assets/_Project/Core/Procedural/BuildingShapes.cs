using System;

namespace Dravio.Core.Procedural
{
    /// <summary>
    /// Công trình low-poly dựng bằng code (PRODUCTION_PLAN §1: asset 3D stylized dựng procedural), thay khối màu giữ chỗ.
    /// Gốc ở tâm chân, mặt tiền hướng +z (lớp cảnh quay về phía camera). Chiếm trong ô footprint, chừa 0,25 m mỗi bên.
    /// Cấp cao thêm chi tiết (tầng, tháp, kho hàng) để thấy công trình lớn lên khi chưa có mô hình theo cấp.
    /// Mọi loại trong <c>buildings.json</c> (BLD_001–BLD_017) có mẫu riêng; loại lạ mới dùng nhà mặc định.
    /// Khóa màu: wall, roof, trim, door, window, stone, wood, straw, crop, leaf, gold, flag, metal, crystal, paving.
    /// </summary>
    public static class BuildingShapes
    {
        /// <summary>Mọi công trình trong <c>buildings.json</c> đều có mẫu riêng; thứ tự giữ các mẫu P1 cũ ở đầu.</summary>
        public static readonly string[] Types = {
            "BLD_001", "BLD_003", "BLD_004", "BLD_005", "BLD_006", "BLD_007", "BLD_008",
            "BLD_002", "BLD_009", "BLD_010", "BLD_011", "BLD_012", "BLD_013", "BLD_014", "BLD_015", "BLD_016", "BLD_017"
        };

        /// <summary>
        /// Màu mặc định (tường, mái) cho từng loại; skin ghi đè qua <c>color.world.wall.*</c> và <c>color.building.*</c>.
        /// Cảnh đảo, nhãn cấp và ảnh thu nhỏ dùng chung bảng này để cùng một công trình luôn cùng màu.
        /// </summary>
        public static bool TryPalette(string typeId, out string wall, out string roof)
        {
            switch (typeId)
            {
                case "BLD_001": wall = "#E8D3A8"; roof = "#C0563B"; return true; // Nhà chính
                case "BLD_002": wall = "#D9B98C"; roof = "#B5643A"; return true; // Nhà thợ xây
                case "BLD_003": wall = "#CFC4E6"; roof = "#7E5BB5"; return true; // Tổ rồng
                case "BLD_004": wall = "#E9DDB8"; roof = "#9CBF4E"; return true; // Nông trại
                case "BLD_005": wall = "#C99A67"; roof = "#6E4A2A"; return true; // Xưởng gỗ
                case "BLD_006": wall = "#B9C1C7"; roof = "#6F7A83"; return true; // Mỏ đá
                case "BLD_007": wall = "#E5D6A6"; roof = "#D9A93A"; return true; // Mỏ vàng
                case "BLD_008": wall = "#D7C9A9"; roof = "#4F7C93"; return true; // Kho
                case "BLD_009": wall = "#E6E0D0"; roof = "#3F6FB5"; return true; // Học viện
                case "BLD_010": wall = "#C4BBD6"; roof = "#8E6CCF"; return true; // Mỏ tinh thể
                case "BLD_011": wall = "#CFC8DD"; roof = "#6A4FA3"; return true; // Kho tinh thể
                case "BLD_012": wall = "#C99A67"; roof = "#7A4A2A"; return true; // Tháp canh
                case "BLD_013": wall = "#C3C7CC"; roof = "#4B5E8A"; return true; // Tháp hộ vệ
                case "BLD_014": wall = "#EFE6D2"; roof = "#3E9C7A"; return true; // Trạm hỗ trợ
                case "BLD_015": wall = "#D3C3A0"; roof = "#2E7FA8"; return true; // Bến viễn chinh
                case "BLD_016": wall = "#EBD9AE"; roof = "#D9803A"; return true; // Chợ
                case "BLD_017": wall = "#E2D2B0"; roof = "#8C3B4A"; return true; // Nhà liên minh
                default: wall = "#CCCCCC"; roof = "#888888"; return false;
            }
        }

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
                case "BLD_002": BuilderHut(m, hs, level); break;
                case "BLD_009": Academy(m, hs, level); break;
                case "BLD_010": CrystalMine(m, hs, level); break;
                case "BLD_011": CrystalVault(m, hs, level); break;
                case "BLD_012": Watchtower(m, hs, level); break;
                case "BLD_013": GuardTower(m, hs, level); break;
                case "BLD_014": SupportPost(m, hs, level); break;
                case "BLD_015": ExpeditionDock(m, hs, level); break;
                case "BLD_016": Market(m, hs, level); break;
                case "BLD_017": AllianceHall(m, hs, level); break;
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

        static float HallWall(int level) => 1.6f + Math.Min(level, 12) * 0.05f;

        /// <summary>Miệng ống khói Nhà chính trong hệ tọa độ mô hình (chưa xoay mặt tiền), để neo làn khói.</summary>
        public static V3 HallChimney(int footprint, int level)
        {
            float hs = Math.Max(0.5f, (footprint - 0.5f) / 2f);
            return P(hs * 1.5f * 0.28f, 0.3f + HallWall(Math.Max(1, level)) + 1.35f, -hs * 1.1f * 0.15f);
        }

        // Nhà chính (5 × 5): nền đá, nhà hai tầng mái hai dốc, ống khói, cửa vòm, cờ; cấp 3+ tháp canh, cấp 6+ tháp thứ hai.
        static void MainHall(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.5f, d = hs * 1.1f, wallH = HallWall(level);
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

        // ── Các công trình còn lại trong buildings.json ─────────────────────────
        // Kích thước luôn theo hs nên cùng một mẫu vừa ô 2 × 2 và 3 × 3.

        // Nhà thợ xây (2 × 2): nhà gỗ nhỏ, mái hiên che bàn mộc, đe, ván xếp; cấp 3+ ống khói, cấp 6+ thêm chồng ván.
        static void BuilderHut(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.05f, d = hs * 0.95f, h = 0.75f + Math.Min(level, 12) * 0.02f;
            var c = P(-hs * 0.22f, 0, -hs * 0.2f);
            m.Box("stone", c + P(0, 0.05f, 0), P(w + 0.12f, 0.1f, d + 0.12f));
            m.Box("wall", c + P(0, 0.1f + h / 2, 0), P(w, h, d));
            foreach (var sx in new[] { -1, 1 })
                m.Box("wood", c + P(sx * w / 2, 0.1f + h / 2, d / 2), P(0.08f, h, 0.08f));
            m.GableRoof("roof", "wall", c + P(0, 0.1f + h, 0), w, d, 0.5f, 0.1f);
            RoofDetails(m, c + P(0, 0.1f + h, 0), w, d, 0.5f, 0.1f);
            m.Box("door", c + P(-w * 0.18f, 0.1f + 0.27f, d / 2 + 0.02f), P(0.26f, 0.54f, 0.05f));
            m.Box("window", c + P(w * 0.24f, 0.1f + h * 0.62f, d / 2 + 0.02f), P(0.2f, 0.2f, 0.05f));
            m.Box("trim", c + P(w * 0.24f, 0.1f + h * 0.62f - 0.13f, d / 2 + 0.04f), P(0.28f, 0.05f, 0.06f));
            // Biển búa treo trên cửa: cán gỗ, đầu sắt.
            var sign = c + P(-w * 0.18f, 0.1f + h - 0.02f, d / 2 + 0.06f);
            m.Box("wood", sign, P(0.06f, 0.2f, 0.04f));
            m.Box("metal", sign + P(0, 0.1f, 0), P(0.18f, 0.07f, 0.06f));
            // Bàn mộc ngoài sân và đe sắt.
            var bench = P(hs * 0.48f, 0, hs * 0.1f);
            m.Box("wood", bench + P(0, 0.32f, 0), P(hs * 0.42f, 0.06f, hs * 0.7f));
            foreach (var sz in new[] { -1, 1 })
                m.Box("wood", bench + P(0, 0.15f, sz * hs * 0.28f), P(hs * 0.36f, 0.3f, 0.06f));
            m.Box("metal", P(-hs * 0.6f, 0.12f, hs * 0.62f), P(0.14f, 0.24f, 0.12f));
            m.Box("metal", P(-hs * 0.6f, 0.27f, hs * 0.62f), P(0.26f, 0.07f, 0.14f));
            // Ván xếp dọc theo mặt trước.
            for (int i = 0; i < 3; i++)
                m.Box("wood", P(hs * 0.12f, 0.04f + i * 0.07f, hs * 0.64f), P(hs * 0.7f, 0.06f, 0.14f), i * 4);
            if (level >= 3)
            {
                m.Box("stone", c + P(w * 0.3f, 0.1f + h + 0.38f, -d * 0.15f), P(0.16f, 0.5f, 0.16f));
                m.Box("stone", c + P(w * 0.3f, 0.1f + h + 0.64f, -d * 0.15f), P(0.22f, 0.05f, 0.22f));
            }
            if (level >= 6)
                for (int i = 0; i < 2; i++)
                    m.Box("wood", bench + P(0, 0.38f + i * 0.06f, 0), P(hs * 0.3f, 0.05f, hs * 0.55f), 6 - i * 10);
        }

        // Học viện (3 × 3): sảnh đá có hàng cột, mái vòm tròn, tháp sách; cấp 4+ đỉnh vòm vàng, cấp 7+ tháp quan sát.
        static void Academy(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.4f, d = hs * 1.0f, h = 1.1f + Math.Min(level, 12) * 0.04f;
            var c = P(0, 0, -hs * 0.18f);
            m.Box("stone", c + P(0, 0.08f, 0), P(w + 0.2f, 0.16f, d + 0.2f));
            m.Box("wall", c + P(0, 0.16f + h / 2, 0), P(w, h, d));
            m.Box("trim", c + P(0, 0.16f + h + 0.04f, 0), P(w + 0.1f, 0.08f, d + 0.1f));
            // Mái vòm giữa và trống vòm.
            float dome = Math.Min(w, d) * 0.42f;
            m.Cylinder("wall", c + P(0, 0.24f + h, 0), dome * 0.9f, 0.16f, 10);
            m.Ellipsoid("roof", c + P(0, 0.4f + h, 0), P(dome, dome * 0.85f, dome), 10, 4);
            // Hàng cột trước cửa và bậc thềm.
            for (int i = 0; i < 4; i++)
            {
                float x = -w * 0.36f + i * w * 0.24f;
                m.Cylinder("trim", c + P(x, 0.16f, d / 2 + 0.12f), 0.06f, h - 0.1f, 6);
            }
            m.Box("trim", c + P(0, 0.12f + h, d / 2 + 0.12f), P(w * 0.86f, 0.08f, 0.2f));
            m.Box("stone", c + P(0, 0.05f, d / 2 + 0.3f), P(w * 0.5f, 0.1f, 0.2f));
            m.Box("door", c + P(0, 0.16f + 0.3f, d / 2 + 0.02f), P(0.34f, 0.6f, 0.05f));
            Windows(m, w * 0.9f, 0.16f + h * 0.7f, c.Z + d / 2 + 0.02f, 4, 0.2f);
            // Chồng sách và cuộn giấy trên bục ngoài sân.
            var books = P(hs * 0.7f, 0, hs * 0.7f);
            m.Box("wood", books + P(0, 0.12f, 0), P(0.34f, 0.24f, 0.3f));
            m.Box("flag", books + P(0, 0.28f, 0), P(0.26f, 0.07f, 0.2f), 8);
            m.Box("crop", books + P(0, 0.35f, 0), P(0.24f, 0.07f, 0.18f), -6);
            m.Segment("trim", books + P(-0.1f, 0.42f, 0), books + P(0.1f, 0.42f, 0), 0.04f, 0.04f, 5);
            if (level >= 4) m.Cone("gold", c + P(0, 0.38f + h + dome * 0.82f, 0), 0.07f, 0.28f, 6);
            if (level >= 7)
            {
                var t = c + P(-w / 2 + 0.05f, 0, -d / 2 + 0.1f);
                m.Segment("stone", t, t + V3.Up * (h + 0.7f), 0.22f, 0.2f, 8);
                m.Cone("roof", t + V3.Up * (h + 0.7f), 0.3f, 0.5f, 8);
            }
        }

        // Mỏ tinh thể (3 × 3): đồi đá có tinh thể nhô lên, cửa hầm khung gỗ, xe goòng chở tinh thể; cấp cao thêm cụm tinh thể.
        static void CrystalMine(ProcMesh m, float hs, int level)
        {
            float mh = 0.7f + Math.Min(level, 12) * 0.03f;
            m.Segment("stone", P(0, 0, -hs * 0.28f), P(0, 0.28f, -hs * 0.28f), hs * 0.95f, hs * 0.86f, 8);
            m.Ellipsoid("stone", P(0, 0.28f + mh * 0.55f, -hs * 0.28f), P(hs * 0.86f, mh, hs * 0.68f), 8, 4, 20);
            var spires = new (float x, float z, float tilt, float hgt)[] {
                (-0.35f, -0.45f, -0.35f, 0.9f), (0.3f, -0.55f, 0.3f, 1.05f), (0.05f, -0.2f, 0.05f, 1.2f),
                (-0.6f, -0.1f, -0.5f, 0.7f), (0.6f, -0.15f, 0.55f, 0.75f), (-0.15f, -0.7f, -0.1f, 0.8f) };
            int n = Math.Min(spires.Length, 3 + level / 3);
            for (int i = 0; i < n; i++)
            {
                var s = spires[i];
                // Root each spire just below the mound surface so it reads from the camera.
                float u = s.x / 0.86f, v = (s.z + 0.28f) / 0.68f;
                float surface = 0.28f + mh * 0.55f + mh * (float)Math.Sqrt(Math.Max(0, 1 - u * u - v * v));
                var at = P(s.x * hs, surface - 0.08f, s.z * hs);
                m.Cone("crystal", at, 0.14f + 0.03f * (i % 2), s.hgt * 0.7f, 5, new V3(s.tilt, 1, 0.1f), i * 23);
            }
            var door = P(0, 0, hs * 0.32f);
            m.Box("door", door + P(0, 0.42f, 0), P(0.62f, 0.84f, 0.1f));
            foreach (var sx in new[] { -1, 1 })
                m.Box("wood", door + P(sx * 0.36f, 0.46f, 0.05f), P(0.1f, 0.92f, 0.12f));
            m.Box("wood", door + P(0, 0.94f, 0.05f), P(0.9f, 0.12f, 0.14f));
            m.Cone("crystal", door + P(0, 1.0f, 0.12f), 0.08f, 0.22f, 5);
            m.Box("metal", P(-0.16f, 0.03f, hs * 0.72f), P(0.04f, 0.05f, hs * 0.78f));
            m.Box("metal", P(0.16f, 0.03f, hs * 0.72f), P(0.04f, 0.05f, hs * 0.78f));
            Cart(m, P(0, 0, hs * 0.8f), "crystal");
            for (int i = 0; i < 3; i++)
                m.Cone("crystal", P(-hs * 0.72f + i * 0.17f, 0, hs * 0.72f), 0.07f, 0.16f + i * 0.04f, 5, null, i * 30);
        }

        // Kho tinh thể (2 × 2): hầm đá mái chóp, cửa bọc sắt, tinh thể trên đỉnh; cấp 5+ thêm hai trụ đèn tinh thể.
        static void CrystalVault(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.25f, d = hs * 1.1f, h = 0.8f + Math.Min(level, 12) * 0.03f;
            var c = P(0, 0, -hs * 0.12f);
            m.Box("stone", c + P(0, 0.06f, 0), P(w + 0.14f, 0.12f, d + 0.14f));
            m.Box("stone", c + P(0, 0.12f + h / 2, 0), P(w, h, d));
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("metal", c + P(sx * w / 2, 0.12f + h / 2, sz * d / 2), P(0.09f, h, 0.09f));
            m.Box("metal", c + P(0, 0.12f + h * 0.85f, d / 2 + 0.02f), P(w + 0.04f, 0.06f, 0.05f));
            m.Cone("roof", c + P(0, 0.12f + h, 0), Math.Max(w, d) * 0.72f, 0.5f, 4, null, 45);
            m.Cone("crystal", c + P(0, 0.12f + h + 0.42f, 0), 0.09f, 0.32f, 5);
            // Cửa sắt: tấm cửa, hai đai ngang và vòng khóa.
            m.Box("door", c + P(0, 0.12f + 0.3f, d / 2 + 0.02f), P(0.36f, 0.6f, 0.05f));
            foreach (var y in new[] { 0.22f, 0.5f })
                m.Box("metal", c + P(0, 0.12f + y, d / 2 + 0.05f), P(0.4f, 0.05f, 0.03f));
            m.Box("gold", c + P(0, 0.12f + 0.34f, d / 2 + 0.07f), P(0.07f, 0.07f, 0.03f));
            // Hai hộp tinh thể nhỏ cạnh cửa.
            m.Box("wood", P(-hs * 0.62f, 0.1f, hs * 0.66f), P(0.22f, 0.2f, 0.2f), 10);
            m.Cone("crystal", P(-hs * 0.62f, 0.2f, hs * 0.66f), 0.06f, 0.16f, 5);
            if (level >= 5)
                foreach (var sx in new[] { -1, 1 })
                {
                    var lamp = P(sx * (w / 2 + 0.05f), 0, c.Z + d / 2 + 0.22f);
                    m.Cylinder("stone", lamp, 0.05f, 0.42f, 6);
                    m.Ellipsoid("crystal", lamp + P(0, 0.5f, 0), P(0.06f, 0.09f, 0.06f), 5, 3);
                }
        }

        // Tháp canh (2 × 2): giàn bốn chân gỗ, sàn có lan can, mái chóp, thang và cờ; cấp cao tháp cao hơn.
        static void Watchtower(ProcMesh m, float hs, int level)
        {
            float top = 1.7f + Math.Min(level, 12) * 0.06f, r = hs * 0.62f;
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Segment("wood", P(sx * r, 0, sz * r), P(sx * r * 0.75f, top, sz * r * 0.75f), 0.06f, 0.05f, 5);
            // Giằng chéo hai mặt nhìn thấy.
            m.Segment("wood", P(-r, 0.2f, r), P(r * 0.82f, top * 0.55f, r * 0.82f), 0.025f, 0.025f, 4);
            m.Segment("wood", P(r, 0.2f, r), P(-r * 0.82f, top * 0.55f, r * 0.82f), 0.025f, 0.025f, 4);
            m.Segment("wood", P(r, 0.2f, -r), P(r * 0.82f, top * 0.55f, r * 0.82f), 0.025f, 0.025f, 4);
            float deck = r * 1.0f;
            m.Box("wood", P(0, top, 0), P(deck * 2, 0.08f, deck * 2));
            foreach (var sx in new[] { -1, 1 })
            {
                m.Box("trim", P(sx * deck, top + 0.18f, 0), P(0.05f, 0.05f, deck * 2));
                m.Box("trim", P(0, top + 0.18f, sx * deck), P(deck * 2, 0.05f, 0.05f));
                m.Box("wood", P(sx * deck, top + 0.1f, deck), P(0.05f, 0.2f, 0.05f));
                m.Box("wood", P(sx * deck, top + 0.1f, -deck), P(0.05f, 0.2f, 0.05f));
            }
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("wood", P(sx * deck * 0.85f, top + 0.42f, sz * deck * 0.85f), P(0.05f, 0.7f, 0.05f));
            m.Cone("roof", P(0, top + 0.76f, 0), deck * 1.35f, 0.55f, 4, null, 45);
            // Thang phía trước.
            foreach (var sx in new[] { -0.14f, 0.14f })
                m.Segment("wood", P(sx, 0, r + 0.22f), P(sx, top, r * 0.9f), 0.02f, 0.02f, 4);
            int rungs = 4 + Math.Min(level, 12) / 4;
            for (int i = 1; i <= rungs; i++)
            {
                float t = i / (float)(rungs + 1);
                m.Box("wood", P(0, top * t, r + 0.22f - (r * 0.1f + 0.22f) * t), P(0.3f, 0.025f, 0.03f));
            }
            m.Cylinder("trim", P(0, top + 1.25f, 0), 0.025f, 0.4f, 4);
            m.Sheet("flag", P(0.02f, top + 1.63f, 0), P(0.4f, top + 1.53f, 0), P(0.02f, top + 1.42f, 0));
        }

        // Tháp hộ vệ (3 × 3): tháp đá tròn có răng cưa, tinh thể hộ vệ trên đỉnh, tường thấp; cấp 4+ thêm cờ, cấp 8+ thêm tháp phụ.
        static void GuardTower(ProcMesh m, float hs, int level)
        {
            float h = 2.0f + Math.Min(level, 12) * 0.06f, r = hs * 0.46f;
            m.Segment("stone", P(0, 0, 0), P(0, 0.25f, 0), r * 1.3f, r * 1.2f, 10);
            m.Segment("stone", P(0, 0.25f, 0), P(0, h, 0), r, r * 0.9f, 10);
            m.Segment("trim", P(0, h * 0.45f, 0), P(0, h * 0.45f + 0.07f, 0), r * 0.98f, r * 0.98f, 10);
            m.Segment("stone", P(0, h, 0), P(0, h + 0.16f, 0), r * 1.12f, r * 1.12f, 10);
            for (int i = 0; i < 8; i++)
            {
                double a = 2 * Math.PI * i / 8;
                m.Box("stone", P((float)Math.Cos(a) * r * 1.02f, h + 0.26f, (float)Math.Sin(a) * r * 1.02f), P(0.16f, 0.2f, 0.16f), (float)(-a * 57.3));
            }
            m.Box("door", P(0, 0.25f + 0.32f, r * 0.92f), P(0.34f, 0.64f, 0.08f));
            m.Box("window", P(0, h * 0.7f, r * 0.88f), P(0.14f, 0.28f, 0.06f));
            // Tinh thể hộ vệ trên bệ.
            m.Cylinder("metal", P(0, h + 0.16f, 0), 0.12f, 0.12f, 6);
            m.Ellipsoid("crystal", P(0, h + 0.5f, 0), P(0.16f, 0.28f, 0.16f), 6, 4);
            // Tường thấp hình cung phía trước.
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                double a = Math.PI / 2 + i * 0.42;
                float R = hs * 0.9f;
                m.Box("stone", P((float)Math.Cos(a) * R, 0.17f, (float)Math.Sin(a) * R), P(0.36f, 0.34f, 0.18f), (float)(90 - a * 57.3));
            }
            if (level >= 4)
            {
                m.Cylinder("trim", P(-r * 0.6f, h + 0.16f, -r * 0.4f), 0.025f, 0.7f, 4);
                m.Sheet("flag", P(-r * 0.6f, h + 0.84f, -r * 0.4f), P(-r * 0.6f + 0.36f, h + 0.74f, -r * 0.4f), P(-r * 0.6f, h + 0.62f, -r * 0.4f));
            }
            if (level >= 8)
            {
                var t = P(hs * 0.72f, 0, -hs * 0.62f);
                m.Segment("stone", t, t + V3.Up * (h * 0.55f), 0.2f, 0.18f, 8);
                m.Cone("roof", t + V3.Up * (h * 0.55f), 0.28f, 0.4f, 8);
            }
        }

        // Trạm hỗ trợ (3 × 3): lều bạt hai mái, giếng nước, thùng và bao hàng; cấp 5+ thêm lều nhỏ.
        static void SupportPost(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.1f, d = hs * 0.95f, h = 0.85f + Math.Min(level, 12) * 0.03f;
            var c = P(-hs * 0.2f, 0, -hs * 0.25f);
            m.Box("paving", c + P(0, 0.03f, 0), P(w + 0.2f, 0.06f, d + 0.2f));
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("wood", c + P(sx * w / 2, 0.06f + h / 2, sz * d / 2), P(0.07f, h, 0.07f));
            m.Box("wall", c + P(0, 0.06f + h / 2, -d / 2), P(w, h, 0.05f));
            m.GableRoof("flag", "trim", c + P(0, 0.06f + h, 0), w, d, 0.55f, 0.12f);
            // Dải viền sáng dọc mái để nhìn từ xa.
            m.Box("trim", c + P(0, 0.06f + h + 0.56f, 0), P(0.1f, 0.06f, d + 0.3f));
            m.Box("wood", c + P(0, 0.06f + 0.24f, d * 0.2f), P(w * 0.7f, 0.06f, d * 0.35f));
            m.Box("trim", c + P(-w * 0.15f, 0.06f + 0.3f, d * 0.2f), P(0.2f, 0.06f, 0.14f));
            // Giếng tròn có trục kéo.
            var well = P(hs * 0.62f, 0, hs * 0.1f);
            m.Segment("stone", well, well + V3.Up * 0.32f, 0.24f, 0.24f, 8);
            m.Segment("door", well + P(0, 0.32f, 0), well + P(0, 0.33f, 0), 0.18f, 0.18f, 8);
            foreach (var sx in new[] { -1, 1 })
                m.Box("wood", well + P(sx * 0.22f, 0.5f, 0), P(0.05f, 0.4f, 0.05f));
            m.Segment("wood", well + P(-0.24f, 0.66f, 0), well + P(0.24f, 0.66f, 0), 0.03f, 0.03f, 4);
            m.GableRoof("roof", "roof", well + P(0, 0.7f, 0), 0.5f, 0.3f, 0.18f, 0.04f, 90);
            // Thùng và bao hàng phía trước.
            m.Cylinder("wood", P(-hs * 0.55f, 0, hs * 0.65f), 0.14f, 0.32f, 8);
            m.Cylinder("metal", P(-hs * 0.55f, 0.2f, hs * 0.65f), 0.145f, 0.04f, 8);
            m.Ellipsoid("straw", P(-hs * 0.15f, 0.12f, hs * 0.72f), P(0.16f, 0.12f, 0.13f), 6, 3, 15);
            m.Ellipsoid("straw", P(hs * 0.08f, 0.11f, hs * 0.7f), P(0.14f, 0.11f, 0.12f), 6, 3, -20);
            if (level >= 5)
            {
                var t = P(hs * 0.55f, 0, -hs * 0.62f);
                m.Cone("flag", t, 0.32f, 0.6f, 6);
                m.Cylinder("trim", t + P(0, 0.55f, 0), 0.02f, 0.2f, 4);
            }
        }

        // Bến viễn chinh (3 × 3): cầu tàu ván gỗ, cọc neo, thuyền nhỏ, cột biển chỉ đường; cấp 4+ có buồm, cấp 7+ thêm thuyền.
        static void ExpeditionDock(ProcMesh m, float hs, int level)
        {
            float deckY = 0.22f, len = hs * 1.9f, wid = hs * 0.7f;
            var c = P(-hs * 0.2f, 0, 0);
            int planks = 6;
            for (int i = 0; i < planks; i++)
            {
                float z = -len / 2 + (i + 0.5f) * len / planks;
                m.Box("wood", c + P(0, deckY, z), P(wid, 0.06f, len / planks * 0.9f), i % 2 == 0 ? 1.5f : -1.5f);
            }
            foreach (var sx in new[] { -1, 1 })
            foreach (var z in new[] { -len * 0.42f, 0f, len * 0.42f })
            {
                m.Cylinder("wood", c + P(sx * wid * 0.5f, 0, z), 0.06f, deckY + 0.18f, 6);
                m.Cylinder("trim", c + P(sx * wid * 0.5f, deckY + 0.18f, z), 0.065f, 0.03f, 6);
            }
            // Dây neo vắt giữa hai cọc.
            m.Segment("straw", c + P(wid * 0.5f, deckY + 0.14f, len * 0.42f), c + P(wid * 0.5f, deckY + 0.14f, 0), 0.015f, 0.015f, 4);
            // Thuyền nhỏ đậu cạnh cầu tàu.
            var boat = P(hs * 0.62f, 0, hs * 0.05f);
            Boat(m, boat, hs * 0.32f, hs * 0.95f, level >= 4);
            if (level >= 7) Boat(m, P(hs * 0.6f, 0, -hs * 0.8f), hs * 0.22f, hs * 0.55f, false);
            // Cột biển chỉ đường và thùng hàng viễn chinh.
            var post = c + P(-wid * 0.5f - 0.18f, 0, len * 0.35f);
            m.Cylinder("wood", post, 0.04f, 1.0f, 5);
            m.Box("trim", post + P(0.16f, 0.85f, 0), P(0.34f, 0.12f, 0.03f), -8);
            m.Box("trim", post + P(-0.12f, 0.66f, 0), P(0.28f, 0.1f, 0.03f), 10);
            m.Box("wood", c + P(-wid * 0.18f, deckY + 0.14f, -len * 0.3f), P(0.22f, 0.22f, 0.22f), 15);
            m.Box("gold", c + P(-wid * 0.18f, deckY + 0.26f, -len * 0.3f), P(0.24f, 0.03f, 0.05f), 15);
        }

        static void Boat(ProcMesh m, V3 at, float halfW, float halfL, bool sail)
        {
            m.Ellipsoid("wood", at + P(0, 0.12f, 0), P(halfW, 0.14f, halfL), 8, 3);
            m.Box("trim", at + P(0, 0.2f, 0), P(halfW * 1.4f, 0.04f, halfL * 1.4f));
            m.Box("door", at + P(0, 0.22f, halfL * 0.3f), P(halfW * 1.2f, 0.03f, 0.08f));
            if (!sail) return;
            m.Cylinder("wood", at + P(0, 0.2f, -halfL * 0.1f), 0.025f, 1.0f, 4);
            m.Sheet("trim", at + P(0.02f, 1.15f, -halfL * 0.1f), at + P(0.02f, 0.4f, halfL * 0.45f), at + P(0.02f, 0.4f, -halfL * 0.1f));
        }

        // Chợ (3 × 3): ba sạp mái bạt sọc, quầy có rau quả, vàng, thùng; cấp 5+ thêm cổng treo đèn lồng.
        static void Market(ProcMesh m, float hs, int level)
        {
            var stalls = new (float x, float z, float yaw, string goods)[] {
                (-hs * 0.5f, -hs * 0.45f, 0, "crop"), (hs * 0.5f, -hs * 0.45f, 0, "gold"), (0, hs * 0.2f, 0, "crystal") };
            float sw = hs * 0.82f, sd = hs * 0.55f, sh = 0.75f;
            foreach (var s in stalls)
            {
                var at = P(s.x, 0, s.z);
                m.Box("wood", at + P(0, 0.22f, sd * 0.2f), P(sw, 0.44f, sd * 0.4f));
                m.Box("trim", at + P(0, 0.45f, sd * 0.2f), P(sw + 0.04f, 0.04f, sd * 0.42f));
                foreach (var sx in new[] { -1, 1 })
                {
                    m.Box("wood", at + P(sx * sw / 2, sh / 2, sd * 0.42f), P(0.05f, sh, 0.05f));
                    m.Box("wood", at + P(sx * sw / 2, (sh + 0.2f) / 2, -sd * 0.42f), P(0.05f, sh + 0.2f, 0.05f));
                }
                // Mái bạt sọc: bốn dải xen màu, nghiêng từ sau ra trước.
                int strips = 4;
                for (int i = 0; i < strips; i++)
                {
                    float x0 = -sw / 2 - 0.06f + i * (sw + 0.12f) / strips, x1 = x0 + (sw + 0.12f) / strips;
                    string key = i % 2 == 0 ? "flag" : "trim";
                    V3 a = at + P(x0, sh + 0.25f, -sd * 0.5f), b = at + P(x1, sh + 0.25f, -sd * 0.5f);
                    V3 cc = at + P(x1, sh, sd * 0.55f), dd = at + P(x0, sh, sd * 0.55f);
                    m.Sheet(key, a, b, cc, dd);
                }
                // Hàng hóa trên quầy.
                for (int i = 0; i < 3; i++)
                {
                    var g = at + P(-sw * 0.3f + i * sw * 0.3f, 0.5f, sd * 0.2f);
                    if (s.goods == "crystal") m.Cone("crystal", g + P(0, -0.03f, 0), 0.06f, 0.16f, 5, null, i * 20);
                    else m.Ellipsoid(s.goods, g, P(0.07f, 0.05f, 0.07f), 6, 3, i * 30);
                }
            }
            m.Cylinder("wood", P(-hs * 0.72f, 0, hs * 0.7f), 0.13f, 0.3f, 8);
            m.Box("wood", P(hs * 0.7f, 0.12f, hs * 0.72f), P(0.24f, 0.24f, 0.24f), 18);
            m.Ellipsoid("crop", P(hs * 0.7f, 0.28f, hs * 0.72f), P(0.1f, 0.06f, 0.1f), 6, 3);
            EntryPaving(m, 0, hs * 0.52f, hs - 0.04f, hs * 0.4f);
            if (level >= 5)
            {
                foreach (var sx in new[] { -1, 1 })
                    m.Cylinder("wood", P(sx * hs * 0.36f, 0, hs * 0.82f), 0.05f, 1.15f, 6);
                m.Box("wood", P(0, 1.15f, hs * 0.82f), P(hs * 0.86f, 0.08f, 0.08f));
                foreach (var x in new[] { -hs * 0.18f, hs * 0.18f })
                    m.Ellipsoid("flag", P(x, 0.98f, hs * 0.82f), P(0.06f, 0.09f, 0.06f), 6, 3);
            }
        }

        // Nhà liên minh (3 × 3): sảnh rộng mái cao, khiên huy hiệu, hai cột cờ; cấp 4+ thêm mái hiên, cấp 8+ tháp chuông.
        static void AllianceHall(ProcMesh m, float hs, int level)
        {
            float w = hs * 1.45f, d = hs * 1.0f, h = 1.2f + Math.Min(level, 12) * 0.04f;
            var c = P(0, 0, -hs * 0.2f);
            m.Box("stone", c + P(0, 0.1f, 0), P(w + 0.2f, 0.2f, d + 0.2f));
            m.Box("wall", c + P(0, 0.2f + h / 2, 0), P(w, h, d));
            foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                m.Box("trim", c + P(sx * w / 2, 0.2f + h / 2, sz * d / 2), P(0.1f, h, 0.1f));
            m.GableRoof("roof", "wall", c + P(0, 0.2f + h, 0), w, d, 0.9f, 0.18f);
            RoofDetails(m, c + P(0, 0.2f + h, 0), w, d, 0.9f, 0.18f);
            m.Box("door", c + P(0, 0.2f + 0.34f, d / 2 + 0.02f), P(0.44f, 0.68f, 0.05f));
            Windows(m, w * 0.9f, 0.2f + h * 0.72f, c.Z + d / 2 + 0.02f, 2, 0.24f);
            SideWindows(m, c + P(0, 0.2f, 0), w, d, h * 0.62f, Math.Min(0.28f, d * 0.36f));
            // Khiên huy hiệu ở đầu hồi: nền gỗ, hai dải vàng chéo.
            var crest = c + P(0, 0.2f + h + 0.34f, d / 2 + 0.2f);
            float s = Math.Min(0.24f, w * 0.14f);
            m.Sheet("flag", crest + P(-s, s, 0), crest + P(s, s, 0), crest + P(s, -s * 0.3f, 0), crest + P(0, -s * 1.1f, 0), crest + P(-s, -s * 0.3f, 0));
            m.Sheet("gold", crest + P(-s * 0.15f, s * 0.9f, 0.01f), crest + P(s * 0.15f, s * 0.9f, 0.01f), crest + P(s * 0.15f, -s * 0.9f, 0.01f), crest + P(-s * 0.15f, -s * 0.9f, 0.01f));
            // Hai cột cờ trước sân.
            foreach (var sx in new[] { -1, 1 })
            {
                var pole = P(sx * hs * 0.75f, 0, hs * 0.72f);
                m.Cylinder("trim", pole, 0.035f, 1.9f, 5);
                m.Sheet("flag", pole + P(0, 1.86f, 0), pole + P(-sx * 0.5f, 1.72f, 0), pole + P(0, 1.52f, 0));
            }
            EntryPaving(m, 0, c.Z + d / 2 + 0.1f, hs - 0.04f, Math.Min(0.6f, hs * 0.45f));
            if (level >= 4)
                m.GableRoof("roof", "roof", c + P(0, 0.2f + 0.78f, d / 2 + 0.14f), 0.7f, 0.28f, 0.22f, 0.05f);
            if (level >= 8)
            {
                var t = c + P(w / 2 - 0.12f, 0, -d / 2 + 0.12f);
                m.Box("stone", t + P(0, (h + 0.9f) / 2, 0), P(0.36f, h + 0.9f, 0.36f));
                m.Box("window", t + P(0, h + 0.62f, 0.19f), P(0.16f, 0.22f, 0.04f));
                m.Cone("roof", t + P(0, h + 0.9f, 0), 0.32f, 0.45f, 4, null, 45);
            }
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
