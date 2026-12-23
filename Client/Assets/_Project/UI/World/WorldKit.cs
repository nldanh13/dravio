using System.Collections.Generic;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Khối, mặt phẳng, vật liệu và texture vẽ bằng code cho cảnh giữ chỗ (chưa có art, chưa có URP).
    /// Vật liệu khối dùng PaintedSolid (built-in, Always Included); mặt phẳng trong suốt vẫn dùng Sprites/Default.
    /// </summary>
    public static class WorldKit
    {
        static readonly Dictionary<Color, Material> Solid = new Dictionary<Color, Material>();
        static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

        /// <summary>Màu cảnh đảo qua bảng màu skin (<c>color.world.&lt;key&gt;</c>); hex là mặc định bản tạm.</summary>
        public static Color Pal(string key, string hex, float alpha = 1f) => Dravio.UI.Theme.Tokens.Pal("world." + key, hex, alpha);

        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a = alpha;
            return c;
        }

        static Shader _solidShader;
        static Shader Lit()
        {
            if (_solidShader != null) return _solidShader;
            // GraphicsSettings pins the shader and keeps instancing variants
            // because the palette materials are created only at runtime.
            var s = Shader.Find("Dravio/PaintedSolid");
            if (s != null && s.isSupported) return _solidShader = s;
            s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Legacy Shaders/Diffuse");
            if (s == null) s = Shader.Find("Unlit/Color");
            return _solidShader = s;
        }

        static Shader Transparent()
        {
            var s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Unlit/Transparent");
            return s;
        }

        public static Material SolidMaterial(Color c)
        {
            if (Solid.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Lit());
            m.color = c;
            m.name = "dravio_solid_" + ColorUtility.ToHtmlStringRGB(c);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
            // Same cache key and material count; allow identical cached
            // primitive/procedural meshes to instance on Vulkan/GLES3.
            m.enableInstancing = m.shader.name == "Dravio/PaintedSolid" && SystemInfo.supportsInstancing;
            Solid[c] = m;
            return m;
        }

        /// <summary>Vật liệu trong suốt không chiếu sáng (bóng công trình khi đặt).</summary>
        public static Material TransparentMaterial(Color c) => new Material(Transparent()) { color = c, name = "dravio_ghost" };

        /// <summary>Khối hộp có collider, tâm tại pos (local), kích thước size (m).</summary>
        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = SolidMaterial(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>Khối cầu dẹt không collider (thân, đầu rồng giữ chỗ).</summary>
        public static GameObject Blob(string name, Transform parent, Vector3 pos, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = SolidMaterial(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>Mặt phẳng nằm ngang không collider (bóng đĩa, lưới, tấm chọn), cạnh size (m).</summary>
        public static GameObject Flat(string name, Transform parent, Vector3 pos, float size, Color tint, Texture2D tex, int tiles = 1)
        {
            var mat = new Material(Transparent()) { color = tint, name = "dravio_flat_" + name };
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = new Vector2(tiles, tiles);
            }
            return FlatWithMaterial(name, parent, pos, new Vector2(size, size), mat);
        }

        static GameObject FlatWithMaterial(string name, Transform parent, Vector3 pos, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        static readonly Dictionary<Color, Material> BuildingSelections = new Dictionary<Color, Material>();
        internal static GameObject BuildingSelection(Transform parent, float size)
        {
            var color = Pal("select", "#F2C94C", .85f);
            if (!BuildingSelections.TryGetValue(color, out var mat) || mat == null)
            {
                mat = new Material(Transparent()) { name = "dravio_building_selection", color = color, mainTexture = RingTexture() };
                BuildingSelections[color] = mat;
            }
            return FlatWithMaterial("Select", parent, new Vector3(0, .03f, 0), new Vector2(size, size), mat);
        }

        // One shared unlit shadow material across all buildings and characters.
        // Soft contact shadows complement tier-limited realtime shadows.
        static Material _contactShadow;
        static float _shadowNight, _shadowRealtime;
        public static Texture2D ContactShadowTexture() => Make("contact_shadow", 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.98f, d));
        });

        public static Material ContactShadowMaterial()
        {
            if (_contactShadow == null)
            {
                _contactShadow = new Material(Transparent())
                {
                    name = "dravio_contact_shadow",
                    mainTexture = ContactShadowTexture(),
                    renderQueue = 3000,
                };
                SetShadowNight(_shadowNight, _shadowRealtime);
            }
            return _contactShadow;
        }
        public static GameObject ContactShadow(Transform parent, Vector2 offset, Vector2 size)
        {
            // Above grid, below the selection ring.
            return FlatWithMaterial("Shadow", parent, new Vector3(offset.x, 0.028f, offset.y), size, ContactShadowMaterial());
        }

        public static void SetShadowNight(float level, float realtime = 0)
        {
            level = Mathf.Clamp01(level);
            if (_contactShadow != null)
            {
                var color = Color.Lerp(new Color(0.20f, 0.22f, 0.13f, 0.44f),
                    new Color(0.07f, 0.12f, 0.21f, 0.24f), level);
                color.a *= Mathf.Lerp(1f, .75f, Mathf.Clamp01(realtime));
                if (_contactShadow.color != color) _contactShadow.color = color;
            }
            _shadowNight = level;
            _shadowRealtime = Mathf.Clamp01(realtime);
        }

        /// <summary>Đĩa mềm (alpha giảm dần ra mép) cho bóng dưới chân và vùng nước nông.</summary>
        public static Texture2D SoftDisc() => Make("disc", 64, (u, v) =>
        {
            float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d));
        });

        /// <summary>Viền vuông bo (tấm chọn công trình, viền vàng UX08).</summary>
        public static Texture2D RingTexture() => Make("ring", 64, (u, v) =>
        {
            float e = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
            return e < 0.09f ? 1f : e < 0.13f ? 0.35f : 0f;
        });

        /// <summary>Shallow water follows the square island coast rather than a circular disc.
        /// Transparent outside, with a soft gradient; does not alter the shoreline geometry.</summary>
        public static Texture2D ShoreGradient() => Make("shore_gradient", 128, (u, v) =>
        {
            float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f;
            float edge = Mathf.Max(x, y);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.76f, 1f, edge));
        });

        /// <summary>Cached low-frequency tonal variation, no per-tile objects.
        /// Uses a neutral texture so approved skin colors remain the base tint.</summary>
        public static Texture2D TerrainTexture(bool sand)
        {
            string key = sand ? "sand_surface" : "grass_surface";
            if (Textures.TryGetValue(key, out var existing) && existing != null) return existing;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "dravio_world_" + key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1), v = y / (float)(size - 1);
                float broad = Mathf.PerlinNoise(13.2f + u * 7f, 31.7f + v * 7f);
                float detail = Mathf.PerlinNoise(51.4f + u * 43f, 9.1f + v * 43f);
                float variation = 0.75f * broad + 0.25f * detail;
                byte tone = (byte)Mathf.RoundToInt(Mathf.Lerp(sand ? 225f : 205f, 255f, variation));
                pixels[y * size + x] = new Color32(tone, tone, tone, 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            Textures[key] = texture;
            return texture;
        }

        /// <summary>A single cached meadow texture: broad color variation, subtle dry
        /// patches and tiny painted grass clusters. All detail is visual, not a road
        /// or a gameplay obstacle. The edge is shaded to meet the darker forest floor.</summary>
        public static Texture2D MeadowTexture()
        {
            const string key = "meadow_surface";
            if (Textures.TryGetValue(key, out var existing) && existing != null) return existing;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "dravio_world_" + key, wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1), v = y / (float)(size - 1);
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                float inward = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.12f, edge));
                float broad = Mathf.PerlinNoise(12.4f + u * 5f, 27.6f + v * 5f);
                float detail = Mathf.PerlinNoise(73f + u * 35f, 19f + v * 35f);
                float dry = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.59f, 0.78f, broad));
                var green = new Color(0.82f + 0.15f * broad, 0.88f + 0.12f * broad, 0.80f + 0.16f * broad);
                var earth = new Color(0.99f, 0.91f, 0.70f);
                var color = Color.Lerp(green, earth, dry * 0.38f);
                color *= Mathf.Lerp(0.78f, 1f, inward) * Mathf.Lerp(0.94f, 1f, detail);
                color.a = 1f;
                pixels[y * size + x] = color;
            }
            // Small deterministic painted clumps, never individual meshes.
            var rng = new System.Random(20261211);
            for (int i = 0; i < 220; i++)
            {
                int x = rng.Next(5, size - 5), y = rng.Next(5, size - 5);
                if (Mathf.PerlinNoise(42f + x * 0.042f, 19f + y * 0.042f) < 0.45f) continue;
                for (int blade = -1; blade <= 1; blade++)
                for (int h = 0; h < 3; h++)
                {
                    int index = (y + h) * size + x + blade * (h + 1);
                    Color c = pixels[index];
                    c = Color.Lerp(c, h == 2 ? new Color(0.96f, 1f, 0.78f) : new Color(0.58f, 0.74f, 0.53f), 0.28f);
                    pixels[index] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            Textures[key] = texture;
            return texture;
        }

        // Per-renderer override: never change a cached material used by buildings.
        public static void ApplyTerrainSurface(Renderer renderer, bool sand, bool meadow = false)
        {
            if (renderer == null || renderer.sharedMaterial == null ||
                !renderer.sharedMaterial.HasProperty("_MainTex")) return;
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetTexture("_MainTex", meadow && !sand ? MeadowTexture() : TerrainTexture(sand));
            renderer.SetPropertyBlock(block);
        }

        /// <summary>Một ô lưới (lặp theo số ô): đường mảnh ở mép.</summary>
        public static Texture2D GridTexture()
        {
            var t = Make("grid", 32, (u, v) => (u < 0.06f || v < 0.06f) ? 1f : 0f);
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        // The arrow marks the front edge even if this type has no 3D mesh.
        public static Texture2D PlacementTexture() => Make("placement_square", 128, (u, v) =>
        {
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            bool arrow = v > .035f && v < .18f && Mathf.Abs(u - .5f) < v - .035f;
            return edge < .032f || arrow ? 1f : .25f;
        });

        static Texture2D Make(string key, int size, System.Func<float, float, float> alpha)
        {
            if (Textures.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                name = "dravio_world_" + key,
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = alpha((x + 0.5f) / size, (y + 0.5f) / size);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
            }
            t.SetPixels32(px);
            t.Apply(true, false);
            Textures[key] = t;
            return t;
        }
    }
}
