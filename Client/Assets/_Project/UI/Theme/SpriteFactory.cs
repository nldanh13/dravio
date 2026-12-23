using System.Collections.Generic;
using Dravio.Core.Procedural;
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

        /// <summary>Ô vuông đặc có lỗ tròn chạm bốn cạnh: ghép vào nền mờ để vùng sáng thành hình tròn.</summary>
        public static Sprite CircleHole() => Build("hole", 64f, 0f);

        /// <summary>Quầng sáng tròn mờ dần ra mép (đặt kích thước vuông, Image.Type.Simple).</summary>
        public static Sprite Glow() => Build("glow", 32f, 0f);

        /// <summary>Trái tim đặc, trắng để nơi gọi tô màu.</summary>
        public static Sprite Heart() => Build("heart", 16f, 0f);

        /// <summary>Tam giác phát ▶ đặc, trắng để nơi gọi tô màu (không phụ thuộc font có ký tự này).</summary>
        public static Sprite Play() => Build("play", 16f, 0f);

        /// <summary>Bóng mềm của cửa sổ: đặc ở giữa, mờ dần ra mép trong <paramref name="spreadDp"/>, cắt 9 mảnh.</summary>
        public static Sprite Soft(float spreadDp) => Build("soft", spreadDp, 0f);

        /// <summary>Viền sáng mảnh chỉ ở nửa trên của hình bo góc: cạnh đón nắng của nút và khung gỗ.</summary>
        public static Sprite Shine(float radiusDp, float strokeDp) => Build("shine", radiusDp, strokeDp);

        /// <summary>Dải đậm ở đáy, trong suốt ở đỉnh.</summary>
        public static Sprite Fade()
        {
            const int height = 64;
            var px = new byte[4 * height * 4];
            for (int i = 0; i < 4 * height; i++)
            {
                px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = 255;
                px[i * 4 + 3] = (byte)(255 * (1f - i / 4 / (height - 1f)));
            }
            return Painted("fade", 4, height, TextureWrapMode.Clamp, () => px);
        }

        public static Sprite Paper() => Painted("paper", PaintedUi.PaperSize, PaintedUi.PaperSize, TextureWrapMode.Repeat, PaintedUi.Paper);
        public static Sprite Wood() => Painted("wood", PaintedUi.WoodWidth, PaintedUi.WoodHeight, TextureWrapMode.Repeat, PaintedUi.Wood);
        /// <summary>Bản đồ đảo của màn PvE; vẽ một lần khi mở lần đầu.</summary>
        public static Sprite IslandMap() => Painted("island_map", PaintedUi.MapWidth, PaintedUi.MapHeight, TextureWrapMode.Clamp, PaintedUi.IslandMap);

        /// <summary>Trứng của lớp nở: vỏ kem, đốm và vết nứt trắng để tô màu, cùng khung ảnh nên xếp chồng khớp nhau.</summary>
        public static Sprite EggShell() => Painted("egg_shell", PaintedUi.EggWidth, PaintedUi.EggHeight, TextureWrapMode.Clamp, PaintedUi.EggShell);
        public static Sprite EggSpots() => Painted("egg_spots", PaintedUi.EggWidth, PaintedUi.EggHeight, TextureWrapMode.Clamp, PaintedUi.EggSpots);
        public static Sprite EggCrack() => Painted("egg_crack", PaintedUi.EggWidth, PaintedUi.EggHeight, TextureWrapMode.Clamp, PaintedUi.EggCrack);
        /// <summary>Chùm tia sáng mềm (đặt kích thước vuông).</summary>
        public static Sprite Rays() => Painted("rays", PaintedUi.RaysSize, PaintedUi.RaysSize, TextureWrapMode.Clamp, PaintedUi.Rays);

        static Sprite Painted(string key, int width, int height, TextureWrapMode wrap, System.Func<byte[]> paint)
        {
            key = "painted:" + key;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { wrapMode = wrap, filterMode = FilterMode.Bilinear, name = "dravio_" + key };
            tex.LoadRawTextureData(paint());
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), ReferencePpu, 0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite CircleRing(float strokeDp) => Build("ring", 64f, strokeDp);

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
                // Ổ khóa (ô chưa mở) và dấu + (ô trống) cho các ô kỹ năng/trang bị.
                case "lock": paths = new[] { new float[] {8,11,8,7,10,4,14,4,16,7,16,11}, new float[] {5,11,19,11,19,21,5,21,5,11}, new float[] {12,15,12,17} }; break;
                case "plus": paths = new[] { new float[] {12,5,12,19}, new float[] {5,12,19,12} }; break;
                default: return null;
            }
            return LineIcon(key, paths);
        }

        /// <summary>Biểu tượng hình học của nguyên tố (Core ElementGlyphs), trắng trên nền trong suốt để tô theo chip.</summary>
        public static Sprite ElementIcon(string elementId)
        {
            var paths = Dravio.Core.Procedural.ElementGlyphs.Paths(elementId);
            if (paths == null) return null;
            string key = "element:" + elementId;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            return LineIcon(key, paths, 1.1f);
        }

        // Original 24-unit line art, rasterised once per key with a soft edge.
        static Sprite LineIcon(string key, float[][] paths, float halfStroke = 0.9f)
        {
            const int size = 96;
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

        /// <summary>
        /// Temporary original line icon for a bag item category (book, scroll, flame, ore, gem, hourglass, sprout,
        /// parcel). Unknown categories share the parcel. Drawn white so the caller tints it on the category chip.
        /// </summary>
        public static Sprite ItemIcon(string category)
        {
            string kind = ItemIconKind(category);
            string key = "item:" + kind;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            float[][] paths;
            switch (kind)
            {
                case "book": paths = new[] { new float[] {6,3,19,3,19,18,6,18,6,3}, new float[] {6,18,6,21,19,21,19,18}, new float[] {12,7,13.2f,9.6f,16,10,14,11.8f,14.5f,14.5f,12,13.2f,9.5f,14.5f,10,11.8f,8,10,10.8f,9.6f,12,7} }; break;
                case "scroll": paths = new[] { new float[] {7,4,17,4,17,20,7,20,7,4}, new float[] {4,4,20,4}, new float[] {4,20,20,20}, new float[] {10,9,14,9}, new float[] {10,12,14,12}, new float[] {10,15,13,15} }; break;
                case "flame": paths = new[] { new float[] {12,2,17,9,15,9,18,16,12,22,6,16,9,9,7,9,12,2}, new float[] {12,11,14,15,12,18,10,15,12,11} }; break;
                case "ore": paths = new[] { new float[] {4,15,7,8,13,5,19,8,21,15,15,20,8,20,4,15}, new float[] {7,8,11,13,13,5}, new float[] {11,13,15,20}, new float[] {11,13,21,15} }; break;
                case "gem": paths = new[] { new float[] {6,8,9,4,15,4,18,8,12,20,6,8}, new float[] {6,8,18,8}, new float[] {9,4,10.5f,8,12,20}, new float[] {15,4,13.5f,8,12,20} }; break;
                case "hourglass": paths = new[] { new float[] {6,3,18,3}, new float[] {6,21,18,21}, new float[] {7,3,7,6,12,12,7,18,7,21}, new float[] {17,3,17,6,12,12,17,18,17,21}, new float[] {9,18,15,18} }; break;
                case "sprout": paths = new[] { new float[] {12,21,12,11}, new float[] {12,14,7,12,5,7,9,8,12,12}, new float[] {12,11,15,6,19,5,18,9,12,13}, new float[] {6,21,18,21} }; break;
                case "star": paths = new[] { new float[] {12,2.5f,14.8f,8.6f,21.5f,9.4f,16.5f,13.9f,17.9f,20.5f,12,17.1f,6.1f,20.5f,7.5f,13.9f,2.5f,9.4f,9.2f,8.6f,12,2.5f} }; break;
                case "egg": paths = new[] { new float[] {12,2.5f,15.5f,5.5f,18,10,18.5f,14,17,18,14.5f,20.6f,12,21.3f,9.5f,20.6f,7,18,5.5f,14,6,10,8.5f,5.5f,12,2.5f}, new float[] {6.5f,12,9.5f,14,12,12,14.5f,14,17.5f,12} }; break;
                default: paths = new[] { new float[] {4,8,12,4,20,8,20,17,12,21,4,17,4,8}, new float[] {4,8,12,12,20,8}, new float[] {12,12,12,21}, new float[] {8,6,16,10} }; break;
            }
            return LineIcon(key, paths);
        }

        static string ItemIconKind(string category)
        {
            if (string.IsNullOrEmpty(category)) return "parcel";
            if (category == "leader_xp") return "star";
            if (category == "egg") return "egg";
            if (category == "skill_book") return "book";
            if (category == "skill_scroll") return "scroll";
            if (category.StartsWith("evolution")) return "flame";
            if (category.StartsWith("socket")) return "gem";
            if (category == "material" || category == "enhance_material") return "ore";
            if (category == "speedup") return "hourglass";
            if (category == "growth_speedup") return "sprout";
            return "parcel";
        }

        /// <summary>Small original island illustration for the dev map.
        /// Four bounded, cached variants; no runtime image downloads or 3D cameras.</summary>
        public static Sprite MapIsland(string kind)
        {
            int variant = kind == "home_anchor" ? 0 :
                kind == "res.food" || kind == "res.wood" ? 1 :
                kind == "res.stone" || kind == "res.gold" || kind == "res.crystal" ? 2 : 3;
            string key = "map_island:" + variant;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            const int size = 96;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                name = "dravio_" + key,
            };
            var pixels = new Color32[size * size];
            var sand = new Color(0.87f, 0.76f, 0.51f);
            var shore = new Color(0.34f, 0.76f, 0.78f, 0.7f);
            var land = variant == 2 ? new Color(0.50f, 0.56f, 0.57f) :
                variant == 3 ? new Color(0.42f, 0.58f, 0.49f) : new Color(0.40f, 0.64f, 0.32f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = ((x + 0.5f) / size - 0.5f) * 2f;
                float v = ((y + 0.5f) / size - 0.5f) * 2f;
                float angle = Mathf.Atan2(v, u);
                float radius = 0.78f + 0.055f * Mathf.Sin(angle * 3f + variant) +
                    0.035f * Mathf.Cos(angle * 5f - variant);
                float r = Mathf.Sqrt(u * u + v * v * 1.25f) / radius;
                Color c = Color.Lerp(sand, land, 1f - Mathf.SmoothStep(0.76f, 0.88f, r));
                float shade = Mathf.PerlinNoise(11f + u * 3f + variant * 5f, 27f + v * 3f);
                if (r < 0.78f)
                {
                    float highlight = (shade - 0.5f) * 0.20f + v * 0.08f;
                    c = Color.Lerp(c, highlight > 0 ? Color.white : Color.black, Mathf.Abs(highlight));
                    // A small harbour roof, wooded patches or rocky facets.
                    if (variant == 0 && Mathf.Abs(u + 0.12f) < 0.18f && Mathf.Abs(v - 0.14f) < 0.12f)
                        c = new Color(0.67f, 0.31f, 0.22f);
                    else if (variant == 1 && shade > 0.60f) c = Color.Lerp(c, new Color(0.19f, 0.38f, 0.22f), 0.6f);
                    else if (variant == 2 && shade > 0.55f) c = Color.Lerp(c, new Color(0.76f, 0.75f, 0.69f), 0.55f);
                }
                if (r > 0.98f) c = Color.Lerp(c, shore, Mathf.SmoothStep(0.98f, 1.04f, r));
                c.a *= 1f - Mathf.SmoothStep(1.05f, 1.16f, r);
                pixels[y * size + x] = c;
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
                else if (kind == "shine")
                    a *= Mathf.Clamp01(outside + stroke + 0.5f) * Mathf.Clamp01((y + 0.5f - c) / half * 1.6f);
                else if (kind == "soft")
                {
                    float fade = Mathf.Clamp01(-outside / r);
                    a = fade * fade * (3f - 2f * fade);
                }
                else if (kind == "hole")
                    a = 1f - a;
                else if (kind == "glow")
                {
                    float fade = Mathf.Clamp01(1f - new Vector2(x + 0.5f - c, y + 0.5f - c).magnitude / half);
                    a = fade * fade * (3f - 2f * fade);
                }
                else if (kind == "heart")
                {
                    // Đường cong trái tim (x² + y² − 1)³ = x²y³, thu vừa ô vuông.
                    float u = (x + 0.5f - c) / half * 1.25f, v = (y + 0.5f - c) / half * 1.25f + 0.12f;
                    float q = u * u + v * v - 1f;
                    a = Mathf.Clamp01(0.5f - (q * q * q - u * u * v * v * v) * 12f);
                }
                else if (kind == "play")
                {
                    // Đỉnh trái (−0,7; ±0,85), mũi phải (0,85; 0): khoảng cách tới cạnh gần nhất.
                    float u = (x + 0.5f - c) / half, v = Mathf.Abs(y + 0.5f - c) / half;
                    float slant = ((0.85f - u) * 0.85f - v * 1.55f) / 1.768f;
                    a = Mathf.Clamp01(0.5f + Mathf.Min(u + 0.7f, slant) * half);
                }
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
