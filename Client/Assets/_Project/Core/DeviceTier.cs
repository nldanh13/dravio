using System.Text.RegularExpressions;

namespace Dravio.Core
{
    /// <summary>
    /// Chọn mức đồ họa khi người chơi để "Tự động". Chỉ hạ mức hiệu ứng (bóng, hạt),
    /// không đổi API đồ họa: Vulkan/OpenGL ES do Unity chọn lúc khởi động.
    /// Danh sách GPU là điểm khởi đầu cục bộ cho P1; danh sách tải từ máy chủ
    /// và bộ lọc thiết bị Vulkan nằm trong backlog vận hành.
    /// </summary>
    public static class DeviceTier
    {
        /// <summary>Mốc RAM của bậc máy yếu (mục tiêu 3GB đã pin).</summary>
        public const int LowMemoryMb = 4096;

        // Thế hệ GPU Android cũ phổ biến ở máy giá rẻ: Mali Utgard/Midgard,
        // Adreno 3xx/4xx, PowerVR GE8xxx.
        static readonly Regex LegacyGpu = new Regex(
            @"^(?:Mali-(?:4\d\d|T\d+)\b|Adreno \(TM\) [34]\d\d\b|PowerVR Rogue GE8\d{3}\b)",
            RegexOptions.CultureInvariant);

        public static bool IsLegacyGpu(string deviceName) =>
            !string.IsNullOrEmpty(deviceName) && LegacyGpu.IsMatch(deviceName.Trim());

        /// <summary>True nếu "Tự động" nên chọn mức Low trên thiết bị di động.</summary>
        public static bool PrefersLow(bool mobile, int memoryMb, string gpuName) =>
            mobile && ((memoryMb > 0 && memoryMb < LowMemoryMb) || IsLegacyGpu(gpuName));
    }
}
