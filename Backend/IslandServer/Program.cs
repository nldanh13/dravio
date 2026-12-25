using System;
using System.IO;
using Dravio.Domain.State;

namespace Dravio.IslandServer
{
    internal static class Program
    {
        static int Main(string[] args)
        {
            if (args.Length != 2 || (args[0] != "--island" && args[0] != "--island-p1" && args[0] != "--room" && args[0] != "--room-p1" && args[0] != "--replay-battle") ||
                !Path.IsPathFullyQualified(args[1])) return 2;
            if (args[0] == "--replay-battle") return BattleCapture.RunReplay(args[1], Console.Out);
            using var input = Console.OpenStandardInput();
            using var output = Console.OpenStandardOutput();
            if (args[0] == "--room" || args[0] == "--room-p1") return RoomWorker.Run(args[1], input, output, args[0] == "--room-p1");
            try
            {
                IslandRequest request;
                try { request = IslandRequest.Read(input); }
                catch (EndOfStreamException) { return 0; }
                bool p1Only = args[0] == "--island-p1";
                using var session = new IslandSession(args[1], () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    expeditions: p1Only ? false : null, survival: p1Only ? false : null, research: p1Only ? false : null,
                    decorations: p1Only ? false : null, genetics: p1Only ? false : null, story: p1Only ? false : null, evolution: p1Only ? false : null,
                    achievements: p1Only ? false : null, events: p1Only ? false : null, forge: p1Only ? false : null, scrolls: p1Only ? false : null, weekly: p1Only ? false : null, festivals: p1Only ? false : null, layouts: p1Only ? false : null, mastery: p1Only ? false : null, statuses: p1Only ? false : null, secondForms: p1Only ? false : null, history: p1Only ? false : null, skillSets: p1Only ? false : null, memories: p1Only ? false : null);
                while (true)
                {
                    session.Handle(request).Write(output);
                    try { request = IslandRequest.Read(input); }
                    catch (EndOfStreamException) { return 0; }
                }
            }
            catch (Exception e)
            {
                try { new IslandReply { Error = ErrorCode(e) }.Write(output); }
                catch (IOException) { }
                return 1;
            }
        }

        // Keep the profile path, player data and stack off both transports.
        internal static string ErrorCode(Exception e) =>
            e is InvalidDataException || e is EndOfStreamException ? "SAVE_INVALID" :
            e is IOException || e is UnauthorizedAccessException ? "SAVE_UNAVAILABLE" : "SERVER_ERROR";
    }
}
