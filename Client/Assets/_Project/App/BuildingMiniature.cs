#if UNITY_EDITOR
using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.Domain.State;
using Dravio.UI.Theme;
using Dravio.UI.World;
using UnityEngine;

namespace Dravio.App
{
    // Bake each level-one island mesh once. No extra camera, scene objects,
    // layer changes or render textures while scrolling through the catalogue.
    internal static class BuildingMiniature
    {
        const int Size = 128;
        static readonly Dictionary<(string skin, string type), Sprite> Cache = new Dictionary<(string, string), Sprite>();
        static readonly V3 Eye = new V3(.72f, .87f, 1).Normalized;
        static readonly V3 Right = V3.Cross(V3.Up, Eye).Normalized;
        static readonly V3 Up = V3.Cross(Eye, Right);
        static readonly V3 Sun = new V3(-.45f, 1, .5f).Normalized;

        public static Sprite Get(BuildingDef definition)
        {
            string type = definition.TypeId;
            var key = (Skin.Id, type);
            if (Cache.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            // Same wall and roof palette slots and defaults as IslandWorld.
            (string wall, string roof) palette = type switch
            {
                "BLD_004" => ("#E9DDB8", "#9CBF4E"),
                "BLD_005" => ("#C99A67", "#6E4A2A"),
                "BLD_006" => ("#B9C1C7", "#6F7A83"),
                "BLD_007" => ("#E5D6A6", "#D9A93A"),
                "BLD_008" => ("#D7C9A9", "#4F7C93"),
                _ => default
            };
            if (palette.wall == null) return null;
            var wall = WorldKit.Pal("wall." + type, palette.wall);
            var roof = Tokens.Pal("building." + type, palette.roof);
            var mesh = BuildingShapes.Build(type, definition.Footprint, 1);
            var min = new V3(float.MaxValue, float.MaxValue, 0);
            var max = new V3(float.MinValue, float.MinValue, 0);
            foreach (var vertices in mesh.Parts.Values)
            foreach (var point in vertices)
            {
                float x = V3.Dot(point, Right), y = V3.Dot(point, Up);
                min = new V3(Mathf.Min(min.X, x), Mathf.Min(min.Y, y), 0);
                max = new V3(Mathf.Max(max.X, x), Mathf.Max(max.Y, y), 0);
            }
            var mid = (min + max) * .5f;
            float scale = (Size - 4) / Mathf.Max(max.X - min.X, max.Y - min.Y);
            V3 Project(V3 p) => new V3(Size / 2 + scale * (V3.Dot(p, Right) - mid.X),
                Size / 2 + scale * (V3.Dot(p, Up) - mid.Y), V3.Dot(p, Eye));

            var pixels = new Color32[Size * Size];
            var depths = new float[pixels.Length];
            foreach (string material in mesh.Keys)
            {
                var paint = MeshKit.Building(material, wall, roof);
                var points = mesh.Parts[material];
                for (int i = 0; i < points.Count; i += 3)
                {
                    var a = points[i]; var b = points[i + 1]; var c = points[i + 2];
                    var normal = V3.Cross(b - a, c - a).Normalized;
                    if (V3.Dot(normal, Eye) <= 0) continue;
                    Color lit = paint * (.76f + .46f * Mathf.Max(0, V3.Dot(normal, Sun)));
                    lit.a = 1;
                    Draw(Project(a), Project(b), Project(c), lit, pixels, depths);
                }
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Catalog_" + type, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            return Cache[key] = sprite;
        }

        // Barycentric depth keeps trim, roofs and props in front of the right walls.
        static void Draw(V3 a, V3 b, V3 c, Color32 paint, Color32[] pixels, float[] depths)
        {
            var u = b - a; var v = c - a;
            float area = u.X * v.Y - u.Y * v.X;
            if (area < .0001f) return;
            int x0 = (int)Mathf.Min(a.X, Mathf.Min(b.X, c.X)), x1 = (int)Mathf.Max(a.X, Mathf.Max(b.X, c.X));
            int y0 = (int)Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)), y1 = (int)Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + .5f - a.X, dy = y + .5f - a.Y;
                float s = (dx * v.Y - dy * v.X) / area, t = (dy * u.X - dx * u.Y) / area;
                if (s < 0 || t < 0 || s + t > 1) continue;
                float z = a.Z + s * u.Z + t * v.Z;
                int index = y * Size + x;
                if (pixels[index].a != 0 && depths[index] >= z) continue;
                depths[index] = z;
                pixels[index] = paint;
            }
        }
    }
}
#endif
