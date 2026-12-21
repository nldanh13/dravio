#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Net;

namespace Dravio.UI.Navigation
{
    internal sealed partial class ColyseusIsland
    {
        readonly string _executable, _directory, _runtime, _token;
        readonly Uri _endpoint;
        readonly CertificatePins _pins;

        // These DTOs only describe Colyseus matchmaking and the private
        // local launch pipe. Player data never travels in the matchmaking POST.
        [DataContract]
        sealed class LocalHost
        {
            [DataMember] public string executable;
            [DataMember] public string directory;
            [DataMember] public string token;
        }

        [DataContract]
        sealed class MatchError
        {
            [DataMember] public int code = 0;
            [DataMember] public string error = null;
        }

        internal sealed class UpdateRequired : Exception { }

        [DataContract]
        sealed class Seat
        {
            [DataMember(IsRequired = true)] public string name = null;
            [DataMember(IsRequired = true)] public string sessionId = null;
            [DataMember(IsRequired = true)] public string roomId = null;
            [DataMember(IsRequired = true)] public string processId = null;
        }

        internal ColyseusIsland(string executable, string directory, string runtime)
        {
            _executable = Path.GetFullPath(executable);
            _directory = Path.GetFullPath(directory);
            _runtime = Path.GetFullPath(runtime);
        }

        internal ColyseusIsland(string url, string token)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
                (endpoint.Scheme != Uri.UriSchemeHttps &&
                    !(endpoint.Scheme == Uri.UriSchemeHttp &&
                      (endpoint.Host == "127.0.0.1" || endpoint.Host == "[::1]"))) ||
                endpoint.AbsolutePath != "/" || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0 ||
                endpoint.UserInfo.Length != 0 || token?.Length != 64)
                throw new ArgumentException("Invalid Colyseus origin or token");
            foreach (char c in token)
                if (!(c >= '0' && c <= '9') && !(c >= 'a' && c <= 'f')) throw new ArgumentException("Invalid token");
            _token = token;
            _endpoint = endpoint;
            // Misconfigured pins fail here, before any credential is sent.
            _pins = endpoint.Scheme == Uri.UriSchemeHttps ? CertificatePins.FromEnvironment() : null;
        }

        async Task<Uri> StartHost(Channel channel, string token)
        {
            if (!File.Exists(_executable) || !File.Exists(Path.Combine(_runtime, "server.mjs")))
                throw new FileNotFoundException();
            string node = File.Exists(Path.Combine(_runtime, "bundled"))
                ? Path.Combine(_runtime, Path.DirectorySeparatorChar == '\\' ? "node.exe" : "node")
                : "node";
            var info = new ProcessStartInfo
            {
                FileName = node, Arguments = "server.mjs --managed",
                WorkingDirectory = _runtime, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true,
            };
            info.EnvironmentVariables.Remove("NODE_OPTIONS");
            info.EnvironmentVariables.Remove("NODE_PATH");
            Process host;
            lock (_gate)
            {
                if (channel.Closed) throw new IOException();
                host = channel.Host = Process.Start(info) ?? throw new IOException();
            }
            // UTF-8, regardless of the code page on Windows. No secret in argv,
            // project files, or the persistent save. EOF also covers editor reload.
            var input = host.StandardInput.BaseStream;
            new DataContractJsonSerializer(typeof(LocalHost)).WriteObject(input,
                new LocalHost { executable = _executable, directory = _directory, token = token });
            input.WriteByte(10);
            input.Flush();
            string line = await host.StandardOutput.ReadLineAsync().ConfigureAwait(false);
            if (!ushort.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port == 0)
                throw new IOException();
            return new Uri("http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture) + "/");
        }

        static void StopHost(Process host)
        {
            if (host == null) return;
            try
            {
                try { host.StandardInput.Close(); }
                catch (IOException) { }
                if (!host.WaitForExit(1500)) host.Kill();
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            finally { host.Dispose(); }
        }

        static string NewToken()
        {
            var secret = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(secret);
            return BitConverter.ToString(secret).Replace("-", "").ToLowerInvariant();
        }

        static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 128) return false;
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-')) return false;
            return true;
        }

        async Task JoinRoom(Channel channel, CancellationToken cancellation)
        {
            string key = _token ?? NewToken();
            var origin = _endpoint ?? await StartHost(channel, key).ConfigureAwait(false);
            var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false };
            if (_pins != null) handler.ServerCertificateCustomValidationCallback = (_, certificate, chain, errors) =>
                _pins.Validate(certificate, chain, errors, DateTime.UtcNow);
            using var http = new HttpClient(handler)
            {
                MaxResponseContentBufferSize = 8192,
            };
            // The bundled solo host retains its existing protocol. Upgrade realm hosts first.
            string version = _endpoint == null ? "" : ",\"client_version\":2";
            using var payload = new StringContent("{\"token\":\"" + key + "\"" + version + "}", Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(new Uri(origin, "matchmake/create/island"), payload, cancellation)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                if ((int)response.StatusCode == 426) throw new UpdateRequired();
                try
                {
                    using var errorStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                    var error = (MatchError)new DataContractJsonSerializer(typeof(MatchError)).ReadObject(errorStream);
                    if (error?.code == 426 && error.error == "CLIENT_UPDATE_REQUIRED") throw new UpdateRequired();
                }
                catch (SerializationException) { }
                response.EnsureSuccessStatusCode();
            }
            using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            var seat = (Seat)new DataContractJsonSerializer(typeof(Seat)).ReadObject(stream);
            if (seat?.name != "island" || !ValidId(seat.roomId) || !ValidId(seat.processId) ||
                !ValidId(seat.sessionId)) throw new InvalidDataException();

            // Never redirect the seat or the island to an address from a response.
            var address = new UriBuilder(origin)
            {
                Scheme = origin.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
                Port = origin.Port,
                Path = seat.processId + "/" + seat.roomId, Query = "sessionId=" + seat.sessionId,
            };
            var socket = channel.Socket;
            socket.Options.Proxy = null;
            if (_pins != null) socket.Options.RemoteCertificateValidationCallback = _pins.Callback;
            await socket.ConnectAsync(address.Uri, cancellation).ConfigureAwait(false);
            using var greeting = await Receive(socket, new byte[512], 512, cancellation).ConfigureAwait(false);
            if (greeting.ReadByte() != Join) throw new InvalidDataException();
            int size = greeting.ReadByte();
            if (size <= 0 || size + 7 != greeting.Length) throw new InvalidDataException();
            greeting.Position += size;
            if (greeting.ReadByte() != 4 || greeting.ReadByte() != 'n' || greeting.ReadByte() != 'o' ||
                greeting.ReadByte() != 'n' || greeting.ReadByte() != 'e') throw new InvalidDataException();
            await socket.SendAsync(new ArraySegment<byte>(new byte[] { Join }),
                WebSocketMessageType.Binary, true, cancellation).ConfigureAwait(false);
        }
    }
}
#endif
