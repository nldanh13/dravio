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
using WingsToLight.Core.Net;

namespace WingsToLight.UI.Navigation
{
    internal sealed partial class ColyseusIsland
    {
        readonly string _executable, _directory, _runtime, _token;
        readonly EndpointList _endpoints;
        readonly CertificatePins _pins;
        readonly bool _staging;
        string RoomName => _staging ? "island_p1" : "island";
        internal string PendingScope
        {
            get
            {
                if (_endpoints == null) return "local:" + _directory;
                var origins = new System.Collections.Generic.List<string>();
                foreach (var origin in _endpoints.Ordered()) origins.Add(origin.AbsoluteUri);
                origins.Sort(StringComparer.Ordinal);
                return (_staging ? "alpha-p1:" : "realm:") + string.Join(",", origins);
            }
        }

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

        // Only allowlisted local error codes cross into the presentation layer.
        internal sealed class AdmissionRejected : Exception
        {
            internal readonly string Code;
            internal AdmissionRejected(string code) => Code = code;
        }

        internal static string AdmissionError(int status, int code, string error)
        {
            if (status == 426 || (code == 426 && error == "CLIENT_UPDATE_REQUIRED"))
                return "CLIENT_UPDATE_REQUIRED";
            // A proxy's HTTP 409/525 is not sufficient evidence of a session conflict
            // or invalid credential. Recognize the Realm/Colyseus protocol bodies.
            if (code == 409 && error == "Island in use") return "SESSION_IN_USE";
            if (code == 525 && error == "onAuth failed") return "AUTH_REQUIRED";
            if (status == 503 || (code == 503 && (error == "Realm busy" ||
                error == "Realm maintenance" || error == "Account unavailable"))) return "SERVER_BUSY";
            return null;
        }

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

        // url: one origin, or primary and fallbacks separated by commas
        // (EndpointList). Every origin passes the same checks and pins.
        internal ColyseusIsland(string url, string token, bool staging = false)
        {
            if (!RealmInvitePolicy.ValidToken(token)) throw new ArgumentException("Invalid Realm invite");
            _staging = staging;
            _endpoints = staging ? RealmInvitePolicy.StagingEndpoints(url) : RealmInvitePolicy.Endpoints(url);
            _token = token;
            // Misconfigured pins fail here, before any credential is sent.
            bool secure = false;
            foreach (var origin in _endpoints.Ordered()) secure |= origin.Scheme == Uri.UriSchemeHttps;
            _pins = secure && !staging ? CertificatePins.FromEnvironment() : null; // staging uses platform TLS trust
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

        async Task<HttpResponseMessage> Matchmake(HttpClient http, Uri origin, string key, string version,
            CancellationToken cancellation)
        {
            using var payload = new StringContent("{\"token\":\"" + key + "\"" + version + "}", Encoding.UTF8, "application/json");
            return await http.PostAsync(new Uri(origin, "matchmake/create/" + RoomName), payload, cancellation)
                .ConfigureAwait(false);
        }

        async Task JoinRoom(Channel channel, CancellationToken cancellation)
        {
            string key = _token ?? NewToken();
            var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false };
            if (_pins != null) handler.ServerCertificateCustomValidationCallback = (_, certificate, chain, errors) =>
                _pins.Validate(certificate, chain, errors, DateTime.UtcNow);
            using var http = new HttpClient(handler)
            {
                MaxResponseContentBufferSize = 8192,
            };
            // The bundled solo host retains its existing protocol. Upgrade realm hosts first.
            string version = _staging ? ",\"p1_alpha\":1" : _endpoints == null ? "" : ",\"client_version\":2";
            Uri origin = null;
            HttpResponseMessage answered = null;
            if (_endpoints == null)
            {
                origin = await StartHost(channel, key).ConfigureAwait(false);
                answered = await Matchmake(http, origin, key, version, cancellation).ConfigureAwait(false);
            }
            else
            {
                int left = _endpoints.Count;
                foreach (var candidate in _endpoints.Ordered())
                {
                    left--;
                    using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                    if (left > 0) attempt.CancelAfter(EndpointList.AttemptBudget);
                    try { answered = await Matchmake(http, candidate, key, version, attempt.Token).ConfigureAwait(false); }
                    // No response at all (DNS, route, TLS, connect stall): try the next origin.
                    catch (Exception e) when (left > 0 && !cancellation.IsCancellationRequested &&
                        (e is HttpRequestException || e is OperationCanceledException)) { continue; }
                    origin = candidate;
                    break;
                }
            }
            using var response = answered;
            if (!response.IsSuccessStatusCode)
            {
                var direct = AdmissionError((int)response.StatusCode, 0, null);
                if (direct != null) throw new AdmissionRejected(direct);
                MatchError error = null;
                try
                {
                    using var errorStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                    error = (MatchError)new DataContractJsonSerializer(typeof(MatchError)).ReadObject(errorStream);
                }
                catch (SerializationException) { } // Non-JSON proxy failures are not account errors.
                catch (System.Xml.XmlException) { }
                var reason = AdmissionError((int)response.StatusCode, error?.code ?? 0, error?.error);
                if (reason != null) throw new AdmissionRejected(reason);
                if (_staging && ((int)response.StatusCode == 502 || (int)response.StatusCode == 504))
                    _endpoints.MarkFailed(origin); // only the next scheduled attempt, not a second seat now
                response.EnsureSuccessStatusCode();
            }
            using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            var seat = (Seat)new DataContractJsonSerializer(typeof(Seat)).ReadObject(stream);
            if (seat?.name != RoomName || !ValidId(seat.roomId) || !ValidId(seat.processId) ||
                !ValidId(seat.sessionId)) throw new InvalidDataException();

            // Never redirect the seat or the island to an address from a response.
            var address = new UriBuilder(origin)
            {
                Scheme = origin.Scheme == Uri.UriSchemeHttps ? "wss" : "ws",
                Port = origin.Port,
                Path = seat.processId + "/" + seat.roomId, Query = "sessionId=" + seat.sessionId,
            };
            channel.Origin = origin;
            var socket = channel.Socket;
            socket.Options.Proxy = null;
            if (_pins != null) socket.Options.RemoteCertificateValidationCallback = _pins.Callback;
            await socket.ConnectAsync(address.Uri, cancellation).ConfigureAwait(false);
            using var greeting = await Receive(socket, new byte[512], 512, cancellation).ConfigureAwait(false);
            if (greeting.ReadByte() != Join) throw new InvalidDataException();
            int size = greeting.ReadByte();
            // Colyseus 0.18 appends the length of the state reflection. This room has none, so it is 0.
            if (size <= 0 || (size + 7 != greeting.Length && size + 8 != greeting.Length))
                throw new InvalidDataException();
            greeting.Position += size;
            if (greeting.ReadByte() != 4 || greeting.ReadByte() != 'n' || greeting.ReadByte() != 'o' ||
                greeting.ReadByte() != 'n' || greeting.ReadByte() != 'e') throw new InvalidDataException();
            if (greeting.Position != greeting.Length && greeting.ReadByte() != 0) throw new InvalidDataException();
            await socket.SendAsync(new ArraySegment<byte>(new byte[] { Join }),
                WebSocketMessageType.Binary, true, cancellation).ConfigureAwait(false);
            // An HTTP response alone is not a working socket. Do not prefer a
            // candidate until its room handshake actually completed.
            _endpoints?.MarkGood(origin);
        }
    }
}
