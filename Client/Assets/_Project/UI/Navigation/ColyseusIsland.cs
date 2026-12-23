#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Domain.State;

namespace Dravio.UI.Navigation
{
    // Colyseus 0.17: invitation/seat over HTTP, then JOIN_ROOM + ROOM_DATA_BYTES.
    // There is no state serializer or arbitrary command dispatcher on the client.
    // The only payload is the existing typed island protocol.
    internal sealed partial class ColyseusIsland : IDisposable
    {
        const byte Join = 10, Data = 17, Request = 1, Reply = 2, Push = 3;
        const int MaxReply = 34 * 1024 * 1024;
        readonly object _gate = new object();
        Channel _active;
        bool _disposed;

        sealed class Channel
        {
            public readonly ClientWebSocket Socket = new ClientWebSocket();
            public System.Diagnostics.Process Host;
            public TaskCompletionSource<IslandReply> Waiting;
            public IslandReply Latest;
            public bool Closed;
            public Uri Origin;
        }

        // Reads and writes are serialized by IslandConnection. Only a full sync
        // can acquire a new seat. Never create a second island after an error.
        public async Task<IslandReply> Exchange(IslandRequest request)
        {
            Channel channel;
            bool opening;
            lock (_gate)
            {
                if (_disposed) throw new ObjectDisposedException(nameof(ColyseusIsland));
                opening = _active == null;
                if (opening && !request.IsRead) return Disconnected();
                channel = _active ??= new Channel();
            }
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                using var abort = timeout.Token.Register(() => Close(channel));
                if (opening)
                {
                    await JoinRoom(channel, timeout.Token).ConfigureAwait(false);
                    _ = Listen(channel);
                }
                using var packet = new MemoryStream();
                packet.WriteByte(Data);
                packet.WriteByte(Request);
                request.Write(packet);
                var waiter = new TaskCompletionSource<IslandReply>(TaskCreationOptions.RunContinuationsAsynchronously);
                lock (_gate)
                {
                    if (channel.Closed || _active != channel) throw new IOException();
                    channel.Waiting = waiter;
                }
                await channel.Socket.SendAsync(new ArraySegment<byte>(packet.GetBuffer(), 0, (int)packet.Length),
                    WebSocketMessageType.Binary, true, timeout.Token).ConfigureAwait(false);
                var reply = await waiter.Task.ConfigureAwait(false);
                if (reply.Error != null) { Close(channel); return reply; }
                if (request.IsRead ? reply.Receipt != null :
                    reply.Receipt == null || reply.Receipt.RequestId != request.Id || reply.State.Account.Uid != request.Uid)
                    throw new InvalidDataException();
                return reply;
            }
            catch (AdmissionRejected rejection)
            {
                Close(channel);
                return new IslandReply { Error = rejection.Code };
            }
            catch
            {
                if (_staging && opening && channel.Origin != null) _endpoints.MarkFailed(channel.Origin);
                Close(channel);
                return Disconnected();
            }
        }

        static IslandReply Disconnected() => new IslandReply { Error = "DISCONNECTED" };

        // One bounded inbox for idle snapshots. A later ordered response already
        // includes all earlier timer changes. Command receipts are never coalesced.
        public bool TryReceivePush(out IslandReply reply)
        {
            lock (_gate)
            {
                reply = _active == null ? Disconnected() : _active.Latest;
                if (_active != null) _active.Latest = null;
                return reply != null;
            }
        }

        async Task Listen(Channel channel)
        {
            var chunk = new byte[16384];
            try
            {
                while (true)
                {
                    using var idle = new CancellationTokenSource(TimeSpan.FromSeconds(35));
                    using var packet = await Receive(channel.Socket, chunk, MaxReply, idle.Token).ConfigureAwait(false);
                    if (packet.ReadByte() != Data) throw new InvalidDataException();
                    int tag = packet.ReadByte();
                    if (tag != Push && tag != Reply) throw new InvalidDataException();
                    var message = IslandReply.Read(packet);
                    if (packet.Position != packet.Length ||
                        (message.Error == null && string.IsNullOrEmpty(message.State?.Account?.Uid)))
                        throw new InvalidDataException();
                    lock (_gate)
                    {
                        if (channel.Closed || _active != channel) return;
                        IslandSnapshotCodec.RetainFlightReplay(message.State, channel.Latest?.State);
                        if (tag == Push)
                        {
                            if (message.Error != null || message.Receipt != null) throw new InvalidDataException();
                            channel.Latest = message;
                        }
                        else
                        {
                            if (channel.Waiting == null) throw new InvalidDataException();
                            channel.Latest = null;
                            channel.Waiting.TrySetResult(message);
                            channel.Waiting = null;
                        }
                    }
                }
            }
            catch (Exception) { Close(channel); }
        }

        static async Task<MemoryStream> Receive(ClientWebSocket socket, byte[] chunk, int limit, CancellationToken token)
        {
            var data = new MemoryStream();
            try
            {
                WebSocketReceiveResult fragment;
                do
                {
                    fragment = await socket.ReceiveAsync(new ArraySegment<byte>(chunk), token).ConfigureAwait(false);
                    if (fragment.MessageType != WebSocketMessageType.Binary || data.Length + fragment.Count > limit)
                        throw new InvalidDataException();
                    data.Write(chunk, 0, fragment.Count);
                } while (!fragment.EndOfMessage);
                data.Position = 0;
                return data;
            }
            catch { data.Dispose(); throw; }
        }

        void Close(Channel channel)
        {
            if (channel == null) return;
            lock (_gate)
            {
                if (channel.Closed) return;
                channel.Closed = true;
                if (_active == channel) _active = null;
                channel.Waiting?.TrySetResult(Disconnected());
                channel.Waiting = null;
            }
            try { channel.Socket.Dispose(); }
            finally { StopHost(channel.Host); }
        }

        public void Disconnect()
        {
            Channel channel;
            lock (_gate) channel = _active;
            Close(channel);
        }

        public void Dispose()
        {
            Channel channel;
            lock (_gate) { _disposed = true; channel = _active; }
            Close(channel);
        }
    }
}
#endif
