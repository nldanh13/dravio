using System;
using System.Globalization;

namespace Dravio.Core.Text
{
    public enum NumberStyle
    {
        /// <summary>HUD C-03: &lt; 10.000 đủ số; ≥ 10.000 rút gọn K; ≥ 1.000.000 rút gọn M (làm tròn xuống).</summary>
        Hud,
        /// <summary>Danh sách, giá, sổ tài nguyên: luôn đủ số, nhóm nghìn.</summary>
        Full,
        /// <summary>Số lượng vật phẩm: "×" + số, ≥ 10.000 rút gọn như HUD.</summary>
        Quantity,
    }

    /// <summary>
    /// Hàm định dạng duy nhất theo H08 §1. Mọi màn gọi Fmt, không tự định dạng.
    /// </summary>
    public static class Fmt
    {
        static NumberFormatInfo Nfi(Lang lang)
        {
            var nfi = new NumberFormatInfo();
            if (lang == Lang.Vi)
            {
                nfi.NumberGroupSeparator = ".";
                nfi.NumberDecimalSeparator = ",";
            }
            else
            {
                nfi.NumberGroupSeparator = ",";
                nfi.NumberDecimalSeparator = ".";
            }
            nfi.NegativeSign = "-";
            return nfi;
        }

        public static string Number(long value, NumberStyle style, Lang lang)
        {
            switch (style)
            {
                case NumberStyle.Full:
                    return value.ToString("#,0", Nfi(lang));
                case NumberStyle.Quantity:
                    return "×" + Compact(value, lang);
                default:
                    return Compact(value, lang);
            }
        }

        static string Compact(long value, Lang lang)
        {
            long abs = Math.Abs(value);
            string sign = value < 0 ? "-" : "";
            if (abs < 10_000)
                return value.ToString("#,0", Nfi(lang));
            long unit = abs >= 1_000_000 ? 1_000_000 : 1_000;
            string suffix = unit == 1_000_000 ? "M" : "K";
            // Làm tròn xuống tới một chữ số thập phân: 12.499 → 12,4K; 9.999.999 → 9,9M.
            long tenths = abs / (unit / 10);
            long whole = tenths / 10;
            long frac = tenths % 10;
            var nfi = Nfi(lang);
            string body = whole.ToString("#,0", nfi);
            if (frac != 0)
                body += nfi.NumberDecimalSeparator + frac.ToString(CultureInfo.InvariantCulture);
            return sign + body + suffix;
        }

        /// <summary>Phần trăm: số nguyên nếu tròn, không thì một chữ số thập phân (H08 §1.1).</summary>
        public static string Percent(double value, Lang lang)
        {
            double rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
            var nfi = Nfi(lang);
            string s = Math.Abs(rounded % 1) < 1e-9
                ? ((long)rounded).ToString(CultureInfo.InvariantCulture)
                : rounded.ToString("0.0", nfi);
            return s + "%";
        }

        /// <summary>
        /// Đếm ngược C-13: ≥ 1 ngày "1n 4g"; ≥ 1 giờ "4g 12p"; &lt; 1 giờ "12:05". Âm coi như 0.
        /// </summary>
        public static string Countdown(long seconds, Lang lang)
        {
            if (seconds < 0) seconds = 0;
            long d = seconds / 86_400;
            long h = seconds % 86_400 / 3_600;
            long m = seconds % 3_600 / 60;
            long s = seconds % 60;
            bool vi = lang == Lang.Vi;
            if (d > 0)
                return vi ? $"{d}n {h}g" : $"{d}d {h}h";
            if (h > 0)
                return vi ? $"{h}g {m}p" : $"{h}h {m}m";
            return $"{m:00}:{s:00}";
        }

        /// <summary>Thời lượng của một việc chưa bắt đầu (giá nâng cấp): "2g 30p", "5p", "45s".</summary>
        public static string Duration(long seconds, Lang lang)
        {
            if (seconds <= 0) return lang == Lang.Vi ? "Ngay" : "Instant";
            if (seconds >= 3_600) return Countdown(seconds, lang);
            long m = seconds / 60, s = seconds % 60;
            if (m == 0) return $"{s}s";
            string unit = lang == Lang.Vi ? "p" : "m";
            return s == 0 ? $"{m}{unit}" : $"{m}{unit} {s}s";
        }

        /// <summary>Giờ đồng hồ 24 giờ, giờ máy người chơi (H08 §1.2).</summary>
        public static string ClockTime(DateTime local)
        {
            return local.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
