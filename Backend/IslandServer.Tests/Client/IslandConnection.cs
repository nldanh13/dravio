using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WingsToLight.Domain.State;

namespace WingsToLight.UI.Navigation
{
    /// <summary>One desktop player owns the server and both ends of its private pipes.
    /// Only the worker thread performs IO. No game-state changes happen there.</summary>
    public sealed class IslandConnection : IDisposable
    {
        readonly object _gate = new object();
        readonly string _executable, _directory;
        readonly bool _p1Only;
        readonly ColyseusIsland _room;
        readonly Uri _social;
        readonly string _realmToken;
        public bool StagingP1 { get; private set; }
        public bool RemoteRealm => _realmToken != null;
        public bool Realtime => _room != null;
        public string PendingScope => _room?.PendingScope ?? "local:" + _directory;
        Process _server;
        bool _disposed, _remoteAdmitted;
        int _busy;

        public IslandConnection(string executable, string directory, bool p1Only = false)
        {
            _p1Only = p1Only;
            _executable = Path.GetFullPath(executable);
            _directory = Path.GetFullPath(directory);
            if (_directory.Contains("\"")) throw new ArgumentException(nameof(directory));
        }

        IslandConnection(ColyseusIsland room, Uri social = null, string token = null)
        {
            _room = room;
            _social = social;
            _realmToken = token;
        }

        // The social socket uses exactly the invite admitted by this island,
        // not a mutable environment token or another account's credential.
        internal bool TrySocial(out Uri uri, out string token)
        {
            lock (_gate)
            {
                uri = _disposed || !_remoteAdmitted ? null : _social;
                token = uri == null ? null : _realmToken;
                return token != null;
            }
        }

        public static IslandConnection ForStagingP1(string origins, string token) =>
            new IslandConnection(new ColyseusIsland(origins, token, staging: true)) { StagingP1 = true };

        public void Disconnect() => _room?.Disconnect();

        public static bool IsP1(IslandReply reply) => reply?.State != null &&
            !reply.State.World.Enabled && !reply.State.Core.Enabled && !reply.State.Research.Enabled &&
            !reply.State.Decor.Enabled && !reply.State.Genome.Enabled && !reply.State.StoryEnabled &&
            !reply.State.Evolution.Enabled && !reply.State.Evolution.SecondEnabled && !reply.State.Evolution.ThirdEnabled && !reply.State.Evolution.RewardsEnabled && !reply.State.Evolution.BranchEnabled && !reply.State.AchievementsEnabled &&
            !reply.State.EventsEnabled && !reply.State.Forge.Enabled && !reply.State.ScrollsEnabled &&
            !reply.State.MoreWeekly && !reply.State.Festival.Enabled && !reply.State.Layouts.Enabled &&
            !reply.State.Mastery.Enabled && !reply.State.StatusesEnabled && !reply.State.History.Enabled &&
            !reply.State.SkillSets.Enabled && !reply.State.Memories.Enabled;

        public static IslandConnection ForRealm(string url, string token, string socialUrl)
        {
            var room = new ColyseusIsland(url, token);
            // Invalid/missing social configuration never changes the island
            // credential; it simply leaves social/support unavailable.
            if (!RealmSocket.Valid(socialUrl, token, out var social)) social = null;
            return new IslandConnection(room, social, token);
        }

        public static IslandConnection ForGame(string executable, string directory, string realtimeFolder)
        {
            string url = Environment.GetEnvironmentVariable("WINGS_REALTIME_URL");
            string token = Environment.GetEnvironmentVariable("WINGS_REALTIME_TOKEN");
            if (!string.IsNullOrEmpty(url) || !string.IsNullOrEmpty(token))
                return ForRealm(url, token, Environment.GetEnvironmentVariable("WINGS_REALM_SOCIAL_URL"));
            return ForLocal(executable, directory, realtimeFolder);
        }

        public static IslandConnection ForLocal(string executable, string directory, string realtimeFolder)
        {
            if (File.Exists(Path.Combine(realtimeFolder, "enabled")))
                return new IslandConnection(new ColyseusIsland(executable, directory, realtimeFolder));
            return new IslandConnection(executable, directory);
        }

        public bool TryReceivePush(out IslandReply reply)
        {
            reply = null;
            if (_room == null || !_room.TryReceivePush(out reply)) return false;
            if (StagingP1 && reply?.Error == null && !IsP1(reply))
            { _room.Disconnect(); reply = new IslandReply { Error = "SYNC_BLOCKED" }; }
            return true;
        }

