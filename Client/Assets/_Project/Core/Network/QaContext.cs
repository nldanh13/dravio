using System.Text.RegularExpressions;

namespace Dravio.Core.Network
{
    /// <summary>
    /// Ngữ cảnh nhỏ cho nút báo lỗi QA (App/QaBugReporter.cs, chỉ có ở bản dev/staging).
    /// Mã mạng chỉ ghi vào đây; bản phát hành không đọc nên không gửi đi đâu cả.
    /// </summary>
    public static class QaContext
    {
        static readonly Regex Secrets = new Regex(
            @"(?i)\b(token|secret|password|authorization|seal)\s*[:=]\s*(?:bearer\s+)?\S+|\bbearer\s+\S+|[A-Za-z0-9+/_-]{40,}={0,2}",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>UID tài khoản lần cuối máy chủ xác nhận.</summary>
        public static volatile string PlayerId;

        /// <summary>Mã lệnh đảo gửi gần nhất. Máy chủ lưu receipt theo mã này nên dùng để đối chiếu log.</summary>
        public static volatile string LastRequestId;

        /// <summary>Che token, khóa và chuỗi dài giống bí mật trước khi log rời máy.</summary>
        public static string Redact(string line) =>
            string.IsNullOrEmpty(line) ? line : Secrets.Replace(line, m => m.Groups[1].Success ? m.Groups[1].Value + "=***" : "***");
    }
}
