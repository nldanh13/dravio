using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Dravio.Core.Network;
using Dravio.LocalEditorBridge;

namespace Dravio.Integration.SliceWire
{
    // Netstandard 2.1 equivalents of the Integration HTTP adapters. Direct
    // loopback HTTP in the Unity Editor process, no proxy/redirect/cookie.
    public sealed class LocalStatusException : HttpRequestException
    {
        public HttpStatusCode Code { get; }
        internal string? FixtureCode { get; }
        internal bool Authentication { get; }
        public LocalStatusException(HttpStatusCode code) : base("Local fixture HTTP status") { Code = code; }
        internal LocalStatusException(HttpStatusCode code, string? fixtureCode, bool authentication) : this(code)
        { FixtureCode = fixtureCode; Authentication = authentication; }
    }

    internal sealed class EditorHttp : IDisposable
    {
        readonly HttpClient client = new HttpClient(new HttpClientHandler
        {
            AllowAutoRedirect = false, UseProxy = false, UseCookies = false
        }) { Timeout = TimeSpan.FromSeconds(30) };

        public async Task<byte[]> Send(Uri uri, HttpMethod method, byte[]? body,
            string? key, string? token, CancellationToken cancellation, bool authentication = false)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            using var req = new HttpRequestMessage(method, uri);
            if (key != null) req.Headers.Add("apikey", key);
            if (token != null)
            {
                if (token.Length > 32768 || !Regex.IsMatch(token, @"\A[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\.[-_A-Za-z0-9]+\z"))
                    throw new FormatException("Invalid local token");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            if (body != null)
            {
                if (body.Length > SliceCodec.MaxBytes) throw new FormatException("Request too large");
                req.Content = new ByteArrayContent(body);
                req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            }
            using var response = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                byte[]? error = null;
                try
                {
                    if (!authentication && response.Content.Headers.ContentType?.MediaType == "application/json" &&
                        !(response.Content.Headers.ContentLength > LocalFailure.MaxErrorBytes))
                    {
                        try { error = await ReadBody(response, LocalFailure.MaxErrorBytes, deadline.Token).ConfigureAwait(false); }
                        catch (FormatException) { } // Unrecognized/oversized body is still just an HTTP failure.
                    }
                    throw LocalFailure.Http(response.StatusCode, error, authentication);
                }
                finally { if (error != null) Array.Clear(error, 0, error.Length); }
            }
            if (response.Content.Headers.ContentType?.MediaType != "application/json" ||
                response.Content.Headers.ContentLength > SliceCodec.MaxBytes) throw new FormatException("Invalid media/size");
            return await ReadBody(response, SliceCodec.MaxBytes, deadline.Token).ConfigureAwait(false);
        }

