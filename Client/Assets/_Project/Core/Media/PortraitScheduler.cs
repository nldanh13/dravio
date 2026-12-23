using System;
using System.Collections.Generic;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Hàng đợi vẽ ảnh chân dung runtime. Luật đã chốt: mỗi frame chỉ vẽ 1–2 ảnh để không giật khi
    /// cuộn danh sách rồng; yêu cầu trùng khóa gộp lại; ảnh rời màn hình thì hủy được trước khi vẽ.
    /// </summary>
    public sealed class PortraitScheduler<TKey>
    {
        public const int MinPerFrame = 1;
        public const int MaxPerFrame = 2;

        readonly LinkedList<TKey> _queue = new LinkedList<TKey>();
        readonly Dictionary<TKey, LinkedListNode<TKey>> _nodes;
        readonly List<TKey> _batch = new List<TKey>(MaxPerFrame);
        int _perFrame;

        public PortraitScheduler(int perFrame = MinPerFrame, IEqualityComparer<TKey> comparer = null)
        {
            _nodes = new Dictionary<TKey, LinkedListNode<TKey>>(comparer ?? EqualityComparer<TKey>.Default);
            PerFrame = perFrame;
        }

        /// <summary>Số ảnh tối đa mỗi frame, luôn kẹp trong 1–2.</summary>
        public int PerFrame
        {
            get => _perFrame;
            set => _perFrame = Math.Max(MinPerFrame, Math.Min(MaxPerFrame, value));
        }

        public int Pending => _queue.Count;

        /// <summary>Xin vẽ. Ưu tiên cao (ô đang hiện) chen lên đầu hàng.</summary>
        public void Request(TKey key, bool urgent = false)
        {
            if (_nodes.TryGetValue(key, out var node))
            {
                if (!urgent) return;
                _queue.Remove(node);
                _queue.AddFirst(node);
                return;
            }
            _nodes[key] = urgent ? _queue.AddFirst(key) : _queue.AddLast(key);
        }

        public bool Cancel(TKey key)
        {
            if (!_nodes.TryGetValue(key, out var node)) return false;
            _queue.Remove(node);
            _nodes.Remove(key);
            return true;
        }

        /// <summary>
        /// Gọi mỗi frame; trả về các khóa được vẽ trong frame này (≤ PerFrame). Danh sách dùng lại để khung không có ảnh
        /// chờ không cấp phát: chỉ đọc trước lần gọi sau.
        /// </summary>
        public List<TKey> Tick()
        {
            _batch.Clear();
            while (_batch.Count < _perFrame && _queue.First != null)
            {
                var key = _queue.First.Value;
                _queue.RemoveFirst();
                _nodes.Remove(key);
                _batch.Add(key);
            }
            return _batch;
        }
    }
}
