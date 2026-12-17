using System;
using System.IO;
using Dravio.Domain.State;

namespace Dravio.IslandServer
{
    internal static class Program
    {
        static int Main(string[] args)
        {
            if (args.Length != 2 || args[0] != "--island" || !Path.IsPathFullyQualified(args[1])) return 2;
            using var input = Console.OpenStandardInput();
            using var output = Console.OpenStandardOutput();
            try
            {
                IslandRequest request;
                try { request = IslandRequest.Read(input); }
                catch (EndOfStreamException) { return 0; }
                using var session = new IslandSession(args[1], () => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                while (true)
                {
                    session.Handle(request).Write(output);
                    try { request = IslandRequest.Read(input); }
                    catch (EndOfStreamException) { return 0; }
                }
            }
            catch (Exception e)
            {
                // Keep the profile path, player data and stack out of the player log.
                string code = e is InvalidDataException || e is EndOfStreamException ? "SAVE_INVALID" :
                    e is IOException || e is UnauthorizedAccessException ? "SAVE_UNAVAILABLE" : "SERVER_ERROR";
                try { new IslandReply { Error = code }.Write(output); }
                catch (IOException) { }
                return 1;
            }
        }
    }
}
