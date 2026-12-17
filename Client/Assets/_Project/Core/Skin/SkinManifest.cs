using System;
using System.Collections.Generic;
using System.Globalization;

namespace Dravio.Core.Skin
{
    /// <summary>Một dòng duyệt art: mã băm PNG, kích thước, người duyệt, ngày.</summary>
    public sealed class SkinApproval
    {
        public string Slot, Sha256, Reviewer, Date;
        public int Width, Height;
        /// <summary>Model: số tam giác LOD0 lúc duyệt (thay cho WxH).</summary>
        public int Tris;
    }

    /// <summary>
    /// <c>skin.txt</c> của một skin: tên, bảng màu, tint và danh sách art đã duyệt. Định dạng một dòng một mục,
    /// <c>#</c> là chú thích. Dòng sai được ghi vào <see cref="Errors"/> và bỏ qua, không làm hỏng cả skin.
    /// </summary>
    public sealed class SkinManifest
    {
        public string Name;
        public readonly Dictionary<string, string> Palette = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, string> Fonts = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, int> Sizes = new Dictionary<string, int>(StringComparer.Ordinal);
        public readonly Dictionary<string, SkinApproval> Approvals = new Dictionary<string, SkinApproval>(StringComparer.Ordinal);
        public readonly List<string> Errors = new List<string>();

        public static SkinManifest Parse(string text)
        {
            var m = new SkinManifest();
            if (string.IsNullOrEmpty(text)) return m;
            int n = 0;
            foreach (var raw in text.Split('\n'))
            {
                n++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                if (line.StartsWith("approve ", StringComparison.Ordinal))
                {
                    m.ParseApproval(line.Substring(8).Trim(), n);
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) { m.Errors.Add(n + ": thiếu '='"); continue; }
                string key = line.Substring(0, eq).Trim(), value = line.Substring(eq + 1).Trim();
                if (key == "name") { m.Name = value; continue; }
                if (Array.IndexOf(SkinCatalog.FontKeys, key) >= 0)
                {
                    if (value.Length == 0) m.Errors.Add(n + ": thiếu tên font");
                    else m.Fonts[key] = value;
                    continue;
                }
                if (Array.IndexOf(SkinCatalog.SizeKeys, key) >= 0)
                {
                    if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int sp)
                        && sp >= SkinCatalog.MinTextSp && sp <= SkinCatalog.MaxTextSp) m.Sizes[key] = sp;
                    else m.Errors.Add(n + ": cỡ chữ sai " + value);
                    continue;
                }
                if (!SkinCatalog.IsPaletteKey(key)) { m.Errors.Add(n + ": khóa màu lạ " + key); continue; }
                if (!IsHex(value)) { m.Errors.Add(n + ": màu sai " + value); continue; }
                m.Palette[key] = value;
            }
            return m;
        }

        void ParseApproval(string rest, int n)
        {
            // approve <slot> = sha256:<hex> <w>x<h> by:<người> on:<yyyy-mm-dd>
            // approve model.<…> = sha256:<hex> tris:<n> by:<người> on:<yyyy-mm-dd>
            int eq = rest.IndexOf('=');
            if (eq <= 0) { Errors.Add(n + ": approve thiếu '='"); return; }
            var a = new SkinApproval { Slot = rest.Substring(0, eq).Trim() };
            if (SkinCatalog.Get(a.Slot) == null) { Errors.Add(n + ": slot lạ " + a.Slot); return; }
            foreach (var part in rest.Substring(eq + 1).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.StartsWith("sha256:", StringComparison.Ordinal)) a.Sha256 = part.Substring(7).ToLowerInvariant();
                else if (part.StartsWith("by:", StringComparison.Ordinal)) a.Reviewer = part.Substring(3);
                else if (part.StartsWith("on:", StringComparison.Ordinal)) a.Date = part.Substring(3);
                else if (part.StartsWith("tris:", StringComparison.Ordinal) && int.TryParse(part.Substring(5), NumberStyles.None, CultureInfo.InvariantCulture, out a.Tris)) continue;
                else
                {
                    int x = part.IndexOf('x');
                    if (x > 0 && int.TryParse(part.Substring(0, x), NumberStyles.None, CultureInfo.InvariantCulture, out a.Width)
                        && int.TryParse(part.Substring(x + 1), NumberStyles.None, CultureInfo.InvariantCulture, out a.Height)) continue;
                    Errors.Add(n + ": phần lạ " + part);
                }
            }
            if (a.Sha256 == null || a.Sha256.Length != 64) { Errors.Add(n + ": thiếu sha256"); return; }
            if (string.IsNullOrEmpty(a.Reviewer)) { Errors.Add(n + ": thiếu người duyệt (by:)"); return; }
            bool model = SkinCatalog.Get(a.Slot).Kind == SlotKind.Model;
            if (model && a.Tris <= 0) { Errors.Add(n + ": thiếu số tam giác (tris:)"); return; }
            if (!model && (a.Width <= 0 || a.Height <= 0)) { Errors.Add(n + ": thiếu kích thước WxH"); return; }
            Approvals[a.Slot] = a;
        }

        public static bool IsHex(string v)
        {
            if (v == null || v.Length != 7 && v.Length != 9 || v[0] != '#') return false;
            for (int i = 1; i < v.Length; i++)
                if (!Uri.IsHexDigit(v[i])) return false;
            return true;
        }

        /// <summary>
        /// Có được dùng ảnh của slot này không. Trả null nếu được; ngược lại là lý do (game rơi về hình tạm).
        /// Kích thước thật phải khớp dòng duyệt và là 1×/2×/3× kích thước slot; sha256 do bộ kiểm tra CI so với tệp.
        /// </summary>
        public string Review(string slot, int width, int height)
        {
            var def = SkinCatalog.Get(slot);
            if (def == null) return "unknown_slot";
            if (def.Kind == SlotKind.Model) return "model_slot";
            if (!Approvals.TryGetValue(slot, out var a)) return "not_approved";
            if (a.Width != width || a.Height != height) return "changed_since_approval";
            if (!ScaleOk(def, width, height)) return "wrong_size";
            return null;
        }

        /// <summary>
        /// Có được dùng model của slot không: null nếu được, ngược lại là lý do. Số tam giác LOD0 đếm lúc nạp phải khớp
        /// dòng duyệt (sửa model thì duyệt lại) và không vượt ngân sách slot.
        /// </summary>
        public string ReviewModel(string slot, int tris)
        {
            var def = SkinCatalog.Get(slot);
            if (def == null || def.Kind != SlotKind.Model) return "unknown_slot";
            if (tris <= 0) return "empty_model";
            if (tris > def.MaxTris) return "over_budget";
            if (!Approvals.TryGetValue(slot, out var a)) return "not_approved";
            if (a.Tris != tris) return "changed_since_approval";
            return null;
        }

        public static bool ScaleOk(SkinSlot def, int width, int height)
        {
            // Khung 9-slice và nền co giãn: chỉ cần ≥ 1× và đủ chỗ cho border; icon/chân dung/minh họa phải đúng 1×/2×/3×.
            if (def.Kind == SlotKind.Frame9 || def.Kind == SlotKind.Background)
                return width >= def.Width && height >= def.Height && width >= 2 * def.Border && height >= 2 * def.Border;
            for (int k = 1; k <= 3; k++)
                if (width == def.Width * k && height == def.Height * k) return true;
            return false;
        }
    }
}
