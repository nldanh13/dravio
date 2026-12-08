using System.Collections.Generic;
using UnityEngine;

namespace Dravio.UI.Theme
{
    /// <summary>
    /// Sprite bo góc và viền vẽ bằng code để khung UI chạy khi chưa có atlas ui_core.
    /// Sprite 9-slice siêu mẫu 4×, nên 1 dp trên Canvas vẫn mịn. Atlas thật thay sau qua Addressables.
    /// </summary>
    public static class SpriteFactory
    {
        const int Supersample = 4;
        const float ReferencePpu = 100f; // Canvas.referencePixelsPerUnit mặc định

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Hình chữ nhật bo góc đặc, bán kính tính bằng dp.</summary>
        public static Sprite Rounded(float radiusDp) => Build("fill", radiusDp, 0f);

        /// <summary>Chỉ viền, độ dày tính bằng dp (viền đêm 1 dp, tương phản cao 2 dp, viền độ hiếm).</summary>
        public static Sprite Ring(float radiusDp, float strokeDp) => Build("ring", radiusDp, strokeDp);

        /// <summary>Hình tròn (đặt kích thước vuông). Bán kính lớn để luôn ra hình tròn.</summary>
        public static Sprite Circle() => Build("fill", 64f, 0f);

        public static Sprite CircleRing(float strokeDp) => Build("ring", 64f, strokeDp);

        static Sprite Build(string kind, float radiusDp, float strokeDp)
        {
            radiusDp = Mathf.Clamp(radiusDp, 1f, 64f);
            string key = kind + ":" + radiusDp + ":" + strokeDp;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            int r = Mathf.CeilToInt(radiusDp * Supersample);
            int size = r * 2 + 2;
            float stroke = strokeDp * Supersample;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "dravio_" + key,
            };
            var px = new Color32[size * size];
            float c = size / 2f;
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Khoảng cách có dấu tới cạnh hình chữ nhật bo góc chiếm trọn texture.
                float qx = Mathf.Abs(x + 0.5f - c) - (half - r);
                float qy = Mathf.Abs(y + 0.5f - c) - (half - r);
                float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                float a = Mathf.Clamp01(0.5f - outside);
                if (kind == "ring")
                    a *= Mathf.Clamp01(outside + stroke + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var border = new Vector4(r + 1, r + 1, r + 1, r + 1);
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                ReferencePpu * Supersample, 0, SpriteMeshType.FullRect, border);
            sprite.name = tex.name;
            Cache[key] = sprite;
            return sprite;
        }
    }
}
