using System;

namespace WingsToLight.Core
{
    public enum DayPhase { Day, Dusk, Night, Dawn }

    /// <summary>
    /// Chu kỳ ngày đêm toàn cầu (D06.48–49): 120 phút, đồng bộ theo giờ máy chủ, thiết bị chỉ tính hình ảnh.
    /// Độ dài pha theo <c>biology_rules.day_night_seconds</c>; chu kỳ bắt đầu ở giây Unix 0 để mọi máy cùng pha.
    /// <see cref="NightLevel"/> 0 = ngày, 1 = đêm, chuyển mượt trong hoàng hôn và bình minh.
    /// </summary>
    public sealed class DayNightCycle
    {
        public readonly int Day, Dusk, Night, Dawn;
        public int Length => Day + Dusk + Night + Dawn;

        public DayNightCycle(int day, int dusk, int night, int dawn)
        {
            if (day < 0 || dusk < 0 || night < 0 || dawn < 0 || day + dusk + night + dawn <= 0) throw new ArgumentException("day_night_seconds");
            Day = day; Dusk = dusk; Night = night; Dawn = dawn;
        }

        /// <summary>Giây trong chu kỳ hiện tại (0 … Length−1).</summary>
        public double Offset(double unixSeconds)
        {
            double t = unixSeconds % Length;
            return t < 0 ? t + Length : t;
        }

        public DayPhase Phase(double unixSeconds)
        {
            double t = Offset(unixSeconds);
            if (t < Day) return DayPhase.Day;
            if (t < Day + Dusk) return DayPhase.Dusk;
            if (t < Day + Dusk + Night) return DayPhase.Night;
            return DayPhase.Dawn;
        }

        /// <summary>Mức đêm 0 … 1 (smoothstep trong hoàng hôn/bình minh).</summary>
        public float NightLevel(double unixSeconds)
        {
            double t = Offset(unixSeconds);
            if (t < Day) return 0f;
            if (t < Day + Dusk) return Smooth((t - Day) / Math.Max(1, Dusk));
            if (t < Day + Dusk + Night) return 1f;
            return 1f - Smooth((t - Day - Dusk - Night) / Math.Max(1, Dawn));
        }

        /// <summary>Giây tới khi đổi pha tiếp theo.</summary>
        public double SecondsToNextPhase(double unixSeconds)
        {
            double t = Offset(unixSeconds);
            double[] ends = { Day, Day + Dusk, Day + Dusk + Night, Length };
            foreach (var e in ends) if (t < e) return e - t;
            return Length - t;
        }

        static float Smooth(double x)
        {
            x = Math.Max(0, Math.Min(1, x));
            return (float)(x * x * (3 - 2 * x));
        }
    }
}
