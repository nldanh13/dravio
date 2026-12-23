using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Dravio.Editor
{
    /// <summary>
    /// Ép chuẩn nhập ảnh và âm thanh ngay lúc import để một tệp quên nén không làm sập máy Android 4 GB.
    /// Luật đọc từ <c>Client/tools/asset-import-rules.json</c>; CI kiểm lại .meta bằng
    /// <c>tools/check-asset-imports.mjs</c>. Skin UI do <see cref="SkinTextureImporter"/> lo, ở đây chỉ tắt Read/Write và chặn ảnh gốc quá lớn.
    /// Ảnh cần đọc pixel lúc chạy phải nằm trong thư mục <c>ReadWrite/</c>.
    /// </summary>
    public sealed class DravioAssetImportRules : AssetPostprocessor
    {
        [Serializable] sealed class TextureRule { public string name, match, android; public bool sprite, mipmaps; public int maxSize; }
        [Serializable] sealed class AudioRule { public string name, match, loadType, compression; public float quality; public string[] sources; }
        [Serializable] sealed class SkinRule { public string path; public int maxSourcePixels; }
        [Serializable] sealed class Rules
        {
            public int maxSourcePixels;
            public string readWriteFolder;
            public SkinRule skins;
            public TextureRule[] textures;
            public AudioRule[] audio;
        }

        static Rules _rules;

        static Rules Load()
        {
            if (_rules != null) return _rules;
            string file = Path.Combine(Application.dataPath, "..", "tools", "asset-import-rules.json");
            _rules = JsonUtility.FromJson<Rules>(File.ReadAllText(file));
            return _rules;
        }

        static bool Owned(string path) => path.StartsWith("Assets/", StringComparison.Ordinal);

        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!Owned(path)) return;
            var rules = Load();
            var importer = (TextureImporter)assetImporter;
            bool readWrite = path.Contains(rules.readWriteFolder);
            if (!readWrite) importer.isReadable = false;

            // Định dạng, mipmap và 9-slice của skin do SkinTextureImporter quyết định.
            if (path.StartsWith(rules.skins.path, StringComparison.Ordinal)) return;

            var rule = Array.Find(rules.textures, r => path.Contains(r.match)); // Nhóm cuối có match rỗng.
            if (rule.sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
            }
            bool ui = rule.sprite || importer.textureType == TextureImporterType.Sprite
                || importer.textureType == TextureImporterType.GUI;
            importer.mipmapEnabled = !ui && rule.mipmaps;
            if (!rule.sprite && importer.textureType == TextureImporterType.Sprite)
            {
                // Sprite đặt trong thế giới: lưới cắt sát viền để GPU không tô vùng trong suốt (overdraw).
                var s = new TextureImporterSettings();
                importer.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.Tight;
                importer.SetTextureSettings(s);
            }
            importer.maxTextureSize = Mathf.Min(importer.maxTextureSize, rule.maxSize);

            var android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = rule.maxSize;
            android.format = (TextureImporterFormat)Enum.Parse(typeof(TextureImporterFormat), rule.android);
            importer.SetPlatformTextureSettings(android);
        }

        void OnPostprocessTexture(Texture2D texture)
        {
            string path = assetPath.Replace('\\', '/');
            if (!Owned(path)) return;
            var rules = Load();
            int limit = path.StartsWith(rules.skins.path, StringComparison.Ordinal) ? rules.skins.maxSourcePixels : rules.maxSourcePixels;
            // Kích thước ảnh gốc, không phải sau khi maxTextureSize đã thu nhỏ.
            ((TextureImporter)assetImporter).GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width > limit || height > limit)
                Debug.LogError($"[Dravio] {path}: {width}x{height} vượt {limit}px. Hãy thu nhỏ ảnh gốc trước khi nhập.");
        }

        void OnPreprocessAudio()
        {
            string path = assetPath.Replace('\\', '/');
            if (!Owned(path)) return;
            var rules = Load();
            var rule = Array.Find(rules.audio, r => path.Contains(r.match)); // Nhóm cuối có match rỗng.
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = (AudioClipLoadType)Enum.Parse(typeof(AudioClipLoadType), rule.loadType);
            settings.compressionFormat = (AudioCompressionFormat)Enum.Parse(typeof(AudioCompressionFormat), rule.compression);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (Array.IndexOf(rule.sources, ext) < 0)
                Debug.LogError($"[Dravio] {path}: nhóm {rule.name} cần tệp nguồn {string.Join(" hoặc ", rule.sources)} (MP3 có khoảng lặng đầu/cuối, lặp sẽ bị tạch).");
            settings.quality = rule.quality;
            settings.preloadAudioData = settings.loadType != AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.ClearSampleSettingOverride("Android");
            importer.loadInBackground = settings.loadType == AudioClipLoadType.Streaming;
        }
    }
}
