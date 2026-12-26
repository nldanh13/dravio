using System.Diagnostics;
using WingsToLight.QA.Playtester;

// dotnet run --project Backend/QA/Playtester -c Release [-- all|newbie|grinder|chaos] [--seed N] [--commands N] [--out DIR]
Console.OutputEncoding = System.Text.Encoding.UTF8;
if (args is ["prepare-p1-battle", var directory, .. var features])
{
    P1Battle.Prepare(directory, features);
    return 0;
}
string Option(string name, string fallback)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
}
string profile = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "all";
if (profile is not ("all" or "newbie" or "grinder" or "chaos"))
{
    Console.Error.WriteLine("Hồ sơ: all | newbie | grinder | chaos");
    return 2;
}
int seed = int.Parse(Option("--seed", "20261223")), commands = int.Parse(Option("--commands", "300"));
string output = Path.GetFullPath(Option("--out", Path.Combine(Repo.Root, "Backend/QA/Playtester/out")));

var report = new Report();
report.Line("# Wings to Light Automated Playtester · Backend");
report.Line();
report.Line($"Chạy {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC trên Backend/IslandServer, seed {seed}.");
var saves = Directory.CreateTempSubdirectory("Wings-playtest-");
var clock = Stopwatch.StartNew();

void Play(string name, Action run)
{
    if (profile != "all" && profile != name) return;
    // A crash in one profile is a finding, not a reason to skip the others.
    try { run(); }
    catch (Exception e)
    {
        report.Line("- CRASH " + e);
        report.Break($"Máy chủ hoặc bot dừng đột ngột trong hồ sơ {name}", e.Message, $"playtest {name} --seed {seed}");
    }
}

try
{
    Play("newbie", () => Newbie.Run(report, saves.FullName));
    Play("grinder", () => Grinder.Run(report, saves.FullName, output));
    Play("chaos", () => ChaosMonkey.Run(report, saves.FullName, seed, commands));
}
finally { saves.Delete(true); }
report.Save(output);
Console.WriteLine($"Báo cáo: {Path.Combine(output, "report.md")} ({clock.Elapsed.TotalSeconds:0} giây)");
return report.Broken == 0 ? 0 : 1;
