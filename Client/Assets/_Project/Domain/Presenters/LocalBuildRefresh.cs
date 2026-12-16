using System.Collections.Generic;
using Dravio.Core.Network;

namespace Dravio.Domain.Presenters
{
    // A deadline can only request a read. The server publishes buildings,
    // levels and producer buffers. Both creates and upgrades use kind "build".
    public sealed class LocalBuildRefresh
    {
        string _uid;
        long _epoch, _config;
        HashSet<(string Id, long End)> _requested = new HashSet<(string, long)>();
        HashSet<(string Id, long End)> _current = new HashSet<(string, long)>();

        // Call only when a read is safe. Remember deadlines across unrelated
        // revisions, even if a new time sample briefly rolls the estimate back.
        public bool TakeDue(SliceSnapshot snapshot, long? serverNowMilliseconds)
        {
            if (snapshot == null || !snapshot.ServerReady || snapshot.CompletedSteps?.Length != 11 ||
                snapshot.Jobs == null || !serverNowMilliseconds.HasValue) return false;
            if (_uid != snapshot.Uid || _epoch != snapshot.Epoch || _config != snapshot.ConfigVersion)
            {
                _requested.Clear();
                _uid = snapshot.Uid;
                _epoch = snapshot.Epoch;
                _config = snapshot.ConfigVersion;
            }

            bool due = false;
            _current.Clear();
            foreach (var job in snapshot.Jobs)
            {
                if (job?.Kind != "build" || string.IsNullOrWhiteSpace(job.Id)) continue;
                var key = (job.Id, job.EndAtMilliseconds);
                if (_requested.Contains(key)) _current.Add(key);
                else if (AuthoritativeIslandPresentation.Timing(job, serverNowMilliseconds, out _) == IslandJobTiming.AwaitServer)
                {
                    _current.Add(key);
                    due = true;
                }
            }
            // Retain only jobs in the latest read. One request covers all due jobs.
            (_requested, _current) = (_current, _requested);
            return due;
        }
    }
}
