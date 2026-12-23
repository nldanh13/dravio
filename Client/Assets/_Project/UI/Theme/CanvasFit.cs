using Dravio.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Theme
{
    /// <summary>
    /// Một cách co giãn cho mọi canvas giao diện: ScaleWithScreenSize + Expand trên khung <see cref="Tokens.CanvasDp"/>.
    /// Expand chọn theo tỷ lệ màn hình thực tế ở mọi khung hình (kể cả lúc gập/mở máy gập): màn dài khớp chiều cao,
    /// màn vuông hơn 16:9 khớp chiều rộng. Trước đây khóa cứng chiều cao nên iPad/tablet 4:3 và máy gập mở bị cắt hai bên.
    /// </summary>
    public static class CanvasFit
    {
        public static void Apply(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Tokens.CanvasDp;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100;
        }

        /// <summary>Pixel màn hình cho một đơn vị UI (dp thiết kế), đúng như CanvasScaler Expand đang dùng.</summary>
        public static float PixelsPerUnit =>
            ScreenFit.PixelsPerUnit(Screen.width, Screen.height, Tokens.CanvasDp.x, Tokens.CanvasDp.y);

        /// <summary>Nới vùng chạm mỗi phía (đơn vị UI) để nút đạt 48 dp thật trên kính, tối đa nửa khe giữa hai nút.</summary>
        public static float TouchSlop(float sizeUnits) =>
            ScreenFit.TouchSlop(sizeUnits, PixelsPerUnit, Screen.dpi, Tokens.TouchGap / 2f);
    }
}
