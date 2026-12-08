using System.Collections.Generic;

namespace Dravio.Core.Navigation
{
    /// <summary>
    /// Hàng đợi hộp thoại L4: một hộp hiện mỗi lúc, các hộp sau chờ (H01 §1 DialogQueue).
    /// </summary>
    public sealed class DialogQueue<T> where T : class
    {
        readonly Queue<T> _waiting = new Queue<T>();

        public T Current { get; private set; }
        public int Waiting => _waiting.Count;

        /// <summary>Trả về true nếu hộp được hiện ngay.</summary>
        public bool Enqueue(T dialog)
        {
            if (Current == null)
            {
                Current = dialog;
                return true;
            }
            _waiting.Enqueue(dialog);
            return false;
        }

        /// <summary>Đóng hộp hiện tại, trả về hộp kế (nếu có) để hiện.</summary>
        public T CloseCurrent()
        {
            Current = _waiting.Count > 0 ? _waiting.Dequeue() : null;
            return Current;
        }
    }

    /// <summary>
    /// Toast C-17: tối đa 2 cùng lúc; toast mới đẩy toast cũ nhất ra.
    /// </summary>
    public sealed class ToastSlots<T> where T : class
    {
        public const int MaxVisible = 2;
        readonly List<T> _visible = new List<T>(MaxVisible);

        public IReadOnlyList<T> Visible => _visible;

        /// <summary>Thêm toast; trả về toast bị đẩy ra (hoặc null).</summary>
        public T Add(T toast)
        {
            T evicted = null;
            if (_visible.Count >= MaxVisible)
            {
                evicted = _visible[0];
                _visible.RemoveAt(0);
            }
            _visible.Add(toast);
            return evicted;
        }

        public bool Remove(T toast) => _visible.Remove(toast);
    }
}
