using System;
using System.Collections.Generic;
using System.Globalization;

namespace WingsToLight.Core.Text
{
    public enum TextDirection
    {
        Ltr,
        Rtl,
    }

    /// <summary>Released: có gói UI kèm app. Candidate: chỉ hồ sơ định dạng, chưa có bản dịch nên không hiện nút chọn.</summary>
    public enum LocaleStatus
    {
        Released,
        Candidate,
    }

    /// <summary>
    /// Hồ sơ trình bày của một locale (L10N 1.0 §2, §5). Tách khỏi <see cref="Lang"/> để số, tiền tệ và chiều chữ
    /// không bị khóa vào hai bộ chữ vi/en. Locale chỉ là cấu hình trình bày: không đổi region, giờ UTC, tuổi hay quyền.
    /// Ký hiệu số lấy theo CLDR cho locale đó; giá tiền thật luôn là chuỗi nền tảng đưa sang (<see cref="Fmt.StorePrice"/>).
    /// </summary>
    public sealed class LocaleProfile
    {
        public readonly string Tag, NativeName, Script, Wave;
        public readonly TextDirection Direction;
        public readonly LocaleStatus Status;
        public readonly string GroupSeparator, DecimalSeparator;
        /// <summary>Cỡ nhóm chữ số từ phải sang: {3} là 1,234,567; {3, 2} là 12,34,567 (hi-IN).</summary>
        public readonly int[] GroupSizes;
        /// <summary>Mười chữ số 0–9 của hệ chữ số bản địa; null dùng chữ số ASCII.</summary>
        public readonly string NativeDigits;
        /// <summary>Bộ chữ UI dùng tạm khi locale chưa có gói riêng. Chỉ hai bộ vi/en đang tồn tại.</summary>
        public readonly Lang UiLang;

        internal LocaleProfile(string tag, string nativeName, string script, TextDirection direction, string wave,
            LocaleStatus status, string group, string dec, int[] groupSizes = null, string nativeDigits = null)
        {
            Tag = tag;
            NativeName = nativeName;
            Script = script;
            Direction = direction;
            Wave = wave;
            Status = status;
            GroupSeparator = group;
            DecimalSeparator = dec;
            GroupSizes = groupSizes ?? new[] { 3 };
            NativeDigits = nativeDigits;
            UiLang = tag == "vi-VN" ? Lang.Vi : Lang.En;
        }

        public bool IsRtl => Direction == TextDirection.Rtl;
        public bool IsReleased => Status == LocaleStatus.Released;

        internal NumberFormatInfo NumberFormat()
        {
            return new NumberFormatInfo
            {
                NumberGroupSeparator = GroupSeparator,
                NumberDecimalSeparator = DecimalSeparator,
                NumberGroupSizes = (int[])GroupSizes.Clone(),
                NegativeSign = "-",
            };
        }

        /// <summary>Thay chữ số ASCII bằng chữ số bản địa nếu locale dùng hệ khác. Không đụng chữ khác.</summary>
        public string LocalizeDigits(string ascii)
        {
            if (NativeDigits == null || string.IsNullOrEmpty(ascii)) return ascii;
            var chars = ascii.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (chars[i] >= '0' && chars[i] <= '9')
                    chars[i] = NativeDigits[chars[i] - '0'];
            return new string(chars);
        }
    }

    /// <summary>
    /// Danh mục 18 locale của L10N 1.0 §2 và luật chuẩn hóa tag hệ điều hành ở §5.
    /// Chỉ vi-VN và en-US là Released; mọi locale khác giải về en-US cho tới khi có gói đã duyệt.
    /// </summary>
    public static class Locales
    {
        const string ArabicIndicDigits = "٠١٢٣٤٥٦٧٨٩";
        const string NarrowNbsp = "\u202F";

