using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Kit
{
    /// <summary>Đường cong nét đứt nối hai mốc bản đồ kho báu, vẽ gọn trong khung của chính nó. Chỉ để trang trí.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DashedPath : MaskableGraphic
    {
        const float Dash = 6, Space = 4;
        const int Samples = 24;
        Vector2 _from, _bend, _to;
        float _stroke;

        /// <summary>Ba điểm tính theo tỷ lệ 0–1 trong khung; <paramref name="bend"/> là điểm uốn, có thể nằm ngoài khung.</summary>
        public static DashedPath Create(RectTransform parent, string name, Color color, float stroke, Vector2 from, Vector2 bend, Vector2 to)
        {
            var path = Ui.Node(name, parent).gameObject.AddComponent<DashedPath>();
            path.raycastTarget = false;
            path.color = color;
            path._stroke = DisplaySettings.HighContrast ? stroke + 1 : stroke;
            path._from = from;
            path._bend = bend;
            path._to = to;
            path.SetVerticesDirty();
            return path;
        }

        Vector2 At(Rect r, float t)
        {
            float k = 1 - t;
            Vector2 p = k * k * _from + 2 * k * t * _bend + t * t * _to;
            return new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height);
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r = GetPixelAdjustedRect();
            float length = 0;
            Vector2 last = At(r, 0);
            for (int i = 1; i <= Samples; i++)
            {
                Vector2 p = At(r, i / (float)Samples);
                length += Vector2.Distance(last, p);
                last = p;
            }
            if (length < 1) return;
            // Nét đầu và nét cuối chạm đúng mép hai mốc.
            int count = Mathf.Max(1, Mathf.RoundToInt((length + Space) / (Dash + Space)));
            float dash = (length - (count - 1) * Space) / count;
            for (int i = 0; i < count; i++)
            {
                float start = i * (dash + Space) / length;
                Vector2 a = At(r, start), b = At(r, start + dash / length);
                Vector2 along = (b - a).normalized;
                Vector2 side = new Vector2(-along.y, along.x) * (_stroke / 2f);
                int at = v.currentVertCount;
                v.AddVert(a + side, color, Vector2.zero);
                v.AddVert(b + side, color, Vector2.zero);
                v.AddVert(b - side, color, Vector2.zero);
                v.AddVert(a - side, color, Vector2.zero);
                v.AddTriangle(at, at + 1, at + 2);
                v.AddTriangle(at, at + 2, at + 3);
            }
        }
    }
}
