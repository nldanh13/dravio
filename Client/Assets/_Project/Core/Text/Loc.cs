using System;
using System.Collections.Generic;
using System.Text;

namespace Dravio.Core.Text
{
    /// <summary>
    /// Bảng chuỗi vi/en tối thiểu cho khung UI. Khi LocalizationStore (CLIENT_ARCHITECTURE §3) có runtime
    /// thì nạp gói đã duyệt vào đây; hiện dùng bảng ứng viên <see cref="UiStrings"/>.\n    /// Client/tools/lqa-key-inventory.json đánh dấu từng khóa: trùng gói nháp, ngoài gói, hoặc khác gói.\n    /// Không khóa nào được xem là đã qua native LQA.
    /// Thiếu khóa thì trả về chính khóa để test bắt được, không đoán câu.
    /// </summary>
    public static class Loc
    {
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>(StringComparer.Ordinal);

        static int _missingLookups;
        public static int MissingLookups => System.Threading.Volatile.Read(ref _missingLookups);

        public static Lang Current { get; private set; } = Lang.Vi;

        /// <summary>Đổi ngôn ngữ. UI lắng nghe để vẽ lại toàn bộ, không trộn locale.</summary>
        public static event Action<Lang> Changed;

        static Loc()
        {
            UiStrings.Register(Add);
            P1PveStrings.Register(Add);
            SystemStrings.Register(Add);
        }

        public static void SetLang(Lang lang)
        {
            if (lang == Current) return;
            Current = lang;
            Changed?.Invoke(lang);
        }

        static void Add(string key, string vi, string en)
        {
            Table[key] = new[] { vi, en };
        }

        public static bool Has(string key) => Table.ContainsKey(key);

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Get(string key) => Get(key, Current);

        public static string Get(string key, Lang lang)
        {
            if (!Table.TryGetValue(key, out var row))
            {
                System.Threading.Interlocked.Increment(ref _missingLookups);
                return key;
            }
            var value = row[(int)lang];
#if UNITY_EDITOR
            if (EditorPseudoLocale.Enabled) return EditorPseudoLocale.Expand(value);
#endif
            return value;
        }

        /// <summary>Thay tham số dạng {name}. Tham số thiếu giữ nguyên để lộ lỗi khi test.</summary>
        public static string Format(string key, params (string name, string value)[] args) => Format(key, Current, args);

        public static string Format(string key, Lang lang, params (string name, string value)[] args)
        {
            var sb = new StringBuilder(Get(key, lang));
            foreach (var (name, value) in args)
                sb.Replace("{" + name + "}", value);
            return sb.ToString();
        }
    }
}
