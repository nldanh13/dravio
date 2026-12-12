using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Presentation metadata only. Accept known existing fixture error/status
    // pairs; discard unknown JSON, messages, URLs and body fields completely.
    public static class LocalFailure
    {
        public const int MaxErrorBytes = 4096;

        public static LocalStatusException Http(HttpStatusCode status, byte[]? raw = null, bool authentication = false)
        {
            string? code = null;
            if (!authentication && raw != null && raw.Length <= MaxErrorBytes)
            {
                try
                {
                    var body = SliceCodec.Raw(raw);
                    if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.EnumerateObject().Count() == 1 &&
                        body.TryGetProperty("error", out var value) && value.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        string? candidate = value.GetString();
                        int expected = candidate switch
                        {
                            "FIXTURE_AUTH" => 401,
                            "SESSION_REPLACED" or "VERSION_MISMATCH" or "REQUEST_CONFLICT" => 409,
                            "FIXTURE_DENIED" => 403,
                            "FIXTURE_BLOCKED" or "FIXTURE_BUSY" or "FIXTURE_TIMEOUT" => 503,
                            "FIXTURE_DB_ERROR" or "FIXTURE_RESPONSE_LIMIT" or "FIXTURE_INTERNAL" => 500,
                            _ => 0
                        };
                        if ((int)status == expected) code = candidate;
                    }
                }
                catch (FormatException) { }
            }
            return new LocalStatusException(status, code, authentication);
        }

        public static LocalConnectionReason Classify(Exception error, bool cancelled = false)
        {
            if (error is LocalStatusException http)
            {
                if (http.Code == HttpStatusCode.Unauthorized ||
                    (http.Authentication && (http.Code == HttpStatusCode.BadRequest || http.Code == HttpStatusCode.Forbidden)))
                    return LocalConnectionReason.AuthenticationFailed;
                return http.FixtureCode switch
                {
                    "SESSION_REPLACED" => LocalConnectionReason.SessionReplaced,
                    "VERSION_MISMATCH" => LocalConnectionReason.VersionMismatch,
                    "REQUEST_CONFLICT" => LocalConnectionReason.RequestConflict,
                    "FIXTURE_DENIED" => LocalConnectionReason.FixtureDenied,
                    "FIXTURE_BLOCKED" or "FIXTURE_BUSY" => LocalConnectionReason.FixtureBlocked,
                    "FIXTURE_TIMEOUT" => LocalConnectionReason.Timeout,
                    "FIXTURE_DB_ERROR" or "FIXTURE_RESPONSE_LIMIT" or "FIXTURE_INTERNAL" => LocalConnectionReason.BackendFailure,
                    _ => LocalConnectionReason.HttpFailure
                };
            }
            if (error is OperationCanceledException)
                return cancelled ? LocalConnectionReason.Cancelled : LocalConnectionReason.Timeout;
            if (error is FormatException) return LocalConnectionReason.InvalidResponse;
            if (error is PlatformNotSupportedException || error is CryptographicException || error is UnauthorizedAccessException)
                return LocalConnectionReason.StorageUnavailable;
            if (error is FileNotFoundException || error is DirectoryNotFoundException)
                return LocalConnectionReason.LocalConfiguration;
            Exception? nested = error;
            for (int depth = 0; nested != null && depth < 8; depth++, nested = nested.InnerException)
                if (nested is SocketException socket)
                    return socket.SocketErrorCode == SocketError.ConnectionRefused ? LocalConnectionReason.BackendUnavailable :
                        socket.SocketErrorCode == SocketError.TimedOut ? LocalConnectionReason.Timeout : LocalConnectionReason.NetworkFailure;
            if (error is HttpRequestException || error is IOException) return LocalConnectionReason.NetworkFailure;
            return LocalConnectionReason.UnknownFailure;
        }
    }
}
