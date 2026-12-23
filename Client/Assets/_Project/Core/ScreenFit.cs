using System;

namespace Dravio.Core
{
    /// <summary>
    /// Toán co giãn canvas và vùng chạm, không phụ thuộc Unity (test được bằng dotnet).
    /// Canvas dùng chế độ Expand: hệ số = min(rộng / rộng tham chiếu, cao / cao tham chiếu). Màn dài 20:9–22:9
    /// khớp theo chiều cao như trước; màn vuông hơn 16:9 (máy tính bảng 4:3, điện thoại gập mở) khớp theo chiều rộng
    /// nên khung tham chiếu luôn nằm trọn, không bị cắt ngang Shop hay Đội hình.
    /// </summary>
    public static class ScreenFit
    {
        /// <summary>Android: 1 dp = 1/160 inch.</summary>
        public const float DpPerInch = 160f;

        /// <summary>Chạm tối thiểu thật trên kính (Material 48 dp; Apple 44 pt).</summary>
        public const float MinTouchDp = 48f;

        /// <summary>Số pixel thật cho một đơn vị canvas, giống CanvasScaler Expand.</summary>
        public static float PixelsPerUnit(float screenW, float screenH, float referenceW, float referenceH)
        {
            if (screenW <= 0 || screenH <= 0 || referenceW <= 0 || referenceH <= 0) return 1f;
            return Math.Min(screenW / referenceW, screenH / referenceH);
        }

        /// <summary>Trọng số Match tương đương: 1 = khớp chiều cao (màn dài), 0 = khớp chiều rộng (màn vuông).</summary>
        public static float MatchWeight(float screenW, float screenH, float referenceW, float referenceH) =>
            screenH <= 0 || referenceH <= 0 || screenW / screenH >= referenceW / referenceH ? 1f : 0f;

        /// <summary>Kích thước dp thật trên kính của <paramref name="units"/> đơn vị canvas. dpi ≤ 0 (không rõ) coi như 160.</summary>
        public static float PhysicalDp(float units, float pixelsPerUnit, float dpi) =>
            units * pixelsPerUnit * DpPerInch / (dpi > 0 ? dpi : DpPerInch);

        /// <summary>
        /// Số đơn vị canvas cần nới vùng chạm mỗi phía để nút <paramref name="sizeUnits"/> đạt <see cref="MinTouchDp"/>
        /// trên kính, không quá <paramref name="maxUnits"/> (nửa khoảng cách giữa hai nút, để không chiếm chạm của nút bên cạnh).
        /// </summary>
        public static float TouchSlop(float sizeUnits, float pixelsPerUnit, float dpi, float maxUnits)
        {
            if (pixelsPerUnit <= 0) return 0;
            float needUnits = MinTouchDp * (dpi > 0 ? dpi : DpPerInch) / DpPerInch / pixelsPerUnit;
            float slop = (needUnits - sizeUnits) / 2f;
            return slop <= 0 ? 0 : Math.Min(slop, Math.Max(0, maxUnits));
        }
    }
}
