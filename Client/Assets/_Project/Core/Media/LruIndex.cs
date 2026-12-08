using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Chỉ mục LRU theo dung lượng cho cache ảnh chân dung trên đĩa. Chỉ giữ khóa, kích thước và thứ tự dùng;
    /// việc ghi/xóa file do lớp gọi làm theo danh sách bị loại. Lưu được ra văn bản để giữ qua các phiên.
    /// </summary>
    public sealed class LruIndex
    {
        readonly LinkedList<(string key, long bytes)> _order = new LinkedList<(string, long)>();
        readonly Dictionary<string, LinkedListNode<(string key, long bytes)>> _map =
            new Dictionary<string, LinkedListNode<(string, long)>>(StringComparer.Ordinal);

        public long CapacityBytes { get; }
        public long UsedBytes { get; private set; }
        public int Count => _map.Count;

        public LruIndex(long capacityBytes)
        {
            if (capacityBytes <= 0) throw new ArgumentOutOfRangeException(nameof(capacityBytes));
            CapacityBytes = capacityBytes;
        }

        public bool Contains(string key) => _map.ContainsKey(key);

        /// <summary>Đánh dấu vừa dùng. Trả về false nếu chưa có.</summary>
        public bool Touch(string key)
        {
            if (!_map.TryGetValue(key, out var node)) return false;
            _order.Remove(node);
            _order.AddFirst(node);
            return true;
        }

        /// <summary>
        /// Thêm hoặc cập nhật một mục; trả về các khóa bị loại (cũ nhất trước) để xóa file.
        /// Một mục lớn hơn cả dung lượng thì không giữ và được trả về luôn.
        /// </summary>
        public List<string> Put(string key, long bytes)
        {
            if (bytes < 0) throw new ArgumentOutOfRangeException(nameof(bytes));
            var evicted = new List<string>();
            Remove(key);
            if (bytes > CapacityBytes)
            {
                evicted.Add(key);
                return evicted;
            }
            _map[key] = _order.AddFirst((key, bytes));
            UsedBytes += bytes;
            while (UsedBytes > CapacityBytes && _order.Last != null)
            {
                var last = _order.Last.Value;
                Remove(last.key);
                evicted.Add(last.key);
            }
            return evicted;
        }

        public bool Remove(string key)
        {
            if (!_map.TryGetValue(key, out var node)) return false;
            _order.Remove(node);
            _map.Remove(key);
            UsedBytes -= node.Value.bytes;
            return true;
        }

        /// <summary>Ghi chỉ mục: mỗi dòng "key\tbytes", mới dùng nhất trước.</summary>
        public string Serialize()
        {
            var sb = new StringBuilder();
            foreach (var (key, bytes) in _order)
                sb.Append(key).Append('\t').Append(bytes.ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        /// <summary>Đọc lại chỉ mục; dòng hỏng bị bỏ qua. Trả về khóa bị loại nếu dung lượng mới nhỏ hơn.</summary>
        public List<string> Load(string text)
        {
            var evicted = new List<string>();
            if (string.IsNullOrEmpty(text)) return evicted;
            var lines = text.Split('\n');
            // Mới nhất đứng đầu file, nên nạp từ cuối lên để giữ đúng thứ tự.
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                var parts = lines[i].Split('\t');
                if (parts.Length != 2 || parts[0].Length == 0) continue;
                if (!long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var bytes)) continue;
                evicted.AddRange(Put(parts[0], bytes));
            }
            return evicted;
        }
    }
}
