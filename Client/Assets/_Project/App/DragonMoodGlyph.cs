#if UNITY_EDITOR
using System.Collections.Generic;
using Dravio.Domain.Presenters;
using UnityEngine;

namespace Dravio.App
{
    // White silhouettes tinted by the current skin. Rasterize only on first
    // use so no font glyphs, emoji support or extra art slots are required.
    static class DragonMoodGlyph
    {
        static readonly Dictionary<IslandDragonMood, Sprite> Cache = new Dictionary<IslandDragonMood, Sprite>();

        public static Sprite Get(IslandDragonMood mood)
        {
            if (mood == IslandDragonMood.Resting || mood == IslandDragonMood.Tired) mood = IslandDragonMood.Sleeping;
            if (mood == IslandDragonMood.Eating) mood = IslandDragonMood.Hungry;
            if (Cache.TryGetValue(mood, out var glyph) && glyph != null) return glyph;

            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DragonMood_" + mood, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size * 2 - 1, v = (y + .5f) / size * 2 - 1;
                float coverage = Mathf.Clamp01(.5f - Edge(mood, u, v) * size / 2);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(coverage * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            glyph = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            glyph.name = texture.name;
            Cache[mood] = glyph;
            return glyph;
        }

        static float Circle(float x, float y, float radius) => Mathf.Sqrt(x * x + y * y) - radius;
        static float Spark(float x, float y, float radius) => Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)) - Mathf.Sqrt(radius);

        // Negative inside the shape. Coordinates run from -1 to 1 with Y up.
        static float Edge(IslandDragonMood mood, float x, float y)
        {
            float u = Mathf.Abs(x), v = Mathf.Abs(y);
            switch (mood)
            {
                case IslandDragonMood.Sick: // cross
                    return Mathf.Max(Mathf.Max(u, v) - .82f, Mathf.Min(u, v) - .26f);
                case IslandDragonMood.Hungry: // fruit with a diagonal leaf
                    return Mathf.Min(Circle(u - .25f, (y + .2f) * .85f, .55f),
                        Circle(x + y - .93f, (y - x - .4f) * 2.3f, .44f));
                case IslandDragonMood.Happy: // heart
                    return Mathf.Min(Circle(u - .38f, y - .29f, .51f), Mathf.Max(u - y - .81f, y));
                case IslandDragonMood.Sleeping: // crescent
                    return Mathf.Max(Circle(x, y, .86f), -Circle(x - .38f, y - .32f, .77f));
                default: // paired sparks
                    return Mathf.Min(Spark(x + .23f, y + .16f, .71f), Spark(x - .52f, y - .5f, .4f));
            }
        }
    }
}
#endif
