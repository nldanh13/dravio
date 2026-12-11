using UnityEngine;

namespace Dravio.UI.Kit
{
    // Screen.safeArea uses bottom-left pixel coordinates, IMGUI top-left.
    // Re-evaluate each frame; handles rotation, cutouts and insets.
    public static class IntegrationSafeArea
    {
        public static Rect Current(float margin = 16f) => ToGui(Screen.safeArea, Screen.width, Screen.height, margin);
        public static Rect ToGui(Rect safe, float width, float height, float margin)
        {
            float x0 = Mathf.Clamp(safe.xMin, 0, width);
            float x1 = Mathf.Clamp(safe.xMax, x0, width);
            float y0 = Mathf.Clamp(safe.yMin, 0, height);
            float y1 = Mathf.Clamp(safe.yMax, y0, height);
            float insetX = Mathf.Min(Mathf.Max(0, margin), (x1 - x0) / 2);
            float insetY = Mathf.Min(Mathf.Max(0, margin), (y1 - y0) / 2);
            return new Rect(x0 + insetX, height - y1 + insetY,
                Mathf.Max(0, x1 - x0 - 2 * insetX), Mathf.Max(0, y1 - y0 - 2 * insetY));
        }
    }
}
