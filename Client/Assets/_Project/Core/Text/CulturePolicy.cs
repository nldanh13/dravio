using System.Globalization;
using System.Threading;

namespace Dravio.Core.Text
{
    /// <summary>
    /// Văn hóa mặc định của mọi luồng là InvariantCulture, đặt một lần trước khi nạp scene.
    /// Trên máy đặt tiếng Việt, Đức hay Pháp, <c>float.Parse("1.5")</c> theo văn hóa máy đọc thành 15 hoặc ném lỗi;
    /// trên máy tiếng Thổ Nhĩ Kỳ <c>"island".ToUpper()</c> thành "İSLAND" và làm hỏng khóa tra cứu.
    /// Hiển thị số cho người chơi không phụ thuộc vào đây: <see cref="Fmt"/> luôn dùng hồ sơ locale của ngôn ngữ game.
    /// Mã mới vẫn phải truyền <see cref="CultureInfo.InvariantCulture"/> hoặc <c>StringComparison.Ordinal</c>
    /// tường minh; <c>Client/tools/check-culture.mjs</c> chặn các lời gọi phụ thuộc văn hóa máy trong CI.
    /// </summary>
    public static class CulturePolicy
    {
        public static void Apply()
        {
            var invariant = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentCulture = invariant;
            CultureInfo.DefaultThreadCurrentUICulture = invariant;
            Thread.CurrentThread.CurrentCulture = invariant;
            Thread.CurrentThread.CurrentUICulture = invariant;
        }
    }
}
