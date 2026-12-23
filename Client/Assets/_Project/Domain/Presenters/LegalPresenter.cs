using System;
using System.Collections.Generic;
using System.Globalization;
using Dravio.Core.Text;

namespace Dravio.Domain.Presenters
{
    /// <summary>Địa chỉ công khai của trang pháp lý. Để null tới khi chủ dự án có trang thật; có giá trị thì nút mở web tự hiện.</summary>
    public static class LegalInfo
    {
        /// <summary>Đổi khi nội dung điều khoản thay đổi: người chơi được hỏi đồng ý lại một lần.</summary>
        public const string Version = "closed-test-2026-12-23";
        public const int MinimumAge = 13;
        public static readonly string TermsUrl = null;
        public static readonly string PrivacyUrl = null;
        public static readonly string DeletionUrl = null;
    }

    public enum BirthYearState { Missing, Invalid, TooYoung, Ok }

    public sealed class LegalSectionVM
    {
        public string HeadingText;
        public string BodyText;
    }

    public sealed class LegalDocVM
    {
        public string Id;
        public string TitleText;
        public string NoteText;
        public string Url;
        public readonly List<LegalSectionVM> Sections = new List<LegalSectionVM>();
    }

    /// <summary>Điều khoản lần đầu (S04 region_gate) và trang đọc Điều khoản, Chính sách trong game.</summary>
    public static class LegalPresenter
    {
        public const string Terms = "terms", Privacy = "privacy";
        const int SectionCount = 6;

        public static LegalDocVM Doc(string id, Lang lang)
        {
            if (id != Privacy) id = Terms;
            var vm = new LegalDocVM
            {
                Id = id,
                TitleText = Loc.Get("ui.legal." + id + ".title", lang),
                NoteText = Loc.Get("ui.legal.draft", lang),
                Url = id == Privacy ? LegalInfo.PrivacyUrl : LegalInfo.TermsUrl,
            };
            for (int i = 1; i <= SectionCount; i++)
            {
                string key = "ui.legal." + id + "." + i.ToString(CultureInfo.InvariantCulture);
                vm.Sections.Add(new LegalSectionVM { HeadingText = Loc.Get(key + ".h", lang), BodyText = Loc.Get(key + ".b", lang) });
            }
            return vm;
        }

        /// <summary>Chỉ có năm sinh nên lấy tuổi tròn trong năm nay (S04 §1).</summary>
        public static BirthYearState BirthYear(string text, int currentYear)
        {
            if (string.IsNullOrEmpty(text) || text.Length < 4) return BirthYearState.Missing;
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int year) ||
                year < currentYear - 120 || year > currentYear) return BirthYearState.Invalid;
            return currentYear - year < LegalInfo.MinimumAge ? BirthYearState.TooYoung : BirthYearState.Ok;
        }

        /// <summary>Lý do nút Bắt đầu còn khóa, theo thứ tự trên màn; null khi đủ. Năm sinh quá nhỏ xử lý lúc bấm Bắt đầu.</summary>
        public static string BlockedKey(BirthYearState birth, bool terms, bool privacy)
        {
            if (birth == BirthYearState.Missing || birth == BirthYearState.Invalid) return "ui.gate.need_birth";
            if (!terms) return "ui.gate.need_terms";
            return privacy ? null : "ui.gate.need_privacy";
        }

        public static bool NeedsAcceptance(string acceptedVersion) => acceptedVersion != LegalInfo.Version;
    }

    /// <summary>
    /// Yêu cầu xóa tài khoản (S56 §3), ba bước. Chưa có hợp đồng <c>UI_account_delete_request</c> nên bước cuối tạo nội dung để
    /// người chơi gửi đi, và nói rõ là chưa gửi; không báo đã lên lịch xóa.
    /// </summary>
    public static class AccountDeletePresenter
    {
        public const int Steps = 3;

        public static bool WordMatches(string typed, Lang lang) => typed != null && string.Equals(
            typed.Trim().Normalize(System.Text.NormalizationForm.FormC).ToUpperInvariant(),
            Loc.Get("ui.del.word", lang).Normalize(System.Text.NormalizationForm.FormC), StringComparison.Ordinal);

        public static string Request(string uid, string version, Lang lang) =>
            Loc.Format("ui.del.request", lang, ("id", uid ?? "—"), ("v", version ?? "—"));
    }
}