        public Task<IslandReply> Exchange(IslandRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (Interlocked.Exchange(ref _busy, 1) != 0) throw new InvalidOperationException("Request still in flight");
            return Task.Run(async () =>
            {
                try
                {
                    if (_room != null)
                    {
                        var remote = await _room.Exchange(request).ConfigureAwait(false);
                        if (StagingP1 && remote?.Error == null && !IsP1(remote))
                        { _room.Disconnect(); return new IslandReply { Error = "SYNC_BLOCKED" }; }
                        if (RemoteRealm)
                        {
                            lock (_gate)
                            {
                                if (remote?.Error == "AUTH_REQUIRED" || remote?.Error == "SESSION_IN_USE")
                                    _remoteAdmitted = false;
                                else if (!_disposed && request.IsRead && remote?.Error == null &&
                                    remote?.Receipt == null && !string.IsNullOrEmpty(remote?.State?.Account?.Uid))
                                    _remoteAdmitted = true;
                            }
                        }
                        return remote;
                    }
                    Process child = Server();
                    // Timeout closes only the process which owns this request.
                    using var timer = new Timer(_ => Stop(child, true), null, 15000, Timeout.Infinite);
                    request.Write(child.StandardInput.BaseStream);
                    var reply = IslandReply.Read(child.StandardOutput.BaseStream);
                    if (reply.Error != null) Stop(child, false);
                    else if (reply.State?.Account == null || string.IsNullOrEmpty(reply.State.Account.Uid) ||
                        (request.IsRead ? reply.Receipt != null :
                            reply.Receipt == null || reply.Receipt.RequestId != request.Id ||
                            reply.State.Account.Uid != request.Uid))
                        throw new InvalidDataException();
                    if (_p1Only && reply.Error == null && !IsP1(reply))
                    { Stop(child, true); return new IslandReply { Error = "SYNC_BLOCKED" }; }
                    return reply;
                }
                catch (Exception e)
                {
                    Stop(null, true);
                    return new IslandReply { Error = e is FileNotFoundException ? "SERVER_MISSING" : "DISCONNECTED" };
                }
                finally { Interlocked.Exchange(ref _busy, 0); }
            });
        }

        Process Server()
        {
            lock (_gate)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(IslandConnection));
                if (_server != null && !_server.HasExited) return _server;
                _server?.Dispose();
                _server = null;
                if (!File.Exists(_executable)) throw new FileNotFoundException();
                var start = new ProcessStartInfo
                {
                    FileName = _executable,
                    WorkingDirectory = Path.GetDirectoryName(_executable),
                    Arguments = (_p1Only ? "--island-p1 " : "--island ") + "\"" + _directory + "\"",
                    CreateNoWindow = true, UseShellExecute = false,
                    RedirectStandardInput = true, RedirectStandardOutput = true,
                };
                if (_p1Only)
                {
                    // Alpha is a private-pipe, P1-only child even if the
                    // parent has experimental developer variables.
                    // Strip all project-specific values, including credentials,
                    // rather than relying on an ever-growing feature denylist.
                    var names = new System.Collections.Generic.List<string>();
                    foreach (string name in start.EnvironmentVariables.Keys) names.Add(name);
                    foreach (string name in names)
                        if (name.StartsWith("WINGS_", StringComparison.OrdinalIgnoreCase))
                            start.EnvironmentVariables.Remove(name);
                }
                _server = Process.Start(start) ?? throw new IOException();
                return _server;
            }
        }

        void Stop(Process expected, bool abort)
        {
            Process old;
            lock (_gate)
            {
                if (_server == null || (expected != null && expected != _server)) return;
                old = _server;
                _server = null;
            }
            try
            {
                if (!abort)
                {
                    // EOF allows the server to finish an in-flight atomic save.
                    old.StandardInput.Close();
                    if (old.WaitForExit(1250)) return;
                }
                if (!old.HasExited) old.Kill();
            }
            catch (InvalidOperationException) { }
            catch (IOException) { }
            catch (System.ComponentModel.Win32Exception) { }
            finally { old.Dispose(); }
        }

        public void Dispose()
        {
            lock (_gate) _disposed = true;
            _room?.Dispose();
            Stop(null, false);
        }
    }
}
