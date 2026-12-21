namespace Dravio.Core
{
    /// <summary>
    /// Canh giờ cho mọi lớp chặn chạm. Lớp chặn gọi <see cref="Observe"/> mỗi khung hình với trạng thái hiện tại;
    /// khi cùng một lý do chặn kéo dài quá <see cref="LimitSeconds"/>, hàm trả true đúng một lần để nơi gọi
    /// nhả cảm ứng và ghi log. Không giữ lease nên không thể rò: lớp chặn bị hủy giữa chừng chỉ ngừng gọi Observe.
    /// Chặn chờ chính người chơi (hộp xác nhận có nút) thì không cần canh giờ.
    /// </summary>
    public sealed class InputBlockWatchdog
    {
        /// <summary>Mốc mặc định 8 giây: lâu hơn timeout 15 giây của lệnh mạng thì vô nghĩa, ngắn hơn 5 giây thì cắt hoạt cảnh thật.</summary>
        public const float DefaultSeconds = 8f;

        public readonly float LimitSeconds;
        float _since = -1f;
        string _reason;

        public InputBlockWatchdog(float limitSeconds = DefaultSeconds)
        {
            LimitSeconds = limitSeconds > 0f ? limitSeconds : DefaultSeconds;
        }

        /// <summary>True sau khi watchdog đã nhả lớp chặn hiện tại; về false khi lớp chặn tự hết hoặc đổi lý do.</summary>
        public bool Released { get; private set; }

        public string Reason => _reason;

        /// <param name="blocked">Lớp chặn đang chặn toàn bộ thao tác.</param>
        /// <param name="now">Thời gian thực (không bị timeScale), giây.</param>
        /// <param name="reason">Khóa ổn định của lý do chặn, ví dụ bước hướng dẫn đang chờ.</param>
        /// <returns>True đúng một lần khi vừa quá hạn.</returns>
        public bool Observe(bool blocked, float now, string reason)
        {
            if (!blocked)
            {
                _since = -1f;
                _reason = null;
                Released = false;
                return false;
            }
            if (_since < 0f || reason != _reason)
            {
                _since = now;
                _reason = reason;
                Released = false;
                return false;
            }
            if (Released || now - _since < LimitSeconds) return false;
            Released = true;
            return true;
        }
    }
}
