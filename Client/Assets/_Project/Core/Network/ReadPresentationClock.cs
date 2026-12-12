using System;

namespace Dravio.Core.Network
{
    // Display-only estimate: authenticated read.server_time + monotonic elapsed time.
    // A repeated export of a checkpoint must not restart a timer. No local wall
    // clock, snapshot watermark, deadline or result from this class opens a command.
    public sealed class ReadPresentationClock
    {
        public const long MaxUnixMilliseconds = 253402300799999L;
        readonly Func<double> _monotonicSeconds;
        string _uid;
        long _epoch, _config, _sample, _serverAtSync;
        double _monotonicAtSync;

        public ReadPresentationClock(Func<double> monotonicSeconds)
            => _monotonicSeconds = monotonicSeconds ?? throw new ArgumentNullException(nameof(monotonicSeconds));

        public bool TryNow(GameState state, out long milliseconds)
        {
            milliseconds = 0;
            if (state == null || !state.CanWrite || !state.HasServerTime || state.Pending ||
                state.StorageBlocked || state.TakeoverRequired || state.CanRecoverTakeover) return false;
            var snapshot = state.Snapshot;
            if (snapshot == null || !snapshot.ServerReady || state.ServerTimeSample < 1 ||
                state.ServerTimeMilliseconds <= 0 || state.ServerTimeMilliseconds > MaxUnixMilliseconds ||
                state.ServerTimeMilliseconds < snapshot.AsOfMilliseconds) return false;
            double now = _monotonicSeconds();
            if (double.IsNaN(now) || double.IsInfinity(now) || now < 0) return false;
            bool newBinding = _uid != snapshot.Uid || _epoch != snapshot.Epoch || _config != snapshot.ConfigVersion;
            if (!newBinding && (state.ServerTimeSample < _sample || state.ServerTimeMilliseconds < _serverAtSync ||
                (state.ServerTimeSample == _sample && state.ServerTimeMilliseconds != _serverAtSync))) return false;
            if (newBinding || state.ServerTimeMilliseconds > _serverAtSync)
            {
                _uid = snapshot.Uid; _epoch = snapshot.Epoch; _config = snapshot.ConfigVersion;
                _sample = state.ServerTimeSample; _serverAtSync = state.ServerTimeMilliseconds;
                _monotonicAtSync = now;
            }
            else if (state.ServerTimeSample > _sample)
            {
                // Two accepted reads may carry the same millisecond timestamp.
                // Advance their identity watermark without rewinding the display.
                _sample = state.ServerTimeSample;
            }
            double elapsed = Math.Floor((now - _monotonicAtSync) * 1000);
            if (elapsed < 0 || elapsed > MaxUnixMilliseconds - _serverAtSync) return false;
            milliseconds = _serverAtSync + (long)elapsed;
            return true;
        }
    }
}
