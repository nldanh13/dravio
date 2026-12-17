using System.Diagnostics;
using System.Runtime.InteropServices;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Navigation;

namespace Dravio.IslandServer.Tests;

internal static class Program
{
    private const string Leader = "Bảo An";
    private static readonly P1Rules Rules = P1Rules.Default;

    static void Require(bool passed, string message)
    {
        if (!passed) throw new InvalidOperationException(message);
    }

    static IslandRequest Next(IslandReply prior, string endpoint, string target = null, string payload = null) =>
        new IslandRequest
        {
            Sequence = prior.Sequence + 1, Id = Guid.NewGuid().ToString("N"), Uid = prior.State.Account.Uid,
            Endpoint = endpoint, Target = target, Payload = payload
        };

    static void CheckWrite(IslandReply reply, IslandRequest request)
    {
        Require(reply.Receipt?.Accepted == true && !reply.Receipt.Pending,
            $"{request.Endpoint} failed: {reply.Error ?? reply.Receipt?.ErrorCode}");
        Require(reply.Receipt.RequestId == request.Id && reply.Sequence == request.Sequence &&
                reply.State.Account.Uid == request.Uid, "Response identity");
        Require(reply.SavedAt > 0 && reply.Now >= reply.SavedAt, "Server timestamps");
    }

    // Exercise the same private pipes the player uses. A hung child must not block CI.
    sealed class ServerChild : IDisposable
    {
        readonly Process _process;
        public ServerChild(string directory)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                ArgumentList = { typeof(IslandSession).Assembly.Location, "--island", directory },
                UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            _process = Process.Start(start);
        }

        public IslandReply Send(IslandRequest request = null)
        {
            (request ?? new IslandRequest()).Write(_process.StandardInput.BaseStream);
            return Task.Run(() => IslandReply.Read(_process.StandardOutput.BaseStream))
                .WaitAsync(TimeSpan.FromSeconds(15)).GetAwaiter().GetResult();
        }

        public void Interrupt(IslandRequest request)
        {
            using var buffer = new MemoryStream();
            request.Write(buffer);
            _process.StandardInput.BaseStream.Write(buffer.GetBuffer(), 0, checked((int)buffer.Length - 1));
            _process.StandardInput.Close();
            Require(_process.WaitForExit(5000), "Incomplete command did not end at EOF");
        }

        public void Crash() => _process.Kill();

