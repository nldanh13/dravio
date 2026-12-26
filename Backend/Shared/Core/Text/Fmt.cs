using System;
using System.Globalization;

namespace WingsToLight.Core.Text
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
        static NumberFormatInfo Nfi(Lang lang) => Locales.For(lang).NumberFormat();

        public static string Number(long value, NumberStyle style, Lang lang) => Number(value, style, Locales.For(lang));

        /// <summary>
        /// Định dạng theo hồ sơ locale (ký hiệu nhóm/thập phân, cỡ nhóm, chữ số bản địa), độc lập với bộ chữ UI.
        /// Quy ước rút gọn K/M giữ nguyên ở mọi locale (L10N §5); 万/億 là đề xuất riêng.
        /// </summary>
        public static string Number(long value, NumberStyle style, LocaleProfile locale)
        {
            var nfi = locale.NumberFormat();
            string s;
            switch (style)
            {
                case NumberStyle.Full:
                    s = value.ToString("#,0", nfi);
                    break;
                case NumberStyle.Quantity:
                    s = "×" + Compact(value, nfi);
                    break;
                default:
                    s = Compact(value, nfi);
                    break;
            }
            return locale.LocalizeDigits(s);
        }

        static string Compact(long value, NumberFormatInfo nfi)
        {
            if (value > -10_000 && value < 10_000)
                return value.ToString("#,0", nfi);
            string sign = value < 0 ? "-" : "";
            long unit = value <= -1_000_000 || value >= 1_000_000 ? 1_000_000 : 1_000;
            string suffix = unit == 1_000_000 ? "M" : "K";
            // Divide first: taking Math.Abs of long.MinValue directly would overflow.
            // Truncate to one decimal: 12.499 → 12,4K; 9.999.999 → 9,9M.
            long tenths = Math.Abs(value / (unit / 10));
            long whole = tenths / 10;
            long frac = tenths % 10;
            string body = whole.ToString("#,0", nfi);
            if (frac != 0)
                body += nfi.NumberDecimalSeparator + frac.ToString(CultureInfo.InvariantCulture);
            return sign + body + suffix;
        }

        /// <summary>
        /// Giá tiền thật: chỉ hiển thị chuỗi nền tảng (Google Play/App Store) đã bản địa hóa, không tự tính, đổi tỷ giá
        /// hay parse lại (L10N §5). Bọc cô lập hai chiều để ký hiệu tiền không bị đảo vị trí trong câu RTL.
        /// Null hoặc rỗng trả null: nơi gọi phải chặn nút mua thay vì hiện giá đoán.
        /// </summary>
        public static string StorePrice(string platformLocalizedPrice)
        {
            if (string.IsNullOrWhiteSpace(platformLocalizedPrice)) return null;
            return Bidi.Isolate(platformLocalizedPrice.Trim());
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
