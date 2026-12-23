using System;

namespace Dravio.Core
{
    /// <summary>
    /// Đặt lỗ sáng, bàn tay và câu nói của lớp hướng dẫn (S04 §4), không phụ thuộc Unity. Gốc ở góc dưới trái, đơn vị dp canvas.
    /// Câu nói không bao giờ đè lên lỗ sáng khi còn một phía đủ chỗ; bàn tay lật lên trên khi đích sát đáy.
    /// </summary>
    public static class CoachLayout
    {
        public const float Gap = 8;
        /// <summary>Nửa bề ngang bàn tay kể cả lúc rung; phần nhô ra khỏi lỗ sáng kể cả nhịp lên xuống.</summary>
        public const float HandHalf = 44, HandReach = 72, HandShift = 0.6f;

        public struct Box
        {
            public float XMin, YMin, XMax, YMax;
            public Box(float xMin, float yMin, float xMax, float yMax) { XMin = xMin; YMin = yMin; XMax = xMax; YMax = yMax; }
            public float Width => XMax - XMin;
            public float Height => YMax - YMin;
            public float CenterX => (XMin + XMax) / 2;
            public float CenterY => (YMin + YMax) / 2;
            public bool Contains(float x, float y) => x >= XMin && x <= XMax && y >= YMin && y <= YMax;
            public float Overlap(Box o) =>
                Math.Max(0, Math.Min(XMax, o.XMax) - Math.Max(XMin, o.XMin)) *
                Math.Max(0, Math.Min(YMax, o.YMax) - Math.Max(YMin, o.YMin));
            public static Box Around(float x, float y, float w, float h) => new Box(x - w / 2, y - h / 2, x + w / 2, y + h / 2);
        }

        public struct Result
        {
            public Box Bubble, Hand;
            /// <summary>Bàn tay nằm trên lỗ sáng và chỉ xuống.</summary>
            public bool HandAbove;
        }

        /// <summary>Đích nhìn thấy được và chạm trọn: tâm lỗ cách mép vùng an toàn ít nhất nửa ô chạm 48 dp.</summary>
        public static bool Reachable(Box safe, float x, float y) =>
            new Box(safe.XMin + 24, safe.YMin + 24, safe.XMax - 24, safe.YMax - 24).Contains(x, y);

        public static Result Place(Box safe, float x, float y, float hole, float bubbleW, float bubbleH)
        {
            float h = hole / 2;
            var r = new Result { HandAbove = y - h - HandReach < safe.YMin && y + h + HandReach <= safe.YMax };
            float hx = x + h * HandShift;
            r.Hand = r.HandAbove ? new Box(hx - HandHalf, y + h, hx + HandHalf, y + h + HandReach)
                : new Box(hx - HandHalf, y - h - HandReach, hx + HandHalf, y - h);

            float up = h + Gap + bubbleH / 2 + (r.HandAbove ? HandReach : 0);
            float down = h + Gap + bubbleH / 2 + (r.HandAbove ? 0 : HandReach);
            float side = h + Gap + bubbleW / 2;
            var ring = Box.Around(x, y, hole, hole);
            float best = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float bx = i == 2 ? x - side : i == 3 ? x + side : x;
                float by = i == 0 ? y + up : i == 1 ? y - down : y;
                var box = Box.Around(Clamp(bx, safe.XMin + Gap, safe.XMax - Gap, bubbleW), Clamp(by, safe.YMin + Gap, safe.YMax - Gap, bubbleH),
                    bubbleW, bubbleH);
                // Đè lỗ sáng tệ hơn đè bàn tay (bàn tay không nhận chạm).
                float cost = box.Overlap(ring) * 4 + box.Overlap(r.Hand);
                if (cost >= best) continue;
                best = cost;
                r.Bubble = box;
                if (cost <= 0) break;
            }
            return r;
        }

        static float Clamp(float center, float min, float max, float size) =>
            max - min <= size ? (min + max) / 2 : Math.Max(min + size / 2, Math.Min(max - size / 2, center));
    }
}
