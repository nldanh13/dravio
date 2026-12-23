using System;
using System.Threading;
using System.Threading.Tasks;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Hàng đợi ghi tệp cục bộ chạy nối tiếp trên luồng nền. Trên máy Android giá rẻ (eMMC chậm),
    /// một lần ghi đồng bộ trên luồng chính có thể treo khung hình 100–300 ms và cộng vào tỷ lệ ANR.
    /// Luồng chính chỉ chuẩn bị dữ liệu (mã hóa ảnh, chụp chuỗi chỉ mục) rồi xếp việc ghi vào đây.
    /// Các việc chạy đúng thứ tự xếp, nên "ghi tệp A rồi xóa tệp A" không bao giờ đảo.
    /// Chỉ chờ (<see cref="Flush"/>) khi ứng dụng tạm dừng hoặc thoát.
    /// </summary>
    public sealed class BackgroundWriter
    {
        readonly object _gate = new object();
        Task _tail = Task.CompletedTask;
        int _failures;
        string _lastError;

        public int Failures => Volatile.Read(ref _failures);
        public string LastError => Volatile.Read(ref _lastError);

        public void Enqueue(Action work)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            lock (_gate)
                _tail = _tail.ContinueWith(_ => Run(work), CancellationToken.None,
                    TaskContinuationOptions.None, TaskScheduler.Default);
        }

        void Run(Action work)
        {
            try { work(); }
            catch (Exception e)
            {
                // Bộ đệm cục bộ: lỗi ghi chỉ làm mất cache, không được làm hỏng hàng đợi.
                Volatile.Write(ref _lastError, e.GetType().Name + ": " + e.Message);
                Interlocked.Increment(ref _failures);
            }
        }

        /// <summary>Chờ mọi việc đã xếp xong, tối đa <paramref name="timeoutMs"/>. Trả về false nếu hết giờ.</summary>
        public bool Flush(int timeoutMs)
        {
            Task tail;
            lock (_gate) tail = _tail;
            return tail.Wait(timeoutMs);
        }
    }
}
