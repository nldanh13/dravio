using System.IO;
using Dravio.Core.Skin;
using UnityEditor;
using UnityEngine;

namespace Dravio.Editor
{
    /// <summary>
    /// PNG trong <c>Resources/Skins/&lt;id&gt;/</c> tự nhập thành Sprite đúng chuẩn slot: không mipmap, PPU theo hệ số 1×/2×/3×
    /// (để 1 px art 1× = 1 dp), border 9-slice lấy từ SkinCatalog nhân hệ số. Người làm art không phải chỉnh tay.
    /// Kiểm duyệt (sha256, người duyệt) vẫn do skin.txt + Client/tools/check-skins.mjs quyết định.
    /// </summary>
    public sealed class SkinTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Skins/") || !path.EndsWith(".png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;

            string slot = Path.GetFileNameWithoutExtension(path);
            var def = SkinCatalog.Get(slot);
            if (def == null || !TryReadPngSize(path, out int w, out int h)) return;
            int scale = Mathf.Clamp(Mathf.RoundToInt((float)w / def.Width), 1, 3);
            importer.spritePixelsPerUnit = 100f * scale;
            float b = def.Border * scale;
            importer.spriteBorder = def.Kind == SlotKind.Frame9 ? new Vector4(b, b, b, b) : Vector4.zero;
        }

        /// <summary>Đọc rộng/cao từ khối IHDR (byte 16–23, big-endian) mà không cần nạp ảnh.</summary>
        static bool TryReadPngSize(string path, out int w, out int h)
        {
            w = h = 0;
            try
            {
                using (var f = File.OpenRead(path))
                {
                    var buf = new byte[24];
                    if (f.Read(buf, 0, 24) < 24) return false;
                    w = buf[16] << 24 | buf[17] << 16 | buf[18] << 8 | buf[19];
                    h = buf[20] << 24 | buf[21] << 16 | buf[22] << 8 | buf[23];
                    return w > 0 && h > 0;
                }
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
