using System;

namespace Dravio.Core
{
    /// <summary>
    /// Giờ hiển thị = giờ máy chủ lúc đồng bộ + thời gian thực đơn điệu đã trôi (CLIENT_ARCHITECTURE §4, H08 §1.2).
    /// Không dùng giờ máy thô cho đếm ngược. Đếm ngược không tự cấp thưởng.
    /// </summary>
    public interface IClock
    {
        /// <summary>Giây Unix theo giờ máy chủ đã hiệu chỉnh.</summary>
        long NowSeconds { get; }
    }

    public sealed class ServerSyncedClock : IClock
    {
        readonly Func<double> _monotonicSeconds;
        long _serverAtSync;
        double _monotonicAtSync;

        /// <param name="monotonicSeconds">Nguồn thời gian đơn điệu, ví dụ Time.realtimeSinceStartupAsDouble.</param>
        public ServerSyncedClock(Func<double> monotonicSeconds, long serverNowSeconds)
        {
            _monotonicSeconds = monotonicSeconds ?? throw new ArgumentNullException(nameof(monotonicSeconds));
            Sync(serverNowSeconds);
        }

        public void Sync(long serverNowSeconds)
        {
            _serverAtSync = serverNowSeconds;
            _monotonicAtSync = _monotonicSeconds();
        }

        public long NowSeconds => _serverAtSync + (long)Math.Floor(_monotonicSeconds() - _monotonicAtSync);
    }

    /// <summary>Đồng hồ cố định cho test.</summary>
    public sealed class FixedClock : IClock
    {
        public long NowSeconds { get; set; }
        public FixedClock(long now) { NowSeconds = now; }
    }
}
