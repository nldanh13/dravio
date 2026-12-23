using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace Dravio.ArtReview
{
    /// <summary>
    /// Danh sách asset được đưa vào Alpha: <c>Client/tools/alpha-art.json</c>, nằm ngoài Assets nên không vào bản build.
    /// Dấu gắn với nội dung model, vật liệu, texture và cài đặt nhập; sửa bất kỳ tệp nào thì phải duyệt lại.
    /// Không thay trường approved_assets trong GameData.
    /// </summary>
    public static class AlphaMarks
    {
        [Serializable]
        public sealed class Mark { public string id, path, sha256, by, on; }

        [Serializable]
        sealed class Book { public List<Mark> items = new List<Mark>(); }

        static string StorePath => Path.Combine(Application.dataPath, "..", "tools", "alpha-art.json");

        static Book Load() => File.Exists(StorePath) ? JsonUtility.FromJson<Book>(File.ReadAllText(StorePath)) ?? new Book() : new Book();

        static void Save(Book book)
        {
            book.items.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            File.WriteAllText(StorePath, JsonUtility.ToJson(book, true).Replace("\r\n", "\n") + "\n");
        }

        public static Mark Get(AlphaArtItem item) => Load().items.Find(m => m.id == item.Id);

        public static bool IsCurrent(Mark mark) => mark != null && File.Exists(mark.path) && mark.sha256 == Hash(mark.path);

        /// <summary>Kiểm lại ngay lúc bấm; chỉ asset PASS mới được ghi.</summary>
        public static ArtReport Approve(AlphaArtItem item, string path, string reviewer)
        {
            var report = ArtProbe.Review(item, path);
            if (!report.Passed) return report;
            var book = Load();
            book.items.RemoveAll(m => m.id == item.Id);
            book.items.Add(new Mark
            {
                id = item.Id, path = path, sha256 = Hash(path), by = reviewer.Trim(),
                on = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            });
            Save(book);
            return report;
        }

        public static void Remove(AlphaArtItem item)
        {
            var book = Load();
            if (book.items.RemoveAll(m => m.id == item.Id) > 0) Save(book);
        }

        static string Hash(string path)
        {
            using (var sha = SHA256.Create())
            using (var all = new MemoryStream())
            {
                foreach (string file in ArtProbe.Dependencies(path))
                    foreach (string part in new[] { file, file + ".meta" })
                    {
                        if (!File.Exists(part)) continue;
                        byte[] bytes = File.ReadAllBytes(part);
                        // Git trên Windows có thể đổi xuống dòng của tệp chữ: bỏ CR để hai máy ra cùng mã.
                        bool text = part.EndsWith(".meta", StringComparison.Ordinal) || part.EndsWith(".mat", StringComparison.Ordinal)
                            || part.EndsWith(".prefab", StringComparison.Ordinal) || part.EndsWith(".anim", StringComparison.Ordinal)
                            || part.EndsWith(".controller", StringComparison.Ordinal);
                        if (text) bytes = Array.FindAll(bytes, b => b != (byte)'\r');
                        byte[] one = sha.ComputeHash(bytes);
                        all.Write(one, 0, one.Length);
                    }
                return BitConverter.ToString(sha.ComputeHash(all.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
