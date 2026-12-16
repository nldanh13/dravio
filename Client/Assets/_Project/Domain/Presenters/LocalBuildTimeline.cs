using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Network;
using Dravio.Core.Text;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    // Session-only visual interval between two timestamps on a committed
    // receipt. The published job remains the sole authority on state and due time.
    public sealed class LocalBuildTimeline
    {
        readonly Dictionary<string, LocalBuildConfirmation> _windows = new Dictionary<string, LocalBuildConfirmation>();
        string _uid;
        long _epoch, _config;

        static bool Current(LocalBuildConfirmation window, SliceSnapshot.JobRow job) =>
            job != null && job.Kind == "build" && job.State == "started" && job.HasEndAt &&
            job.Id == window.JobId && job.TargetId == window.BuildingId && job.EndAtMilliseconds == window.DueAt;

        public bool Observe(SliceSnapshot read, LocalActionReceipt receipt)
        {
            if (read == null || !read.ServerReady || read.CompletedSteps?.Length != 11 ||
                read.Jobs == null || read.Buildings == null || string.IsNullOrEmpty(read.Uid))
            {
                _windows.Clear();
                return false;
            }
            if (_uid != read.Uid || _epoch != read.Epoch || _config != read.ConfigVersion)
            {
                _windows.Clear();
                _uid = read.Uid;
                _epoch = read.Epoch;
                _config = read.ConfigVersion;
            }
            foreach (var window in _windows.Values.ToArray())
                if (!read.Jobs.Any(job => Current(window, job))) _windows.Remove(window.JobId);

            var build = receipt?.Build;
            if (build == null || !receipt.Committed || !receipt.Matches(read) || receipt.Epoch != read.Epoch ||
                string.IsNullOrWhiteSpace(build.JobId) || string.IsNullOrWhiteSpace(build.BuildingId) ||
                build.ConfirmedAt <= 0 || build.ConfirmedAt >= build.DueAt ||
                build.DueAt > ReadPresentationClock.MaxUnixMilliseconds ||
                !read.Jobs.Any(job => Current(build, job))) return false;

            bool create = receipt.Endpoint == "building.create";
            if ((!create && receipt.Endpoint != "building.upgrade") ||
                create == read.Buildings.Any(row => row?.Id == build.BuildingId) ||
                create == string.IsNullOrWhiteSpace(build.CreatedDefinition)) return false;
            if (_windows.ContainsKey(build.JobId)) return false;
            _windows.Add(build.JobId, build.Copy());
            return true;
        }

        // Once due the client only asks for a new read. No full bar, no local completion.
        public bool TryFill(SliceSnapshot.JobRow job, long? now, out float fill)
        {
            fill = 0;
            if (!now.HasValue || string.IsNullOrEmpty(job?.Id) || !_windows.TryGetValue(job.Id, out var window) ||
                !Current(window, job) || now < window.ConfirmedAt || now >= window.DueAt) return false;
            fill = (float)((now.Value - window.ConfirmedAt) / (double)(window.DueAt - window.ConfirmedAt));
            return true;
        }

        public string Target(SliceSnapshot read, SliceSnapshot.JobRow job, Lang lang)
        {
            if (job?.Kind != "build" || read.Buildings.Any(row => row.Id == job.TargetId))
                return AuthoritativeIslandPresentation.JobTarget(read, job, lang);
            if (read.ConfigVersion == 1 && _uid == read.Uid && _epoch == read.Epoch && _config == read.ConfigVersion &&
                !string.IsNullOrEmpty(job.Id) && _windows.TryGetValue(job.Id, out var window) &&
                Current(window, job) && !string.IsNullOrEmpty(window.CreatedDefinition))
            {
                var definition = BuildingCatalog.P1.Get(window.CreatedDefinition);
                if (definition != null) return definition.Name.Get(lang);
            }
            return Loc.Get("ui.local_p1.new_building", lang);
        }
    }
}
