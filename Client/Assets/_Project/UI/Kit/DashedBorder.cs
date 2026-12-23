using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>
    /// Viền nét đứt bo góc cho ô trống nhận kéo-thả. Vẽ bằng lưới theo chu vi thật nên nét đều ở mọi cỡ ô
    /// (sprite 9-slice sẽ kéo giãn nét). Chỉ để trang trí: không nhận chạm, không chiếm chỗ trong LayoutGroup.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DashedBorder : MaskableGraphic
    {
        const float Dash = 6, Space = 4, Step = 2;
        float _radius, _stroke;

        public static DashedBorder Attach(RectTransform host, Color color, float radius)
        {
            var rt = Ui.Stretch(Ui.Node("Dashed", host));
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var border = rt.gameObject.AddComponent<DashedBorder>();
            border.raycastTarget = false;
            border.color = color;
            border._radius = radius;
            border._stroke = DisplaySettings.HighContrast ? 2.5f : 1.5f;
            border.SetVerticesDirty();
            return border;
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var rect = GetPixelAdjustedRect();
            float half = _stroke / 2f;
            rect = Rect.MinMaxRect(rect.xMin + half, rect.yMin + half, rect.xMax - half, rect.yMax - half);
            if (rect.width <= 0 || rect.height <= 0 || _stroke <= 0) return;
            float r = Mathf.Clamp(_radius - half, 0, Mathf.Min(rect.width, rect.height) / 2f);
            float length = 2 * (rect.width + rect.height - 4 * r) + 2 * Mathf.PI * r;
            // Số nét nguyên để điểm đầu và điểm cuối chu vi khớp nhau.
            int count = Mathf.Max(4, Mathf.RoundToInt(length / (Dash + Space)));
            float period = length / count, dash = period * Dash / (Dash + Space);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dash / Step));
            for (int i = 0; i < count; i++)
                for (int k = 0; k <= steps; k++)
                {
                    Sample(rect, r, i * period + dash * k / steps, out var point, out var normal);
                    int at = v.currentVertCount;
                    v.AddVert(point + normal * half, color, Vector2.zero);
                    v.AddVert(point - normal * half, color, Vector2.zero);
                    if (k == 0) continue;
                    v.AddTriangle(at - 2, at, at + 1);
                    v.AddTriangle(at - 2, at + 1, at - 1);
                }
        }

        /// <summary>Điểm và pháp tuyến ngoài tại quãng đường <paramref name="s"/>, đi theo chiều kim đồng hồ từ góc trên trái.</summary>
        static void Sample(Rect rect, float r, float s, out Vector2 point, out Vector2 normal)
        {
            float w = rect.width - 2 * r, h = rect.height - 2 * r, arc = Mathf.PI * r / 2f;
            for (int side = 0; side < 4; side++)
            {
                float straight = side % 2 == 0 ? w : h;
                // Trên → phải → dưới → trái.
                Vector2 outward = side == 0 ? Vector2.up : side == 1 ? Vector2.right : side == 2 ? Vector2.down : Vector2.left;
                Vector2 along = new Vector2(outward.y, -outward.x);
                Vector2 corner = rect.center + along * (straight / 2f) + outward * ((side % 2 == 0 ? h : w) / 2f);
                if (s <= straight)
                {
                    normal = outward;
                    point = corner + along * (s - straight) + outward * r;
                    return;
                }
                s -= straight;
                if (s <= arc || side == 3)
                {
                    float angle = r > 0 ? Mathf.Min(s / r, Mathf.PI / 2f) : 0;
                    normal = outward * Mathf.Cos(angle) + along * Mathf.Sin(angle);
                    point = corner + normal * r;
                    return;
                }
                s -= arc;
            }
            point = rect.center;
            normal = Vector2.up;
        }
    }
}
