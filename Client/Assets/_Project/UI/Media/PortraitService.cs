using System;
using System.Collections.Generic;
using System.IO;
using Dravio.Core.Media;
using Dravio.Core.Skin;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.Media
{
    /// <summary>Thông số để vẽ một ảnh chân dung. Khóa cache đổi khi bất kỳ trường nào đổi.</summary>
    public struct PortraitRecipe
    {
        public string SpeciesId;
        public string FormId;
        public string Element;
        public string Rarity;
        public int SizePx;

        public string Key => $"v1_{SpeciesId}_{FormId}_{Element}_{Rarity}_{SizePx}";
    }

    /// <summary>Mã hóa ảnh cache trên đĩa. Định dạng theo cấu hình nền tảng (UX10: WebP/ETC2), không hardcode.</summary>
    public interface IPortraitCodec
    {
        string Extension { get; }
        byte[] Encode(Texture2D tex);
        bool Decode(byte[] data, Texture2D into);
    }

    /// <summary>Codec tạm cho khung UI: PNG có sẵn trong Unity. Thay qua lớp Platform khi chốt WebP/ETC2.</summary>
    public sealed class PngCodec : IPortraitCodec
    {
        public string Extension => ".png";
        public byte[] Encode(Texture2D tex) => tex.EncodeToPNG();
        public bool Decode(byte[] data, Texture2D into) => into.LoadImage(data, false);
    }

    /// <summary>
    /// Ảnh chân dung runtime: tối đa 1–2 ảnh mỗi frame (PortraitScheduler), cache LRU trong bộ nhớ và trên đĩa.
    /// Bản khung vẽ ảnh giữ chỗ theo màu nguyên tố/độ hiếm; khi có mô hình 3D thì phần Render chụp RenderTexture
    /// từ camera chân dung (UX10), các luật hàng đợi và cache giữ nguyên.
    /// </summary>
    public sealed class PortraitService : MonoBehaviour
    {
        [Range(1, 2)] public int PerFrame = 1;
        public long MemoryBudgetBytes = 16L * 1024 * 1024;
        public long DiskBudgetBytes = 32L * 1024 * 1024;

        readonly PortraitScheduler<string> _queue = new PortraitScheduler<string>();
        readonly Dictionary<string, PortraitRecipe> _recipes = new Dictionary<string, PortraitRecipe>();
        readonly Dictionary<string, List<Image>> _waiting = new Dictionary<string, List<Image>>();
        readonly Dictionary<string, Sprite> _memory = new Dictionary<string, Sprite>();
        LruIndex _memoryLru;
        LruIndex _diskLru;
        IPortraitCodec _codec;
        string _dir;
        bool _indexDirty;
        float _indexSaveTimer;
        // Ghi/xóa tệp cache chạy nền theo thứ tự; luồng chính chỉ mã hóa ảnh và cập nhật LRU.
        readonly BackgroundWriter _writer = new BackgroundWriter();
        int _reportedFailures;

        public int RenderedThisSession { get; private set; }
        public int LoadedFromDisk { get; private set; }

        public void Init(IPortraitCodec codec, string directory)
        {
            _codec = codec;
            _dir = directory;
            _memoryLru = new LruIndex(MemoryBudgetBytes);
            _diskLru = new LruIndex(DiskBudgetBytes);
            try
            {
                Directory.CreateDirectory(_dir);
                var indexPath = Path.Combine(_dir, "index.txt");
                if (File.Exists(indexPath))
                    foreach (var key in _diskLru.Load(File.ReadAllText(indexPath))) DeleteFile(key);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Portrait] Không mở được cache đĩa, chỉ dùng bộ nhớ: " + e.Message);
                _dir = null;
            }
        }

        /// <summary>Xin ảnh cho một Image. Có sẵn trong bộ nhớ thì gán ngay; không thì xếp hàng.</summary>
        public void Request(PortraitRecipe recipe, Image target, bool urgent = false)
        {
            if (target == null) return;
            // The same Image can be rebound while an earlier request is queued. Cancel its old binding
            // before using approved art, a cache hit, or queuing the new recipe.
            string oldKey = null;
            foreach (var pair in _waiting)
                if (pair.Key != recipe.Key && pair.Value.Remove(target) && pair.Value.Count == 0)
                {
                    // One target belongs to at most one pending recipe after this change.
                    oldKey = pair.Key;
                    break;
                }
            if (oldKey != null)
            {
                _waiting.Remove(oldKey);
                _recipes.Remove(oldKey);
                _queue.Cancel(oldKey);
            }
            // Chân dung loài từ skin (đã duyệt) thắng ảnh vẽ thủ tục; không cache đĩa vì đã là asset.
            if (recipe.SpeciesId != null && Skin.Apply(target, SkinCatalog.SpeciesPortraitPrefix + recipe.SpeciesId))
            {
                target.preserveAspect = true;
                return;
            }
            string key = recipe.Key;
            if (_memory.TryGetValue(key, out var sprite) && sprite != null)
            {
                _memoryLru.Touch(key);
                target.sprite = sprite;
                target.color = Color.white;
                return;
            }
            _recipes[key] = recipe;
            if (!_waiting.TryGetValue(key, out var list)) _waiting[key] = list = new List<Image>();
            if (!list.Contains(target)) list.Add(target);
            _queue.Request(key, urgent);
        }

        void Update()
        {
            _queue.PerFrame = PerFrame;
            foreach (var key in _queue.Tick())
            {
                if (!_waiting.TryGetValue(key, out var targets)) continue;
                _waiting.Remove(key);
                targets.RemoveAll(t => t == null);
                var recipe = _recipes[key];
                _recipes.Remove(key);
                if (targets.Count == 0) continue; // ô đã rời màn hình: bỏ, không vẽ phí.
                var sprite = LoadOrRender(key, recipe);
                foreach (var t in targets)
                {
                    t.sprite = sprite;
                    t.color = Color.white;
                }
            }

            if (_indexDirty && (_indexSaveTimer += Time.unscaledDeltaTime) > 2f) SaveIndex();
        }

        Sprite LoadOrRender(string key, PortraitRecipe r)
        {
            Texture2D tex = null;
            if (_dir != null && _diskLru.Contains(key))
            {
                try
                {
                    var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (_codec.Decode(File.ReadAllBytes(PathFor(key)), t))
                    {
                        tex = t;
                        _diskLru.Touch(key);
                        _indexDirty = true;
                        LoadedFromDisk++;
                    }
                    else Destroy(t);
                }
                catch (IOException)
                {
                    _diskLru.Remove(key);
                }
            }
            if (tex == null)
            {
                tex = Render(r);
                RenderedThisSession++;
                SaveToDisk(key, tex);
            }
            tex.name = "portrait_" + key;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = tex.name;
            _memory[key] = sprite;
            foreach (var evicted in _memoryLru.Put(key, (long)tex.width * tex.height * 4)) Unload(evicted);
            return sprite;
        }

        void Unload(string key)
        {
            if (!_memory.TryGetValue(key, out var s)) return;
            _memory.Remove(key);
            if (s != null)
            {
                Destroy(s.texture);
                Destroy(s);
            }
        }

        void SaveToDisk(string key, Texture2D tex)
        {
            if (_dir == null) return;
            try
            {
                var bytes = _codec.Encode(tex);
                string path = PathFor(key), tmp = path + ".tmp";
                _writer.Enqueue(() =>
                {
                    File.WriteAllBytes(tmp, bytes);
                    if (File.Exists(path)) File.Delete(path);
                    File.Move(tmp, path); // ghi atomic: file tạm rồi đổi tên
                });
                foreach (var evicted in _diskLru.Put(key, bytes.Length)) DeleteFile(evicted);
                _indexDirty = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Portrait] Mã hóa cache lỗi: " + e.Message);
            }
        }

        void SaveIndex()
        {
            _indexDirty = false;
            _indexSaveTimer = 0;
            if (_dir == null) return;
            string index = _diskLru.Serialize(), path = Path.Combine(_dir, "index.txt");
            _writer.Enqueue(() => File.WriteAllText(path, index));
            if (_writer.Failures != _reportedFailures)
            {
                _reportedFailures = _writer.Failures;
                Debug.LogWarning("[Portrait] Ghi cache lỗi: " + _writer.LastError);
            }
        }

        // Hệ điều hành có thể dừng tiến trình khi app ở nền: chờ hàng ghi ngắn gọn rồi trả lại ngay.
        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            if (_indexDirty) SaveIndex();
            _writer.Flush(500);
        }

        void OnDestroy()
        {
            if (_indexDirty) SaveIndex();
            _writer.Flush(500);
        }

        string PathFor(string key) => Path.Combine(_dir, key + _codec.Extension);

        void DeleteFile(string key)
        {
            var p = PathFor(key);
            _writer.Enqueue(() => { if (File.Exists(p)) File.Delete(p); });
        }

        /// <summary>Ảnh giữ chỗ: nền chuyển màu theo nguyên tố + vòng theo độ hiếm + bóng tròn đơn giản.</summary>
        static Texture2D Render(PortraitRecipe r)
        {
            int n = Mathf.Clamp(r.SizePx, 32, 512);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color top = Tokens.Element(r.Element);
            Color bottom = Color.Lerp(top, Tokens.BgPanelOpaque, 0.65f);
            Color ring = Tokens.Rarity(r.Rarity);
            var px = new Color32[n * n];
            float c = (n - 1) / 2f;
            // Hạt giống theo loài để mỗi loài có dáng khác nhau một chút.
            int seed = 17;
            foreach (char ch in r.SpeciesId ?? "") seed = seed * 31 + ch; // băm ổn định giữa các lần chạy
            float bodyX = c + ((seed & 15) - 7) * n / 160f;
            float bodyR = n * (0.26f + ((seed >> 4) & 7) / 100f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float t = (float)y / (n - 1);
                Color col = Color.Lerp(bottom, top, t);
                float dx = x - bodyX, dy = y - c * 0.85f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < bodyR) col = Color.Lerp(col, Color.white, 0.18f * (1f - d / bodyR));
                float hx = x - (bodyX + bodyR * 0.55f), hy = y - (c * 0.85f + bodyR * 0.9f);
                if (Mathf.Sqrt(hx * hx + hy * hy) < bodyR * 0.45f) col = Color.Lerp(col, Color.white, 0.22f);
                float edge = Mathf.Max(Mathf.Abs(x - c), Mathf.Abs(y - c));
                if (edge > c - n * 0.03f) col = ring;
                px[y * n + x] = col;
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }
    }
}
