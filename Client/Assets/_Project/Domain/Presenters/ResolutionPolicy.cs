using System;

namespace Dravio.Domain.Presenters
{
    /// <summary>
    /// Chọn tỷ lệ độ phân giải cho riêng camera thế giới (AN09 AN-D09, UX10: hạ độ phân giải trước khi hạ hiệu ứng
    /// hay animation). UI Canvas luôn 100% vì vẽ Screen Space Overlay. Mỗi bước nhỏ, cách nhau ≥ 10 s để mắt không
    /// thấy nhảy; chỉ tăng lại sau 20 s ổn định. Thuần logic để test được ngoài Unity.
    /// </summary>
    public sealed class ResolutionPolicy
    {
        public static readonly float[] Steps = { 1f, 0.9f, 0.85f, 0.75f };
        public const double StepGapSeconds = 10, RecoverSeconds = 20;
        /// <summary>Headroom nhiệt Android: 1,0 là ngưỡng máy tự hãm xung.</summary>
        public const float HotHeadroom = 0.9f, CoolHeadroom = 0.75f;

        int _step;
        double _lastChange = double.NegativeInfinity, _calmSince = double.NaN;

        public float Scale => Steps[_step];
        public int Step => _step;

        public void Suspend(double now)
        {
            _calmSince = double.NaN;
            _lastChange = now;
        }

        public void Reset()
        {
            _step = 0;
            _lastChange = double.NegativeInfinity;
            _calmSince = double.NaN;
        }

        /// <summary>
        /// Cập nhật mỗi giây. <paramref name="frameMs"/> là thời gian khung trung bình, <paramref name="targetMs"/> là
        /// ngân sách khung theo FPS mục tiêu, <paramref name="headroom"/> là NaN khi máy không báo nhiệt.
        /// Trả true nếu tỷ lệ đổi.
        /// </summary>
        public bool Tick(double now, double frameMs, double targetMs, float headroom, bool enabled)
        {
            if (!enabled) { bool changed = _step != 0; Reset(); return changed; }
            if (double.IsNaN(frameMs) || double.IsInfinity(frameMs) || frameMs <= 0 || targetMs <= 0) return false;
            bool hot = !float.IsNaN(headroom) && headroom >= HotHeadroom;
            bool slow = frameMs > targetMs * 1.15;
            bool calm = frameMs < targetMs * 1.05 && (float.IsNaN(headroom) || headroom < CoolHeadroom);
            if (!calm) _calmSince = double.NaN;
            else if (double.IsNaN(_calmSince)) _calmSince = now;
            if (now - _lastChange < StepGapSeconds) return false;
            if ((hot || slow) && _step < Steps.Length - 1) return Set(_step + 1, now);
            if (calm && _step > 0 && now - _calmSince >= RecoverSeconds)
            {
                _calmSince = now;
                return Set(_step - 1, now);
            }
            return false;
        }

        bool Set(int step, double now)
        {
            if (step == _step) return false;
            _step = Math.Max(0, Math.Min(Steps.Length - 1, step));
            _lastChange = now;
            return true;
        }
    }
}
