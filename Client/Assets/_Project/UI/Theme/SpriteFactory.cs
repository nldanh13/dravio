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

        /// <summary>
        /// Mặt nổi kiểu khối 3D dựng bằng code (giao diện "Procedural 3D"): mặt trên bo góc có gờ vát sáng phía trên-trái,
        /// tối phía dưới-phải (cùng hướng nắng của cảnh đảo), cộng thành khối dày <paramref name="lipDp"/> dp ở đáy.
        /// Ảnh xám nhân với màu Image, nên token màu vẫn quyết định sắc. Tắt kiểu 3D (hoặc tương phản cao) thì là hình phẳng.
        /// </summary>
        public static Sprite Surface(float radiusDp, float lipDp = 3f) =>
            DisplaySettings.Depth3D ? Bevel(radiusDp, lipDp, 2.5f) : Rounded(radiusDp);

        /// <summary>Đĩa nổi (nút tròn HUD, avatar): vát rộng cho cảm giác vòm, đáy dày như đồng xu.</summary>
        public static Sprite Disc(float lipDp = 3f) =>
            DisplaySettings.Depth3D ? Bevel(64f, lipDp, 14f) : Circle();

        /// <summary>Độ sáng mặt nổi theo pháp tuyến mép (x phải, y lên) và độ gần mép t (1 ở mép, 0 ở trong).</summary>
        public static float BevelShade(Vector2 normal, float t)
        {
            var light = new Vector2(-0.6f, 0.8f);
            return Mathf.Clamp(FaceTone + t * 0.32f * Vector2.Dot(normal, light), 0.55f, 1f);
        }

        /// <summary>Độ sáng phần mặt phẳng (giữa) và thành khối.</summary>
        public const float FaceTone = 0.9f, LipTone = 0.5f;

        static float RoundedSdf(float x, float y, float cx, float cy, float halfW, float halfH, float r)
        {
            float qx = Mathf.Abs(x - cx) - (halfW - r);
            float qy = Mathf.Abs(y - cy) - (halfH - r);
            return new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static Sprite Bevel(float radiusDp, float lipDp, float bevelDp)
        {
            radiusDp = Mathf.Clamp(radiusDp, 1f, 64f);
            string key = "bevel:" + radiusDp + ":" + lipDp + ":" + bevelDp;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;

            int r = Mathf.CeilToInt(radiusDp * Supersample);
            int lip = Mathf.RoundToInt(lipDp * Supersample);
            float bevel = Mathf.Min(bevelDp * Supersample, r);
            int w = r * 2 + 2, h = r * 2 + 2 + lip;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "dravio_" + key,
            };
            var px = new Color32[w * h];
            float halfW = w / 2f, faceHalfH = (h - lip) / 2f;
            float faceCy = lip + faceHalfH, lipCy = faceHalfH;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float dFace = RoundedSdf(fx, fy, halfW, faceCy, halfW, faceHalfH, r);
                float dLip = RoundedSdf(fx, fy, halfW, lipCy, halfW, faceHalfH, r);
                float aFace = Mathf.Clamp01(0.5f - dFace);
                float aAll = Mathf.Max(aFace, Mathf.Clamp01(0.5f - dLip));
                float tone;
                if (aFace > 0f)
                {
                    float t = Mathf.Clamp01(1f + dFace / Mathf.Max(1f, bevel));
                    var n = new Vector2(
                        RoundedSdf(fx + 1, fy, halfW, faceCy, halfW, faceHalfH, r) - RoundedSdf(fx - 1, fy, halfW, faceCy, halfW, faceHalfH, r),
                        RoundedSdf(fx, fy + 1, halfW, faceCy, halfW, faceHalfH, r) - RoundedSdf(fx, fy - 1, halfW, faceCy, halfW, faceHalfH, r));
                    float face = BevelShade(n.sqrMagnitude > 1e-6f ? n.normalized : Vector2.up, t * t);
                    // Thành khối lộ dưới mép mặt: trộn theo độ phủ để mép mịn.
                    float side = LipTone - 0.08f * (1f - fy / Mathf.Max(1f, lip + r));
                    tone = Mathf.Lerp(side, face, aFace / Mathf.Max(aAll, 1e-4f));
                }
                else tone = LipTone - 0.08f * (1f - fy / Mathf.Max(1f, lip + r));
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(tone) * 255);
                px[y * w + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(aAll * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var border = new Vector4(r + 1, r + 1 + lip, r + 1, r + 1);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f),
                ReferencePpu * Supersample, 0, SpriteMeshType.FullRect, border);
            sprite.name = tex.name;
            Cache[key] = sprite;
            return sprite;
        }

        // Temporary original line icons. Approved skin assets always take precedence.
        // Coordinates are on a 24-unit square, with Y down; textures are cached per icon.
        public static Sprite HudIcon(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string key = "hud:" + id;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            float[][] paths;
            switch (id)
            {
                case "quest": paths = new[] { new float[] {7,3,17,3,19,6,19,21,5,21,5,6,7,3}, new float[] {9,8,15,8}, new float[] {9,12,15,12}, new float[] {9,16,13,16} }; break;
                case "mail": paths = new[] { new float[] {3,6,21,6,21,18,3,18,3,6}, new float[] {3,6,12,13,21,6} }; break;
                case "bag": paths = new[] { new float[] {4,8,20,8,21,21,3,21,4,8}, new float[] {8,8,8,5,10,3,14,3,16,5,16,8}, new float[] {8,13,16,13,16,17,8,17,8,13} }; break;
                case "codex": paths = new[] { new float[] {12,6,8,3,3,4,3,19,8,18,12,21,16,18,21,19,21,4,16,3,12,6,12,21}, new float[] {6,8,9,9}, new float[] {15,9,18,8} }; break;
                case "settings": paths = new[] { new float[] {10,2,14,2,15,5,18,6,21,5,23,9,20,11,20,13,23,15,21,19,18,18,15,19,14,22,10,22,9,19,6,18,3,19,1,15,4,13,4,11,1,9,3,5,6,6,9,5,10,2}, new float[] {12,8,15,9,16,12,15,15,12,16,9,15,8,12,9,9,12,8} }; break;
                case "build": paths = new[] { new float[] {3,6,9,2,14,4,13,8,21,16,17,20,9,12,5,13,3,6}, new float[] {9,12,13,8} }; break;
                case "pve": paths = new[] { new float[] {4,3,9,5,20,16,17,19,6,8,4,3}, new float[] {3,17,7,21}, new float[] {5,19,3,21}, new float[] {20,3,15,5,12,8}, new float[] {11,15,7,19}, new float[] {17,21,21,17}, new float[] {19,19,21,21} }; break;
                case "dragons": paths = new[] { new float[] {4,20,6,15,4,11,9,13,7,4,13,8,17,6,16,10,21,12,21,16,15,17,13,20,4,20}, new float[] {13,12,14,12}, new float[] {17,15,21,15} }; break;
                case "todo": paths = new[] { new float[] {7,4,17,4,20,7,20,21,4,21,4,7,7,4}, new float[] {8,3,16,3,16,7,8,7,8,3}, new float[] {7,13,10,16,16,10} }; break;
                case "world": paths = new[] { new float[] {21,12,20.3f,15.4f,18.4f,18.4f,15.4f,20.3f,12,21,8.6f,20.3f,5.6f,18.4f,3.7f,15.4f,3,12,3.7f,8.6f,5.6f,5.6f,8.6f,3.7f,12,3,15.4f,3.7f,18.4f,5.6f,20.3f,8.6f,21,12}, new float[] {16,12,15.7f,15.4f,14.8f,18.4f,13.5f,20.3f,12,21,10.5f,20.3f,9.2f,18.4f,8.3f,15.4f,8,12,8.3f,8.6f,9.2f,5.6f,10.5f,3.7f,12,3,13.5f,3.7f,14.8f,5.6f,15.7f,8.6f,16,12}, new float[] {3,12,21,12}, new float[] {4.5f,7.5f,19.5f,7.5f}, new float[] {4.5f,16.5f,19.5f,16.5f} }; break;
                default: return null;
            }
            const int size = 96;
            const float halfStroke = 0.9f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                name = "dravio_" + key,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) * 24f / size, 24f - (y + 0.5f) * 24f / size);
                float dist = float.MaxValue;
                foreach (var path in paths)
                for (int i = 0; i + 3 < path.Length; i += 2)
                {
                    var a = new Vector2(path[i], path[i + 1]);
                    var delta = new Vector2(path[i + 2], path[i + 3]) - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, delta) / Mathf.Max(delta.sqrMagnitude, 0.0001f));
                    dist = Mathf.Min(dist, (p - a - t * delta).magnitude);
                }
                float alpha = Mathf.Clamp01((halfStroke - dist) * size / 24f + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            var result = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ReferencePpu);
            result.name = tex.name;
            Cache[key] = result;
            return result;
        }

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
