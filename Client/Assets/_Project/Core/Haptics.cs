using System;

namespace Dravio.Core
{
    /// <summary>Mức rung vi mô. Android dùng HapticFeedbackConstants của View, không cần quyền VIBRATE.</summary>
    public enum HapticKind
    {
        /// <summary>Gõ nhẹ: thu hoạch được xác nhận.</summary>
        Tick,
        /// <summary>Xác nhận: nâng cấp xong, nở rồng thường.</summary>
        Confirm,
        /// <summary>Mạnh: nở rồng Huyền Thoại trở lên.</summary>
        Heavy,
    }

    /// <summary>
    /// Rung phản hồi theo sự kiện đã được máy chủ xác nhận, không rung khi chỉ chạm. Không dùng Handheld.Vibrate()
    /// (rung thô 0,5 giây). Tắt trong Cài đặt → Trợ năng → Rung; hệ điều hành tắt phản hồi chạm thì cũng không rung.
    /// Nền tảng gắn <see cref="Sink"/> lúc khởi động; Editor và desktop không gắn nên không làm gì.
    /// </summary>
    public static class Haptics
    {
        /// <summary>Hai nhịp gõ nhẹ cách nhau ít hơn mức này thì bỏ nhịp sau (thu hoạch hàng loạt không rung liên hồi).</summary>
        public const double TickGapSeconds = 0.08;

        public static bool Enabled = true;
        public static Action<HapticKind> Sink;
        static double _lastTick = double.NegativeInfinity;

        /// <summary>Phát nếu được bật; trả true khi đã gửi tới nền tảng.</summary>
        public static bool Play(HapticKind kind, double now)
        {
            if (!Enabled || Sink == null) return false;
            if (kind == HapticKind.Tick)
            {
                if (now - _lastTick < TickGapSeconds) return false;
                _lastTick = now;
            }
            Sink(kind);
            return true;
        }

        public static HapticKind ForHatch(string rarityId)
        {
            switch (rarityId)
            {
                case "Legendary":
                case "Mythic":
                case "Primordial":
                    return HapticKind.Heavy;
                default:
                    return HapticKind.Confirm;
            }
        }

        /// <summary>Chỉ cho test: xóa nhịp gõ trước.</summary>
        public static void ResetForTests() => _lastTick = double.NegativeInfinity;
    }
}
