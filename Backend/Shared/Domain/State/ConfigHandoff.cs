using System;
using System.Security.Cryptography;

namespace WingsToLight.Domain.State
{
    /// <summary>
    /// Client half of the realm balance config hand-off (Backend/Realm/config.mjs).
    /// The realm announces config_version, digest, size and URL on every state push.
    /// The client fetches the bundle silently, verifies it and switches only at the
    /// next scene transition, never in the middle of a screen. The server accepts the
    /// previous version for 15 minutes after a publish; CONFIG_UPDATE_REQUIRED forces
    /// the switch. Version 1 is the P1 baseline compiled into the game.
    /// No bundle is executed: it is data, checked by SHA-256 before it is kept.
    /// </summary>
    public sealed class ConfigHandoff
    {
        public const int Baseline = 1;
        public const int MaxBytes = 8 * 1024 * 1024;
        const long FirstRetry = 30, MaxRetry = 600;

        int _target;
        string _sha, _url;
        int _bytes;
        long _retryAt, _retryDelay = FirstRetry;
        bool _fetching;

        public int Applied { get; private set; } = Baseline;
        public int Ready { get; private set; }
        public byte[] AppliedBundle { get; private set; }
        byte[] _readyBundle;

        /// <summary>Record a heartbeat. Returns the URL to fetch now, or null.</summary>
        public string Observe(int version, string sha256, int bytes, string url, long now)
        {
            if (version <= Applied && version != Baseline) return null;
            if (version == Baseline)
            {
                // A realm rolled back to the built-in baseline.
                if (Applied != Baseline) { _target = Baseline; Ready = Baseline; _readyBundle = null; }
                return null;
            }
            if (sha256 == null || sha256.Length != 64 || bytes <= 0 || bytes > MaxBytes ||
                url == null || !url.StartsWith("https://", StringComparison.Ordinal)) return null;
            if (version != _target)
            {
                _target = version; _sha = sha256; _bytes = bytes; _url = url;
                _retryAt = 0; _retryDelay = FirstRetry; _fetching = false;
                if (Ready != 0 && Ready != version) { Ready = 0; _readyBundle = null; }
            }
            if (Ready == version || _fetching || now < _retryAt) return null;
            _fetching = true;
            return _url;
        }

        /// <summary>A finished download. Returns false (and schedules a retry) if it does not verify.</summary>
        public bool Deliver(int version, byte[] data, long now)
        {
            if (version != _target) return false;
            _fetching = false;
            if (data == null || data.Length != _bytes || Hex(Digest(data)) != _sha)
            {
                Failed(version, now);
                return false;
            }
            Ready = version;
            _readyBundle = data;
            return true;
        }

        /// <summary>Exponential backoff, 30 s doubling to 10 min.</summary>
        public void Failed(int version, long now)
        {
            if (version != _target) return;
            _fetching = false;
            _retryAt = now + _retryDelay;
            _retryDelay = Math.Min(MaxRetry, _retryDelay * 2);
        }

        /// <summary>Call at a scene transition. Returns true if a new version took effect.</summary>
        public bool ApplyAtTransition()
        {
            if (Ready == 0 || Ready == Applied) return false;
            Applied = Ready;
            AppliedBundle = Ready == Baseline ? null : _readyBundle;
            Ready = 0;
            _readyBundle = null;
            return true;
        }

        // Create() also works on profiles without the static SHA256.HashData.
        static byte[] Digest(byte[] data)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(data);
        }

        static string Hex(byte[] bytes)
        {
            var chars = new char[bytes.Length * 2];
            const string digits = "0123456789abcdef";
            for (int i = 0; i < bytes.Length; i++)
            {
                chars[2 * i] = digits[bytes[i] >> 4];
                chars[2 * i + 1] = digits[bytes[i] & 15];
            }
            return new string(chars);
        }
    }
}
