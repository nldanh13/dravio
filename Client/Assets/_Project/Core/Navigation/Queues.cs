using System.Collections.Generic;

namespace Dravio.Core.Navigation
{
    /// <summary>
    /// Thứ tự ưu tiên hộp thoại. Số lớn hiện trước; cùng mức thì theo thứ tự đến.
    /// Hộp đang hiện không bị hộp mới chen ngang, để không khóa cảm ứng giữa thao tác.
    /// </summary>
    public static class DialogPriority
    {
        /// <summary>Thông tin thụ động: chào mừng trở lại, tin tức, biểu ngữ.</summary>
        public const int Notice = 0;
        /// <summary>Phần thưởng đã được máy chủ xác nhận.</summary>
        public const int Reward = 100;
        /// <summary>Xác nhận do chính người chơi bấm (mặc định).</summary>
        public const int Action = 200;
        /// <summary>Lỗi đồng bộ, bảo trì: phải đọc trước mọi hộp khác.</summary>
        public const int Critical = 300;
    }

    /// <summary>
    /// Hàng đợi hộp thoại L4: một hộp hiện mỗi lúc, các hộp sau chờ (H01 §1 DialogQueue).
    /// Khi đóng hộp hiện tại, hộp chờ có ưu tiên cao nhất hiện tiếp.
    /// </summary>
    public sealed class DialogQueue<T> where T : class
    {
        // Thứ tự trong danh sách là thứ tự đến; chỉ chọn mức ưu tiên lớn hơn hẳn.
        readonly List<(T Dialog, int Priority)> _waiting = new List<(T, int)>();

        public T Current { get; private set; }
        public int Waiting => _waiting.Count;

        /// <summary>Trả về true nếu hộp được hiện ngay.</summary>
        public bool Enqueue(T dialog, int priority = DialogPriority.Action)
        {
            if (Current == null)
            {
                Current = dialog;
                return true;
            }
            _waiting.Add((dialog, priority));
            return false;
        }

        /// <summary>Đóng hộp hiện tại, trả về hộp kế (nếu có) để hiện.</summary>
        public T CloseCurrent()
        {
            if (_waiting.Count == 0) return Current = null;
            int best = 0;
            for (int i = 1; i < _waiting.Count; i++)
                if (_waiting[i].Priority > _waiting[best].Priority) best = i;
            Current = _waiting[best].Dialog;
            _waiting.RemoveAt(best);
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
