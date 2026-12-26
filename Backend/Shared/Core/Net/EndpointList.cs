using System;
using System.Collections.Generic;

namespace WingsToLight.Core.Net
{
    // Primary + fallback realm origins ("https://a/,https://b/"). A carrier
    // with a broken IPv6 route can stall one name for many seconds; each
    // origin gets a short connect budget and the last origin that worked is
    // tried first next time. Fallback names should be IPv4-only (A record,
    // no AAAA) with a 60 s TTL (Backend/Realm/OPERATIONS.md). Only a failure
    // before any HTTP response moves on: a server that answered is never
    // asked again elsewhere, so one island never gets two seats.
    public sealed class EndpointList
    {
        public const int Max = 4;
        public static readonly TimeSpan AttemptBudget = TimeSpan.FromSeconds(5);
        readonly Uri[] _all;
        int _preferred;

        public EndpointList(IEnumerable<Uri> origins)
        {
            var list = new List<Uri>();
            foreach (var origin in origins ?? throw new ArgumentException("No realm origin"))
            {
                if (origin == null) throw new ArgumentException("Invalid realm origin");
                if (!list.Contains(origin)) list.Add(origin);
            }
            if (list.Count == 0 || list.Count > Max) throw new ArgumentException("Realm origin count");
            _all = list.ToArray();
        }

        // Comma-separated; every entry must pass the caller's own validation.
        public static EndpointList Parse(string value, Func<string, Uri> validate)
        {
            if (string.IsNullOrWhiteSpace(value) || validate == null) throw new ArgumentException("No realm origin");
            var origins = new List<Uri>();
            foreach (string part in value.Split(','))
                origins.Add(validate(part.Trim()));
            return new EndpointList(origins);
        }

        public int Count => _all.Length;

        // Preferred (last good) first, then the configured order.
        public IEnumerable<Uri> Ordered()
        {
            int start;
            lock (_all) start = _preferred;
            for (int i = 0; i < _all.Length; i++) yield return _all[(start + i) % _all.Length];
        }

        // A seat with a failed WSS handshake may still be reserved. Do not
        // immediately create another one; rotate on the next scheduled read.
        public void MarkFailed(Uri origin)
        {
            int index = Array.IndexOf(_all, origin);
            if (index >= 0) lock (_all) _preferred = (index + 1) % _all.Length;
        }

        public void MarkGood(Uri origin)
        {
            int index = Array.IndexOf(_all, origin);
            if (index < 0) return;
            lock (_all) _preferred = index;
        }
    }
}
