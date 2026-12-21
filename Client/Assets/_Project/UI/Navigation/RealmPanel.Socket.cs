#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Net;

namespace Dravio.UI.Navigation
{
    // One transport per open panel. Keep socket work, credentials and errors
    // off the Unity event loop. Closing a view also ends its subscriptions.
    internal sealed class RealmSocket : IDisposable
    {
        const int Limit = 256 * 1024;
        readonly ConcurrentQueue<string> _inbox = new ConcurrentQueue<string>();
        readonly ClientWebSocket _socket = new ClientWebSocket();
        readonly CancellationTokenSource _cancel = new CancellationTokenSource();
        readonly CancellationToken _lifetime;
        int _sending, _closed;
        // 0 = waiting for the first server line, 1 = sealed, 2 = server sent no seal.
        int _sealState;
        SessionSeal _seal;
        internal bool Closed => Volatile.Read(ref _closed) != 0;

        internal static bool Configuration(out Uri uri, out string token)
        {
            token = Environment.GetEnvironmentVariable("DRAVIO_REALTIME_TOKEN");
            string url = Environment.GetEnvironmentVariable("DRAVIO_REALM_SOCIAL_URL");
            return Valid(url, token, out uri) &&
                   !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DRAVIO_REALTIME_URL"));
        }

        internal static bool Valid(string url, string token, out Uri uri)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || uri.Host.Length == 0 ||
                uri.Fragment.Length != 0 || uri.UserInfo.Length != 0 || uri.Query.Length != 0 ||
                uri.Port <= 0 || token?.Length != 64) return false;
            if (uri.Scheme != "wss" && !(uri.Scheme == "ws" && uri.AbsolutePath == "/" &&
                (uri.Host == "127.0.0.1" || uri.Host == "[::1]"))) return false;
            foreach (char c in token)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) return false;
            return true;
        }

        internal RealmSocket(Uri uri, string token)
        {
            _lifetime = _cancel.Token;
            var pins = uri.Scheme == "wss" ? CertificatePins.FromEnvironment() : null;
            if (pins != null) _socket.Options.RemoteCertificateValidationCallback = pins.Callback;
            _ = Task.Run(() => Run(uri, token));
        }

        async Task Run(Uri uri, string token)
        {
            try
            {
                await _socket.ConnectAsync(uri, _lifetime).ConfigureAwait(false);
                // The token was restricted to 64 lowercase hex characters.
                // Ask for a session seal; the server answers with a nonce first.
                await Write("{\"op\":\"auth\",\"token\":\"" + token + "\",\"client_version\":2,\"seal\":1}").ConfigureAwait(false);
                var utf8 = new UTF8Encoding(false, true);
                var buffer = new byte[Limit];
                int offset = 0;
                while (!Closed)
                {
                    var chunk = await _socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer, offset, Limit - offset), _lifetime).ConfigureAwait(false);
                    if (chunk.MessageType != WebSocketMessageType.Text) return;
                    offset += chunk.Count;
                    if (!chunk.EndOfMessage)
                    {
                        if (offset >= Limit) return;
                        continue;
                    }
                    if (offset == 0 || _inbox.Count >= 32) return;
                    string line = utf8.GetString(buffer, 0, offset);
                    offset = 0;
                    if (Volatile.Read(ref _sealState) == 0)
                    {
                        if (SessionSeal.TryReadAnnouncement(line, out var nonce))
                        {
                            _seal = new SessionSeal(token, nonce);
                            Volatile.Write(ref _sealState, 1);
                            continue;
                        }
                        Volatile.Write(ref _sealState, 2);
                    }
                    _inbox.Enqueue(line);
                }
            }
            catch (Exception) { /* Do not log auth or personal content. */ }
            finally { Dispose(); }
        }

        internal bool Read(out string line) => _inbox.TryDequeue(out line);

        internal bool TrySend(string line)
        {
            if (Closed || Volatile.Read(ref _sealState) == 0 ||
                Interlocked.CompareExchange(ref _sending, 1, 0) != 0) return false;
            _ = Task.Run(async () =>
            {
                // Seal inside the send gate so sequence numbers follow wire order.
                try { await Write(_seal != null ? _seal.Seal(line) : line).ConfigureAwait(false); }
                catch (Exception) { Dispose(); }
                finally { Interlocked.Exchange(ref _sending, 0); }
            });
            return true;
        }

        Task Write(string json) => _socket.SendAsync(
            new ArraySegment<byte>(Encoding.UTF8.GetBytes(json)), WebSocketMessageType.Text, true, _lifetime);

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _closed, 1) != 0) return;
            _cancel.Cancel();
            _socket.Dispose();
            _seal?.Dispose();
            _cancel.Dispose();
        }
    }
}
#endif
