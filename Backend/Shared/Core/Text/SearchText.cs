using System.Collections.Generic;
using System.Text;

namespace WingsToLight.Core.Text
{
    /// <summary>
    /// So khớp ô tìm: bỏ dấu tiếng Việt, đ → d, chữ thường, gộp khoảng trắng. Bảng tự viết thay
    /// <c>string.Normalize(FormD)</c> để chạy giống nhau trên mọi nền tảng (IL2CPP).
    /// </summary>
    public static class SearchText
    {
        const string Groups =
            "aàáảãạăằắẳẵặâầấẩẫậ|eèéẻẽẹêềếểễệ|iìíỉĩị|oòóỏõọôồốổỗộơờớởỡợ|uùúủũụưừứửữự|yỳýỷỹỵ|dđ";

        static readonly Dictionary<char, char> Map = BuildMap();

        static Dictionary<char, char> BuildMap()
        {
            var m = new Dictionary<char, char>();
            foreach (var g in Groups.Split('|'))
                for (int i = 1; i < g.Length; i++)
                {
                    m[g[i]] = g[0];
                    m[char.ToUpperInvariant(g[i])] = g[0];
                }
            return m;
        }

        /// <summary>Dạng gập để so: "Sách Kỹ Năng" → "sach ky nang".</summary>
        public static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            bool space = false;
            foreach (var raw in s)
            {
                if (char.IsWhiteSpace(raw))
                {
                    space = sb.Length > 0;
                    continue;
                }
                if (space) sb.Append(' ');
                space = false;
                char c = Map.TryGetValue(raw, out var f) ? f : char.ToLowerInvariant(raw);
                if (Map.TryGetValue(c, out var f2)) c = f2;
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Mọi từ của câu tìm đều có trong một trong các chuỗi (không phân biệt dấu, hoa thường).</summary>
        public static bool Matches(string query, params string[] fields)
        {
            var q = Fold(query);
            if (q.Length == 0) return true;
            var hay = new StringBuilder();
            foreach (var f in fields) hay.Append(Fold(f)).Append('\n');
            var text = hay.ToString();
            foreach (var word in q.Split(' '))
                if (text.IndexOf(word, System.StringComparison.Ordinal) < 0) return false;
            return true;
        }
    }
}