        static readonly LocaleProfile[] Table =
        {
            new LocaleProfile("vi-VN", "Tiếng Việt", "Latn", TextDirection.Ltr, "A", LocaleStatus.Released, ".", ","),
            new LocaleProfile("en-US", "English", "Latn", TextDirection.Ltr, "A", LocaleStatus.Released, ",", "."),
            new LocaleProfile("pt-BR", "Português (Brasil)", "Latn", TextDirection.Ltr, "B", LocaleStatus.Candidate, ".", ","),
            new LocaleProfile("tr-TR", "Türkçe", "Latn", TextDirection.Ltr, "B", LocaleStatus.Candidate, ".", ","),
            new LocaleProfile("es-419", "Español (Latinoamérica)", "Latn", TextDirection.Ltr, "B", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("id-ID", "Bahasa Indonesia", "Latn", TextDirection.Ltr, "B", LocaleStatus.Candidate, ".", ","),
            new LocaleProfile("th-TH", "ไทย", "Thai", TextDirection.Ltr, "B", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("ms-MY", "Bahasa Melayu", "Latn", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("fil-PH", "Filipino", "Latn", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("es-ES", "Español (España)", "Latn", TextDirection.Ltr, "C", LocaleStatus.Candidate, ".", ","),
            new LocaleProfile("fr-FR", "Français", "Latn", TextDirection.Ltr, "C", LocaleStatus.Candidate, NarrowNbsp, ","),
            new LocaleProfile("de-DE", "Deutsch", "Latn", TextDirection.Ltr, "C", LocaleStatus.Candidate, ".", ","),
            new LocaleProfile("ja-JP", "日本語", "Jpan", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("ko-KR", "한국어", "Kore", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("zh-Hans", "简体中文", "Hans", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            new LocaleProfile("zh-Hant", "繁體中文", "Hant", TextDirection.Ltr, "C", LocaleStatus.Candidate, ",", "."),
            // CLDR "ar" mặc định chữ số Ả Rập–Ấn; chọn chữ số Latin cho vùng Vịnh là quyết định LQA riêng (INTERNATIONAL-MARKETS-V1 §3).
            new LocaleProfile("ar", "العربية", "Arab", TextDirection.Rtl, "D", LocaleStatus.Candidate, "٬", "٫", null, ArabicIndicDigits),
            new LocaleProfile("hi-IN", "हिन्दी", "Deva", TextDirection.Ltr, "D", LocaleStatus.Candidate, ",", ".", new[] { 3, 2 }),
        };

        static readonly Dictionary<string, LocaleProfile> ByTag = BuildIndex();

        static Dictionary<string, LocaleProfile> BuildIndex()
        {
            var d = new Dictionary<string, LocaleProfile>(StringComparer.Ordinal);
            foreach (var p in Table) d.Add(p.Tag, p);
            return d;
        }

        public static IReadOnlyList<LocaleProfile> All => Table;
        public static LocaleProfile ViVN => ByTag["vi-VN"];
        public static LocaleProfile EnUS => ByTag["en-US"];
        public static LocaleProfile Fallback => EnUS;

        public static LocaleProfile For(Lang lang) => lang == Lang.Vi ? ViVN : EnUS;

        public static LocaleProfile Find(string canonicalTag)
            => canonicalTag != null && ByTag.TryGetValue(canonicalTag, out var p) ? p : null;

        /// <summary>
        /// Chuẩn hóa tag hệ điều hành (BCP 47, chấp nhận "_" và chữ hoa thường lẫn lộn) về một tag trong danh mục, hoặc null.
        /// Script ghi rõ thắng vùng (zh-Hant-CN là zh-Hant). Không đồng nhất pt-PT với pt-BR, không tự đổi giữa hai script chữ Hoa.
        /// </summary>
        public static string Canonicalize(string osTag)
        {
            if (string.IsNullOrWhiteSpace(osTag)) return null;
            var parts = osTag.Trim().Replace('_', '-').Split('-');
            string lang = parts[0].ToLowerInvariant();
            string script = null, region = null;
            for (int i = 1; i < parts.Length; i++)
            {
                var p = parts[i];
                if (p.Length == 4 && script == null && region == null && IsAlpha(p)) script = p.Substring(0, 1).ToUpperInvariant() + p.Substring(1).ToLowerInvariant();
                else if ((p.Length == 2 && IsAlpha(p)) || (p.Length == 3 && IsDigits(p))) { if (region == null) region = p.ToUpperInvariant(); }
            }
            switch (lang)
            {
                case "vi": return "vi-VN";
                case "en": return "en-US";
                case "pt": return region == "BR" ? "pt-BR" : null;
                case "es":
                    if (region == "ES") return "es-ES";
                    return region != null ? "es-419" : null;
                case "zh":
                    if (script == "Hans") return "zh-Hans";
                    if (script == "Hant") return "zh-Hant";
                    if (region == "CN" || region == "SG") return "zh-Hans";
                    if (region == "TW" || region == "HK" || region == "MO") return "zh-Hant";
                    return null;
                case "tr": return "tr-TR";
                case "id":
                case "in": return "id-ID";
                case "th": return "th-TH";
                case "ms": return "ms-MY";
                case "fil":
                case "tl": return "fil-PH";
                case "fr": return "fr-FR";
                case "de": return "de-DE";
                case "ja": return "ja-JP";
                case "ko": return "ko-KR";
                case "ar": return "ar";
                case "hi": return "hi-IN";
                default: return null;
            }
        }

        /// <summary>Locale dùng khi mở app: chỉ locale đã phát hành; không khớp hoặc còn ứng viên thì về en-US (L10N §3, L01).</summary>
        public static LocaleProfile Resolve(string osTag)
        {
            var p = Find(Canonicalize(osTag));
            return p != null && p.IsReleased ? p : Fallback;
        }

        static bool IsAlpha(string s)
        {
            foreach (var c in s)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))) return false;
            return true;
        }

        static bool IsDigits(string s)
        {
            foreach (var c in s)
                if (c < '0' || c > '9') return false;
            return true;
        }
    }
}
