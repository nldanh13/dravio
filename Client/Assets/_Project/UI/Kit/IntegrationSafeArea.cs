using UnityEngine;

namespace Dravio.UI.Kit
{
    // Screen.safeArea uses bottom-left pixel coordinates, IMGUI top-left.
    // Re-evaluate each frame; handles rotation, cutouts and insets.
    public static class IntegrationSafeArea
    {
        public static Rect Current(float margin = 16f) => ToGui(Screen.safeArea, Screen.width, Screen.height, margin);
        // Unity can briefly expose a zero or out-of-bounds rectangle while
        // unfolding/resizing. Reject degenerate geometry instead of collapsing
        // every touch target. Normalize only to the current valid display.
        public static bool TryAnchors(Rect safe, float width, float height, out Vector2 min, out Vector2 max)
        {
            min = Vector2.zero;
            max = Vector2.one;
            if (!Finite(width) || !Finite(height) || width <= 0 || height <= 0 ||
                !Finite(safe.xMin) || !Finite(safe.yMin) || !Finite(safe.xMax) || !Finite(safe.yMax)) return false;
            float x0 = Mathf.Clamp(safe.xMin, 0, width);
            float x1 = Mathf.Clamp(safe.xMax, 0, width);
            float y0 = Mathf.Clamp(safe.yMin, 0, height);
            float y1 = Mathf.Clamp(safe.yMax, 0, height);
            if (x1 <= x0 || y1 <= y0) return false;
            min = new Vector2(x0 / width, y0 / height);
            max = new Vector2(x1 / width, y1 / height);
            return true;
        }

        static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        public static Rect ToGui(Rect safe, float width, float height, float margin)
        {
            if (!TryAnchors(safe, width, height, out _, out _)) return Rect.zero;
            if (!Finite(margin)) margin = 0;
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
