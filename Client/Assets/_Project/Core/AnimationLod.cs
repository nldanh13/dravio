using System;

namespace Dravio.Core
{
    /// <summary>
    /// Nhịp hoạt ảnh theo khoảng cách camera đảo. Gần (mặc định 64 m) chạy theo khung hình; kéo xa hơn
    /// <see cref="FarDistance"/> thì hạ xuống <see cref="FarRateHz"/> lần mỗi giây. Ngoài khung hình thì không
    /// cập nhật (Animator CullCompletely, rig thủ tục bỏ qua). Toàn cảnh (Overview) vốn đã dừng tư thế.
    /// </summary>
    public static class AnimationLod
    {
        public const float FarDistance = 110f;
        public const float FarRateHz = 15f;

        /// <summary>Khoảng cách camera đảo hiện tại; IslandCamera ghi mỗi khung. 0 = chưa có camera.</summary>
        static float _distance;
        static bool _far;
        public const float NearDistance = 100f;
        public static float CameraDistance
        {
            get => _distance;
            set
            {
                _distance = value;
                if (value <= NearDistance) _far = false;
                else if (value > FarDistance) _far = true;
            }
        }

        public static bool Far => _far;

        /// <summary>
        /// true khi đã đến nhịp cập nhật kế tiếp. <paramref name="next"/> là mốc riêng của từng đối tượng;
        /// mốc lệch theo <paramref name="phase"/> (0..1) để 40 con rồng không cùng cập nhật một khung.
        /// </summary>
        public static bool Due(ref double next, double now, float phase)
        {
            if (!Far) { next = 0; return true; }
            double step = 1.0 / FarRateHz;
            if (next <= 0) next = now + step * Math.Max(0, Math.Min(1, phase));
            if (now < next) return false;
            next += step;
            if (next <= now) next = now + step;
            return true;
        }
    }
}
