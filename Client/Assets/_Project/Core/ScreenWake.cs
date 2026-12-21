namespace Dravio.Core
{
    /// <summary>
    /// Quyết định giữ sáng màn hình theo ngữ cảnh. Màn nào cần (đang xem trận, đếm ngược tập kết, tải gói lớn)
    /// gọi <see cref="Request"/> trong Update khi đang cần; không gọi nữa thì sau <see cref="GraceSeconds"/>
    /// máy trở lại chế độ tự tắt của hệ điều hành. Không có lease nên màn bị hủy giữa chừng không thể giữ sáng mãi.
    /// Ngoài các ngữ cảnh đó (đứng yên trên đảo) để hệ điều hành tự tắt, tránh hao pin và lưu ảnh OLED.
    /// </summary>
    public static class ScreenWake
    {
        public const float GraceSeconds = 2f;
        static float _last = float.NegativeInfinity;
        static string _reason;

        public static void Request(float now, string reason)
        {
            _last = now;
            _reason = reason;
        }

        public static bool ShouldKeepAwake(float now) => now - _last < GraceSeconds && now >= _last;

        public static string Reason => _reason;

        /// <summary>Chỉ dành cho test.</summary>
        public static void Reset()
        {
            _last = float.NegativeInfinity;
            _reason = null;
        }
    }
}
