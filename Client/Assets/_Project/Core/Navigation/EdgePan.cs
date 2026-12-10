using System;

namespace Dravio.Core.Navigation
{
    /// <summary>
    /// Tự trượt camera khi kéo công trình sát mép màn (S24 §2.3): ngón trong dải 32 dp sát mép thì camera trượt
    /// 200 dp/giây về phía mép đó. Tốc độ tăng dần theo độ sâu vào dải để không giật khi vừa chạm dải.
    /// Thuần toán, không phụ thuộc Unity; đơn vị điểm ảnh màn hình, gốc ở góc dưới trái.
    /// </summary>
    public static class EdgePan
    {
        public const float EdgeDp = 32f;
        public const float SpeedDpPerSecond = 200f;
        /// <summary>Phần dải (tính từ mép trong) mà tốc độ tăng từ 0 lên tối đa.</summary>
        public const float RampFraction = 0.5f;

        /// <summary>
        /// Vận tốc trượt (px/giây) cho ngón ở (<paramref name="x"/>, <paramref name="y"/>) trên màn
        /// <paramref name="width"/> × <paramref name="height"/>. Dương = camera đi về phải/lên trên. (0, 0) khi ngoài dải.
        /// </summary>
        public static (float vx, float vy) Velocity(float x, float y, float width, float height, float dpToPx)
        {
            if (width <= 0f || height <= 0f || dpToPx <= 0f) return (0f, 0f);
            float edge = EdgeDp * dpToPx;
            float speed = SpeedDpPerSecond * dpToPx;
            return (Axis(x, width, edge) * speed, Axis(y, height, edge) * speed);
        }

        /// <summary>-1..1 trên một trục: âm khi sát mép đầu (trái/dưới), dương khi sát mép cuối (phải/trên).</summary>
        static float Axis(float p, float size, float edge)
        {
            // Màn quá hẹp: hai dải chồng nhau thì không tự trượt.
            if (edge * 2f >= size) return 0f;
            if (p < edge) return -Ramp((edge - Math.Max(p, 0f)) / edge);
            if (p > size - edge) return Ramp((Math.Min(p, size) - (size - edge)) / edge);
            return 0f;
        }

        static float Ramp(float depth01)
        {
            float k = depth01 / RampFraction;
            return k >= 1f ? 1f : k <= 0f ? 0f : k;
        }
    }
}
