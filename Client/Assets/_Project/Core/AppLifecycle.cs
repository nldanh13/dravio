using System;

namespace Dravio.Core
{
    public enum AppPresence { Foreground, Unfocused, Background }

    public readonly struct AppResume
    {
        /// <summary>Monotonic seconds spent away. A lower bound: some OSes stop the clock while suspended.</summary>
        public readonly double AwaySeconds;
        /// <summary>True after any real suspension. The client must re-read server time and state before writing.</summary>
        public readonly bool Resync;
        public AppResume(double away, bool resync) { AwaySeconds = away; Resync = resync; }
    }

    /// <summary>
    /// Engine-free state for OnApplicationPause/OnApplicationFocus (MOBILE-PATCHING-LIFECYCLE.md §4).
    /// Unity calls them in platform-specific orders and sometimes twice. The model keeps two flags
    /// and derives one presence, so duplicates or a missing focus event never strand the app paused.
    /// </summary>
    public sealed class AppLifecycle
    {
        /// <summary>Focus loss shorter than this (a permission sheet, a notification peek) changes nothing.</summary>
        public const double FocusGraceSeconds = 1.0;
        /// <summary>An unfocused period this long is treated like a suspension when focus returns.</summary>
        public const double UnfocusedResyncSeconds = 5.0;
        public const int UnfocusedFps = 10;
        /// <summary>Render every Nth frame while unfocused; GPU close to idle.</summary>
        public const int UnfocusedRenderInterval = 6;

        readonly Func<double> _monotonic;
        bool _paused, _unfocused;
        double _awaySince = -1, _unfocusedSince = -1;
        bool _suspended;

        public AppLifecycle(Func<double> monotonicSeconds)
        {
            _monotonic = monotonicSeconds ?? throw new ArgumentNullException(nameof(monotonicSeconds));
        }

        public event Action<AppPresence> Changed;
        public event Action<AppResume> Resumed;

        public AppPresence Presence { get; private set; } = AppPresence.Foreground;

        /// <summary>Client-only presentation (worker dragon walks, particles) runs only in the foreground.</summary>
        public bool SimulationRunning => Presence == AppPresence.Foreground;

        public int TargetFps(int foregroundFps) =>
            Presence == AppPresence.Foreground ? foregroundFps : Presence == AppPresence.Unfocused ? Math.Min(UnfocusedFps, foregroundFps) : 1;

        public int RenderInterval => Presence == AppPresence.Foreground ? 1 : UnfocusedRenderInterval;

        /// <param name="softKeyboard">Android reports focus loss when the on-screen keyboard opens; that is not leaving the game.</param>
        public void Focus(bool focused, bool softKeyboard = false)
        {
            if (!focused && softKeyboard) return;
            if (focused == !_unfocused) return;
            _unfocused = !focused;
            _unfocusedSince = focused ? -1 : _monotonic();
            if (!focused) return; // Presence changes after the grace period, see Tick.
            Apply();
        }

        public void Pause(bool paused)
        {
            if (paused == _paused) return;
            _paused = paused;
            if (paused)
            {
                if (_awaySince < 0) _awaySince = _monotonic();
                _suspended = true;
            }
            else
            {
                // Android may resume without a focus callback. Returning from pause means we are visible.
                _unfocused = false;
                _unfocusedSince = -1;
            }
            Apply();
        }

        /// <summary>Call once per frame (unscaled). Promotes a lasting focus loss to Unfocused.</summary>
        public void Tick()
        {
            if (_unfocused && !_paused && Presence == AppPresence.Foreground &&
                _monotonic() - _unfocusedSince >= FocusGraceSeconds)
            {
                if (_awaySince < 0) _awaySince = _unfocusedSince;
                Apply();
            }
        }

        void Apply()
        {
            var next = _paused ? AppPresence.Background
                : _unfocused && _monotonic() - _unfocusedSince >= FocusGraceSeconds ? AppPresence.Unfocused
                : AppPresence.Foreground;
            if (next == Presence) return;
            var previous = Presence;
            Presence = next;
            Changed?.Invoke(next);
            if (next == AppPresence.Foreground && previous != AppPresence.Foreground)
            {
                double away = _awaySince < 0 ? 0 : Math.Max(0, _monotonic() - _awaySince);
                bool resync = _suspended || away >= UnfocusedResyncSeconds;
                _awaySince = -1;
                _suspended = false;
                Resumed?.Invoke(new AppResume(away, resync));
            }
        }
    }

    /// <summary>
    /// Process-wide switch read by client-only presentation loops. Never gates server-authoritative
    /// work: jobs, growth and timers are computed from server timestamps and resume correctly.
    /// </summary>
    public static class SimulationGate
    {
        public static bool Frozen { get; set; }
    }
}
