namespace WingsToLight.Core.Text
{
    /// <summary>Cạnh bố cục theo logic đọc: Start là đầu dòng (trái khi LTR, phải khi RTL).</summary>
    public enum LogicalEdge
    {
        Start,
        End,
    }

    public enum PhysicalEdge
    {
        Left,
        Right,
    }

    /// <summary>
    /// Phần không gian (spatial) của UI có được lật khi RTL hay không (L10N 1.0 §7).
    /// Menu, tab, chevron điều hướng và thứ tự cột lật theo chiều đọc; bản đồ tọa độ, cảnh 3D, thanh tiến trình trận,
    /// icon hướng gameplay và con số giữ nguyên vì lật sẽ sai nghĩa.
    /// </summary>
    public enum MirrorRole
    {
        Navigation,
        ReadingOrder,
        WorldSpace,
        GameplayDirection,
        Numeric,
    }

    /// <summary>
    /// Hỗ trợ văn bản hai chiều cho locale RTL (ar). Hàm thuần, không phụ thuộc renderer:
    /// cô lập chuỗi người chơi nhập và số trong câu, đổi cạnh logic sang cạnh vật lý, quyết định phần nào được lật.
    /// Tạo hình chữ Ả Rập (joining) vẫn là gate renderer riêng, chưa tuyên bố hỗ trợ.
    /// </summary>
    public static class Bidi
    {
        /// <summary>FIRST STRONG ISOLATE … POP DIRECTIONAL ISOLATE (Unicode UAX #9).</summary>
        public const char Fsi = '\u2068';
        /// <summary>LEFT-TO-RIGHT ISOLATE, dùng cho số, mã và giá đã định dạng LTR.</summary>
        public const char Lri = '\u2066';
        public const char Pdi = '\u2069';

        /// <summary>Cô lập tên người chơi/rồng tự đặt: hướng theo ký tự mạnh đầu tiên của chính nó, không kéo dấu câu xung quanh.</summary>
        public static string Isolate(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text.Length >= 2 && (text[0] == Fsi || text[0] == Lri) && text[text.Length - 1] == Pdi) return text;
            return Fsi + text + Pdi;
        }

        /// <summary>Cô lập một đoạn luôn đọc trái sang phải (mã người chơi, phiên bản, tọa độ) trong câu RTL.</summary>
        public static string IsolateLtr(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return Lri + text + Pdi;
        }

        /// <summary>Có ký tự viết phải sang trái (Hebrew, Arabic, Syriac, Thaana, NKo và các khối trình bày Ả Rập).</summary>
        public static bool ContainsRtl(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (var c in text)
            {
                if ((c >= '\u0590' && c <= '\u08FF') || (c >= '\uFB1D' && c <= '\uFDFF') || (c >= '\uFE70' && c <= '\uFEFF'))
                    return true;
            }
            return false;
        }

        public static PhysicalEdge Resolve(LogicalEdge edge, TextDirection direction)
        {
            bool start = edge == LogicalEdge.Start;
            return (start ^ direction == TextDirection.Rtl) ? PhysicalEdge.Left : PhysicalEdge.Right;
        }

        public static bool Mirrors(MirrorRole role, TextDirection direction)
            => direction == TextDirection.Rtl && (role == MirrorRole.Navigation || role == MirrorRole.ReadingOrder);
    }
}
