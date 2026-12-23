using System;
using System.Collections.Generic;
using Dravio.Core.Procedural;
using UnityEngine;

namespace Dravio.UI.World
{
    /// <summary>
    /// Hình kẻ địch cho bản đồ và màn chuẩn bị PvE, vẽ một lần từ đúng mô hình 3D đứng trên sân đấu (Cua cát là cua cát).
    /// Như <see cref="BuildingMiniature"/>: không camera, không RenderTexture, giữ trong bộ nhớ đệm.
    /// </summary>
    public static class EnemyMiniature
    {
        const int Size = 192, Scale = 2, Canvas = Size * Scale;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static readonly V3 Eye = new V3(.48f, .46f, 1).Normalized;
        static readonly V3 Right = V3.Cross(V3.Up, Eye).Normalized;
        static readonly V3 Up = V3.Cross(Eye, Right);
        static readonly V3 Sun = new V3(-.45f, 1, .6f).Normalized;

        /// <summary>Null khi bản dựng không có mô hình kẻ địch; nơi gọi giữ chip nguyên tố.</summary>
        public static Sprite Get(string enemyId)
        {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
            if (string.IsNullOrEmpty(enemyId)) return null;
            string key = Theme.Skin.Id + ":" + enemyId;
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var rig = IslandBattleFoes.Build(enemyId);
            var tris = new List<(V3 a, V3 b, V3 c, Color32 paint)>();
            Color Tint(string part) => IslandBattleFoes.Tint(enemyId, part);
            Add(tris, rig.Body, V3.Zero, Tint);
            Add(tris, rig.Tail, rig.TailPivot, Tint);
            Add(tris, rig.WingL, rig.WingLPivot, Tint);
            Add(tris, rig.WingR, rig.WingRPivot, Tint);
            Add(tris, rig.Head, rig.HeadPivot, Tint);
            // Hàm nằm trong hệ tọa độ của đầu khi đầu tách rời.
            Add(tris, rig.Jaw, rig.Head != null ? rig.HeadPivot + rig.JawPivot : rig.JawPivot, Tint);
            if (tris.Count == 0) return null;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                { name = "Enemy_" + enemyId, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(Raster(tris));
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            return Cache[key] = sprite;
#else
            return null;
#endif
        }

        static void Add(List<(V3 a, V3 b, V3 c, Color32 paint)> tris, ProcMesh mesh, V3 at, Func<string, Color> tint)
        {
            if (mesh == null) return;
            foreach (string material in mesh.Keys)
            {
                var paint = tint(material);
                var points = mesh.Parts[material];
                for (int i = 0; i + 2 < points.Count; i += 3)
                {
                    var normal = V3.Cross(points[i + 1] - points[i], points[i + 2] - points[i]).Normalized;
                    if (V3.Dot(normal, Eye) <= 0) continue;
                    Color lit = paint * (.74f + .5f * Mathf.Max(0, V3.Dot(normal, Sun)));
                    lit.a = 1;
                    tris.Add((Project(points[i] + at), Project(points[i + 1] + at), Project(points[i + 2] + at), lit));
                }
            }
        }

        static V3 Project(V3 p) => new V3(V3.Dot(p, Right), V3.Dot(p, Up), V3.Dot(p, Eye));

        /// <summary>Vẽ gấp đôi cỡ rồi gộp 2 × 2 để mép không răng cưa.</summary>
        static Color32[] Raster(List<(V3 a, V3 b, V3 c, Color32 paint)> tris)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var t in tris)
            foreach (var p in new[] { t.a, t.b, t.c })
            {
                minX = Mathf.Min(minX, p.X); maxX = Mathf.Max(maxX, p.X);
                minY = Mathf.Min(minY, p.Y); maxY = Mathf.Max(maxY, p.Y);
            }
            float scale = (Canvas - 8) / Mathf.Max(.01f, Mathf.Max(maxX - minX, maxY - minY));
            float midX = (minX + maxX) * .5f, midY = (minY + maxY) * .5f;
            V3 Fit(V3 p) => new V3(Canvas / 2f + scale * (p.X - midX), Canvas / 2f + scale * (p.Y - midY), p.Z);
            var big = new Color32[Canvas * Canvas];
            var depths = new float[big.Length];
            foreach (var t in tris) BuildingMiniature.Draw(Fit(t.a), Fit(t.b), Fit(t.c), t.paint, big, depths, Canvas);

            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int r = 0, g = 0, b = 0, n = 0;
                for (int k = 0; k < Scale * Scale; k++)
                {
                    var c = big[(y * Scale + k / Scale) * Canvas + x * Scale + k % Scale];
                    if (c.a == 0) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
                if (n > 0) pixels[y * Size + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(255 * n / (Scale * Scale)));
            }
            return pixels;
        }
    }
}
