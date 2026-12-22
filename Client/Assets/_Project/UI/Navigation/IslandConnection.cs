#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Domain.State;

namespace Dravio.UI.Navigation
{
    /// <summary>One desktop player owns the server and both ends of its private pipes.
    /// Only the worker thread performs IO. No Unity calls or state changes happen there.</summary>
    public sealed class IslandConnection : IDisposable
    {
        readonly object _gate = new object();
        readonly string _executable, _directory;
        readonly ColyseusIsland _room;
        public bool Realtime => _room != null;
        public string PendingScope => _room?.PendingScope ?? "local:" + _directory;
        Process _server;
        bool _disposed;
        int _busy;

        public IslandConnection(string executable, string directory)
        {
            _executable = Path.GetFullPath(executable);
            _directory = Path.GetFullPath(directory);
            if (_directory.Contains("\"")) throw new ArgumentException(nameof(directory));
        }

        IslandConnection(ColyseusIsland room) => _room = room;

        public static IslandConnection ForGame(string executable, string directory, string realtimeFolder)
        {
            string url = Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL");
            string token = Environment.GetEnvironmentVariable("DRAVIO_REALTIME_TOKEN");
            if (!string.IsNullOrEmpty(url) || !string.IsNullOrEmpty(token))
                return new IslandConnection(new ColyseusIsland(url, token));
            if (File.Exists(Path.Combine(realtimeFolder, "enabled")))
                return new IslandConnection(new ColyseusIsland(executable, directory, realtimeFolder));
            return new IslandConnection(executable, directory);
        }

        public bool TryReceivePush(out IslandReply reply)
        {
            reply = null;
            return _room != null && _room.TryReceivePush(out reply);
        }

        public Task<IslandReply> Exchange(IslandRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (Interlocked.Exchange(ref _busy, 1) != 0) throw new InvalidOperationException("Request still in flight");
            return Task.Run(async () =>
            {
                try
                {
                    if (_room != null) return await _room.Exchange(request).ConfigureAwait(false);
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
                    Arguments = "--island \"" + _directory + "\"",
                    CreateNoWindow = true, UseShellExecute = false,
                    RedirectStandardInput = true, RedirectStandardOutput = true,
                };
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
#endif