        static async Task<byte[]> ReadBody(HttpResponseMessage response, int limit, CancellationToken cancellation)
        {
            using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var output = new MemoryStream();
            var buf = new byte[8192];
            try
            {
                int n;
                while ((n = await stream.ReadAsync(buf, 0, buf.Length, cancellation).ConfigureAwait(false)) != 0)
                {
                    if (output.Length + n > limit) throw new FormatException("Response too large");
                    output.Write(buf, 0, n);
                }
                return output.ToArray();
            }
            finally
            {
                Array.Clear(buf, 0, buf.Length);
                if (output.TryGetBuffer(out var segment) && segment.Array != null)
                    Array.Clear(segment.Array, 0, segment.Array.Length);
            }
        }
        public void Dispose() => client.Dispose();
    }

    public sealed class LocalPasswordAuth : IDisposable
    {
        readonly Uri origin;
        readonly string key;
        readonly EditorHttp http = new EditorHttp();
        public sealed class VerifiedLogin
        {
            internal VerifiedLogin(string uid, string token) { Uid = uid; AccessToken = token; }
            public string Uid { get; }
            public string AccessToken { get; }
        }
        public LocalPasswordAuth(Uri authBase, string publicKey)
        {
            origin = EditorConnection.Origin(authBase.AbsoluteUri, true);
            if (!EditorConnection.PublicKey(publicKey)) throw new FormatException("Public key required");
            key = publicKey;
        }
        async Task<JsonElement> Send(HttpMethod method, string suffix, byte[]? raw, string? token, CancellationToken ct)
        {
            var bytes = await http.Send(new Uri(origin.AbsoluteUri + suffix), method, raw, key, token, ct, authentication: true).ConfigureAwait(false);
            try { return SliceCodec.Raw(bytes); }
            finally { Array.Clear(bytes, 0, bytes.Length); }
        }
        public async Task<VerifiedLogin> Login(string email, string password, CancellationToken ct = default)
        {
            if (!Regex.IsMatch(email, @"\Atutorial-[0-9a-f-]+@example\.invalid\z") ||
                email.Length > 254 || password.Length == 0 || password.Length > 256)
                throw new FormatException("Synthetic credentials required");
            byte[] raw = JsonSerializer.SerializeToUtf8Bytes(new { email, password });
            string token;
            try
            {
                var result = await Send(HttpMethod.Post, "/token?grant_type=password", raw, null, ct).ConfigureAwait(false);
                token = result.GetProperty("access_token").GetString() ?? throw new FormatException("Auth token missing");
            }
            finally { Array.Clear(raw, 0, raw.Length); }
            var user = await Send(HttpMethod.Get, "/user", null, token, ct).ConfigureAwait(false);
            var uid = user.GetProperty("id").GetString();
            if (!Guid.TryParseExact(uid, "D", out var id) || id == Guid.Empty || id.ToString("D") != uid)
                throw new FormatException("Auth UID missing");
            return new VerifiedLogin(uid!, token);
        }
        public void Dispose() => http.Dispose();
    }

    public sealed class LocalSliceHttp : IDisposable
    {
        readonly Uri origin;
        readonly SliceCodec codec;
        readonly EditorHttp http = new EditorHttp();
        public LocalSliceHttp(Uri api, SliceCodec codec)
        { origin = EditorConnection.Origin(api.AbsoluteUri, false); this.codec = codec; }
        public async Task<JsonElement> Send(string endpoint, byte[] raw, string token, CancellationToken ct = default)
        {
            var copy = (byte[])raw.Clone();
            codec.Request(endpoint, copy);
            var bytes = await http.Send(new Uri(origin, endpoint), HttpMethod.Post, copy, null, token, ct).ConfigureAwait(false);
            return codec.Response(endpoint, bytes);
        }
        public async Task<JsonElement> SendMutation(DispatchTicket ticket, string token, CancellationToken ct = default)
        {
            var r = await Send(ticket.Command.Endpoint, codec.Mutation(ticket), token, ct).ConfigureAwait(false);
            if (r.GetProperty("request_id").GetString() != ticket.Command.RequestId)
                throw new FormatException("Receipt identity mismatch");
            return r;
        }
        // Fixture-only read of stored ENGINE_V1 replay bytes (Backend/vs2
        // engine-http battle.replay). Not in the slice schema: checked here
        // field by field; the caller decodes replay_v1 itself.
        internal async Task<byte[]> SendReplayFixture(string battleId, string token, CancellationToken ct = default)
        {
            if (!Guid.TryParseExact(battleId, "D", out var id) || id == Guid.Empty || id.ToString("D") != battleId)
                throw new ArgumentException("Invalid battle id");
            var raw = await http.Send(new Uri(origin, "battle.replay"), HttpMethod.Post,
                JsonSerializer.SerializeToUtf8Bytes(new { battle_id = battleId }), null, token, ct).ConfigureAwait(false);
            var reply = SliceCodec.Raw(raw);
            int fields = 0;
            foreach (var _ in reply.EnumerateObject()) fields++;
            if (reply.GetProperty("status").GetString() != "ok" || fields != 5 ||
                reply.GetProperty("battle_id").GetString() != battleId ||
                reply.GetProperty("codec_version").GetString() != "replay_v1")
                throw new FormatException("Invalid replay reply");
            long size = reply.GetProperty("bytes").GetInt64();
            var bytes = Convert.FromBase64String(reply.GetProperty("replay_base64").GetString()!);
            if (size < 1 || size > 65536 || bytes.Length != size) throw new FormatException("Invalid replay size");
            return bytes;
        }
        public void Dispose() => http.Dispose();
    }
}