        public void Dispose()
        {
            try
            {
                _process.StandardInput.Close();
                if (!_process.WaitForExit(5000))
                {
                    _process.Kill();
                    _process.WaitForExit();
                    throw new TimeoutException("Server did not exit after pipe close");
                }
            }
            finally { _process.Dispose(); }
        }
    }

    static void ProcessRestarts(string directory)
    {
        string uid;
        IslandRequest create;
        using (var child = new ServerChild(directory))
        {
            var initial = child.Send();
            Require(initial.Receipt == null && initial.State.TutorialBush.HasValue, "Fresh island");
            uid = initial.State.Account.Uid;
            Require(!string.IsNullOrEmpty(uid), "Persistent profile ID");
            using (var contender = new ServerChild(directory))
                Require(contender.Send().Error == "SAVE_UNAVAILABLE", "Exclusive profile lock");

            var early = child.Send(Next(initial, "tutorial.find_egg"));
            Require(early.Receipt?.Accepted == false && early.State.Eggs.Count == 0, "Skipped tutorial step");
            var intro = Next(early, "intro.complete_or_skip", payload: "mode=skip");
            var arrived = child.Send(intro);
            CheckWrite(arrived, intro);
            create = Next(arrived, LeaderCreatePresenter.Endpoint, payload: "template=m&name=" + Leader);
            CheckWrite(child.Send(create), create);
            child.Crash(); // No shutdown hook can flush progress after this point.
        }

        using (var child = new ServerChild(directory))
        {
            var resumed = child.Send();
            Require(resumed.State.Account.Uid == uid && resumed.State.Account.LeaderName == Leader &&
                    resumed.LastVisitAt > 0, "Resume on same profile after kill");
            var duplicate = child.Send(create);
            CheckWrite(duplicate, create);
            Require(duplicate.State.Revision == resumed.State.Revision, "Duplicate altered the island");
            var changed = new IslandRequest
            {
                Sequence = create.Sequence, Id = create.Id, Uid = uid,
                Endpoint = create.Endpoint, Payload = "template=m&name=Minh"
            };
            var conflict = child.Send(changed);
            Require(conflict.Receipt?.ErrorCode == "REQUEST_CONFLICT" &&
                    conflict.State.Account.LeaderName == Leader, "Changed payload replayed an accepted request");
            var find = Next(duplicate, "tutorial.find_egg");
            find.Uid = Guid.NewGuid().ToString("N");
            Require(child.Send(find).Receipt?.Accepted == false, "Cross-profile command");
            child.Interrupt(Next(child.Send(), "tutorial.find_egg"));
        }

        using (var child = new ServerChild(directory))
        {
            var check = child.Send();
            Require(check.State.Eggs.Count == 0 && check.State.TutorialBush.HasValue, "Partial command changed state");
            var find = Next(check, "tutorial.find_egg");
            var found = child.Send(find);
            CheckWrite(found, find);
            Require(found.State.StoredEggs == 1 && !found.State.TutorialBush.HasValue, "Egg claim");
            var stale = child.Send(create);
            Require(stale.Receipt?.Accepted == false && stale.State.StoredEggs == 1, "Stale sequence accepted");
        }

        string save = Path.Combine(directory, "island.sav");
        string backup = Path.Combine(directory, "island.bak");
        string staging = Path.Combine(directory, "island.tmp");
        IslandRequest place;
        using (var child = new ServerChild(directory))
        {
            var check = child.Send();
            var step = TutorialPresenter.Current(check.State, check.Now, 15, Lang.Vi, Rules);
            place = Next(check, step.Endpoint, step.TargetId, step.Payload);
            var before = File.ReadAllBytes(save);
            Directory.CreateDirectory(staging); // Force the staging write to fail, even under an admin account.
            var failure = child.Send(place);
            Require(failure.Error == "SAVE_UNAVAILABLE" && failure.Receipt == null &&
                    File.ReadAllBytes(save).SequenceEqual(before), "Uncommitted progress was acknowledged");
        }
        Directory.Delete(staging);
        using (var child = new ServerChild(directory))
        {
            var resumed = child.Send();
            Require(resumed.Sequence == place.Sequence - 1 && resumed.State.StoredEggs == 1 &&
                    resumed.State.Jobs.Count == 0, "Failed commit changed player progress");
            var placed = child.Send(place);
            CheckWrite(placed, place);
            Require(placed.State.StoredEggs == 0 && placed.State.Jobs.Single().Kind == JobKind.Incubate,
                "Original request could not recover after write failure");
        }

        var previous = File.ReadAllBytes(backup);
        var bytes = File.ReadAllBytes(save);
        bytes[^1] ^= 1;
        foreach (byte[] damaged in new[] { bytes, bytes[..3], Array.Empty<byte>() })
        {
            File.WriteAllBytes(save, damaged);
            using var child = new ServerChild(directory);
            Require(child.Send().Error == "SAVE_INVALID", "Corruption must never create a fresh player");
            Require(File.ReadAllBytes(save).SequenceEqual(damaged) && File.ReadAllBytes(backup).SequenceEqual(previous),
                "Failed open modified the save or its backup");
        }
        File.Delete(save);
        using (var child = new ServerChild(directory))
            Require(child.Send().Error == "SAVE_INVALID" && !File.Exists(save), "Missing save silently reset player");
        Console.WriteLine("PASS process lock, disconnect, restart, replay, failed commit, damaged and missing saves");
    }

    // The test clock lives inside the server. Never accept a player's timestamp, inventory or save image.
    // Recreate the entire session between steps and read only the player's projected reply.
    static void PlayThrough(string directory)
    {
        long now = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
        IslandReply Exchange(IslandRequest request = null)
        {
            using var session = new IslandSession(directory, () => now);
            using var stream = new MemoryStream();
            session.Handle(request ?? new IslandRequest()).Write(stream);
            stream.Position = 0;
            return IslandReply.Read(stream);
        }
        var current = Exchange();
        var uid = current.State.Account.Uid;
        void Resume(long at)
        {
            Require(at >= now, "Missing or past job deadline");
            now = at;
            var fresh = Exchange();
            Require(fresh.Now == now && fresh.LastVisitAt == current.SavedAt &&
                    fresh.State.Account.Uid == uid, "Session resume");
            current = fresh;
        }
        FakeReceipt Submit(string endpoint, string target = null, string payload = null)
        {
            var command = Next(current, endpoint, target, payload);
            current = Exchange(command);
            CheckWrite(current, command);
            var receipt = current.Receipt;
            var checkpoint = IslandSnapshotCodec.EncodeView(current.State);
            current = Exchange(command);
            CheckWrite(current, command);
            Require(checkpoint.SequenceEqual(IslandSnapshotCodec.EncodeView(current.State)),
                "Retry changed island for " + endpoint);
            return receipt;
        }
        FakeReceipt Choose(ActionVM action)
        {
            Require(action?.Enabled == true, "Disabled action " + action?.Endpoint + ": " + action?.DisabledReasonText);
            return Submit(action.Endpoint, action.TargetId, action.Payload);
        }
        string Hatch(string eggId)
        {
            var screen = HatchPresenter.Screen(current.State, eggId, "newest", now, Lang.Vi, Rules);
            var job = Choose(screen.Start).StartedJob;
            Require(job.EggId == eggId && job.Inheritance == null, "Incubation target and privacy");
            Resume(job.EndAt);
            var ready = HatchPresenter.Screen(current.State, null, "newest", now, Lang.Vi, Rules);
            var hatch = Choose(ready.Slots.Single(s => s.Claim?.TargetId == job.Id).Claim);
            return hatch.NewDragon.Id;
        }

        foreach (var step in TutorialPresenter.Steps)
        {
            var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, Rules);
            Require(prompt.Def.Id == step.Id, "Unexpected tutorial step");
            if (prompt.SecondsLeft > 0) Resume(now + prompt.SecondsLeft);
            if (step.Endpoint == LeaderCreatePresenter.Endpoint)
                Submit(step.Endpoint, payload: "template=m&name=" + Leader);
            else
                Submit(step.Endpoint, prompt.TargetId, prompt.Payload);
        }

        var first = current.State.Dragons.Single().Id;
        Require(current.State.Account.TutorialDone && current.State.Building(TutorialPresenter.FarmId) != null,
            "Tutorial farm and guide progress");
        var upgrade = Submit(BuildingPresenter.UpgradeEndpoint, "B_HQ").StartedJob;
        Resume(upgrade.EndAt);
        Require(current.FinishedWhileAway == 1, "Remember a completed upgrade after its job disappears");
        Require(current.State.Account.HqLevel == 2 && current.State.Building("B_HQ").Level == 2, "HQ completion");
        Resume(DemoGrowth.NextAt(current.State.Dragon(first)));
        var party = new[] { first, null, null, null, null };
        var fight = Submit(PvePresenter.ResolveEndpoint, "PVE_001",
            PvePresenter.Payload("PVE_001", party, "nearest", Rules));
        Require(fight.Battle is { Win: true, FirstWin: true } && fight.Battle.Log.Count > 0 &&
                current.Receipt.Battle.Log.Count == fight.Battle.Log.Count, "Persisted battle record");
        Require(current.State.Pve.FirstWins.Contains("PVE_001") &&
                current.State.Pve.LastLineup[0] == first, "First win and squad");

        SkillsScreenVM Skills() => SkillsPresenter.Screen(current.State, first, "SKL_001", Lang.Vi, Rules, now);
        Choose(Skills().LearnOptions.Single(x => x.ItemId == "ITM_021").Learn);
        Choose(Skills().Equip);
        Choose(Skills().Upgrade);
        string second = Hatch(current.State.Eggs.Single().Id);
        Resume(DemoGrowth.NextAt(current.State.Dragon(second)));
        Resume(DemoGrowth.NextAt(current.State.Dragon(second)));
        string[] parents = { first, second };
        var breed = Choose(BreedPresenter.Screen(current.State, first, second, now, Lang.Vi, Rules).Start);
        Require(breed.StartedJob.Inheritance == null && current.State.Jobs.Single().Inheritance == null,
            "Hidden inheritance leaked during breeding");
        Resume(breed.StartedJob.EndAt);
        var egg = current.State.Eggs.Single();
        Require(egg.ParentIds.SequenceEqual(parents) && egg.SpeciesId == null &&
                egg.Inheritance == null && HatchPresenter.HatchSeconds(egg, Rules) > 0, "Private sealed egg");
        string third = Hatch(egg.Id);
        Require(current.State.Dragon(third).Age == AgeStage.Baby, "Newborn stage");
        var wallet = (current.State.Balance("gold"), current.State.Balance("food"));
        Resume(now + 2 * 86400);
        Require(current.GrownWhileAway == 1 && current.FinishedWhileAway == 0, "Count the growing child once per visit");
        Require(current.State.Dragon(third).Age == AgeStage.Adult, "Two days of offline progress");

        // A normal server process now catches up from a previous day, without any test clock.
        using var child = new ServerChild(directory);
        var returned = child.Send();
        Require(returned.GrownWhileAway == 0 && returned.FinishedWhileAway == 0, "Old progress should not be repeated");
        var island = returned.State;
        Require(island.Account.Uid == uid && island.Account.LeaderName == Leader && island.Account.TutorialDone &&
                island.Account.HqLevel == 2 && island.Dragons.Count == 3, "Player progress after absence");
        Require(island.Dragon(first).Skills.Single(s => s.Id == "SKL_001") is { Slot: 2, Level: 2 },
            "Learned and equipped skill lost");
        Require(island.Dragon(third).ParentIds.SequenceEqual(parents) &&
                island.Dragon(third).KnownGenes.Count == 10 && island.Dragon(third).Age == AgeStage.Adult,
            "Family and growth after absence");
        Require((island.Balance("gold"), island.Balance("food")) == wallet && !island.Eggs.Any(),
            "Wallet and claimed egg");
        Console.WriteLine("PASS tutorial, farm, HQ, PvE, skills, eggs, family and two-day return");
    }

    static async Task PlayerConnection(string directory)
    {
        // Use the built apphost with the same runtime that is running this test.
        var runtime = RuntimeEnvironment.GetRuntimeDirectory();
        Environment.SetEnvironmentVariable("DOTNET_ROOT", Path.GetFullPath(Path.Combine(runtime, "..", "..", "..")));
        string executable = Path.Combine(AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "Dravio.IslandServer.exe" : "Dravio.IslandServer");
        using (var missing = new IslandConnection(executable + ".missing", directory))
            Require((await missing.Exchange(new IslandRequest())).Error == "SERVER_MISSING" &&
                    !Directory.Exists(directory), "Missing server started a replacement island");

        using var player = new IslandConnection(executable, directory);
        IslandRequest intro;
        using (var initial = new IslandConnection(executable, directory))
        {
            var loaded = await initial.Exchange(new IslandRequest());
            Require(loaded.State?.TutorialBush != null, "Cannot launch server apphost: " + loaded.Error);
            intro = Next(loaded, "intro.complete_or_skip", payload: "mode=complete");
            CheckWrite(await initial.Exchange(intro), intro);
            Require((await player.Exchange(new IslandRequest())).Error == "SAVE_UNAVAILABLE",
                "Concurrent second player must not take over the island");
        }

        var restored = await player.Exchange(new IslandRequest());
        Require(restored.State.Account.Uid == intro.Uid && restored.State.Account.TutorialFlags.Contains("intro_seen"),
            "Player retry did not recover the existing island");
        CheckWrite(await player.Exchange(intro), intro);
        var leader = Next(restored, LeaderCreatePresenter.Endpoint, payload: "template=m&name=" + Leader);
        CheckWrite(await player.Exchange(leader), leader);
        player.Dispose(); // End the first connection before creating a new owner.
        using (var reopened = new IslandConnection(executable, directory))
        {
            var prior = await reopened.Exchange(new IslandRequest());
            Require(prior.State.Account.LeaderName == Leader && prior.Sequence == leader.Sequence,
                "Lost name after restart");
        }
        File.WriteAllBytes(Path.Combine(directory, "island.sav"), Array.Empty<byte>());
        using var stopped = new IslandConnection(executable, directory);
        Require((await stopped.Exchange(new IslandRequest())).Error == "SAVE_INVALID", "Expected save error");
        Console.WriteLine("PASS player adapter, missing server, lock, reconnect, UTF-8 paths and restart");
    }

    static async Task Main()
    {
        var root = Directory.CreateTempSubdirectory("Dravio-");
        try
        {
            await PlayerConnection(Path.Combine(root.FullName, "Trở về đảo"));
            ProcessRestarts(Path.Combine(root.FullName, "Hồ sơ đảo"));
            PlayThrough(Path.Combine(root.FullName, "journey"));
        }
        finally { root.Delete(true); }
    }
}
