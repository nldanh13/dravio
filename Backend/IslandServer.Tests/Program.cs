using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using WingsToLight.UI.Navigation;

namespace WingsToLight.IslandServer.Tests;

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
        public ServerChild(string directory, bool p1Only = false)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                ArgumentList = { typeof(IslandSession).Assembly.Location, p1Only ? "--island-p1" : "--island", directory },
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

    static void CheckSnapshotPublication(string directory)
    {
        string primary = Path.Combine(directory, "island.sav");
        string backup = Path.Combine(directory, "island.bak");
        string temp = Path.Combine(directory, "island.tmp");
        using var store = new IslandStore(directory);
        byte[] first = { 1, 2, 3 }, second = { 4, 5, 6 };
        store.Commit(first);
        byte[] committed = File.ReadAllBytes(primary);
        File.WriteAllBytes(temp, new byte[] { 0 });
        Require(store.Load().SequenceEqual(first), "Partial staging data replaced primary");
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(backup);
            bool failed = false;
            try { store.Commit(second); }
            catch (IOException) { failed = true; }
            Directory.Delete(backup);
            Require(failed && File.ReadAllBytes(primary).SequenceEqual(committed), "Backup failure moved primary");

            // Deny rename after the backup is published. The primary and
            // backup must still contain the last acknowledged state.
            using (File.Open(primary, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                failed = false;
                try { store.Commit(second); }
                catch (IOException) { failed = true; }
                Require(failed && File.ReadAllBytes(primary).SequenceEqual(committed) &&
                    File.ReadAllBytes(backup).SequenceEqual(committed), "Interrupted publication lost a snapshot");
            }
        }
        store.Commit(second);
        Require(store.Load().SequenceEqual(second) && File.ReadAllBytes(backup).SequenceEqual(committed)
            && !File.Exists(temp), "Bad snapshot rotation after retry");
        Console.WriteLine("PASS interrupted snapshot publication and backup rotation");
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

    static IslandReply Project(IslandSession session, IslandRequest request = null)
    {
        using var stream = new MemoryStream();
        session.Handle(request ?? new IslandRequest()).Write(stream);
        stream.Position = 0;
        return IslandReply.Read(stream);
    }

    // A fresh campaign, no grants, no edits to player state. The clock is
    // test-only and advances exactly 30 minutes (plus the later fixture
    // coverage below, deliberately separate from new-player progression).
    static void AlphaFirstThirtyMinutes(string directory)
    {
        long start = 1800000000, now = start;
        IslandReply current;
        using (var session = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            current = Project(session);
            string uid = current.State.Account.Uid;
            Require(!current.State.Core.Enabled && !current.State.World.Enabled, "P1 gates on fresh profile");
            void Send(string endpoint, string target = null, string payload = null)
            {
                var request = Next(current, endpoint, target, payload);
                current = Project(session, request);
                CheckWrite(current, request);
            }
            void Advance(long at)
            {
                Require(at >= now && at <= start + 1800, "FTUE reached a deadline beyond 30 minutes");
                now = at; current = Project(session);
            }
            // TUT_001 is the region/bootstrap prerequisite on fresh campaign
            // creation, not a second client action. TUT_002–011 are ten actions.
            Require(current.State.Account.TutorialFlags.Contains("region_ok"), "FTUE TUT_001 bootstrap");
            int steps = 1;
            foreach (var step in TutorialPresenter.Steps)
            {
                var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, Rules);
                Require(prompt?.Def.Id == step.Id, "FTUE step " + step.Id);
                if (prompt.SecondsLeft > 0) Advance(now + prompt.SecondsLeft);
                Send(step.Endpoint, prompt.TargetId, step.Endpoint == LeaderCreatePresenter.Endpoint
                    ? "template=m&name=" + Leader : prompt.Payload);
                steps++;
            }
            Require(steps == 11 && current.State.Account.TutorialDone && current.State.Dragons.Count == 1,
                "FTUE must finish all eleven steps");
            string first = current.State.Dragons.Single().Id;
            string farm = TutorialPresenter.FarmId;
            Require(current.State.Building(farm) != null && current.State.Account.TutorialFlags.Contains("first_feed"),
                "FTUE build, first harvest and feed");
            var upgrade = Next(current, BuildingPresenter.UpgradeEndpoint, "B_HQ");
            current = Project(session, upgrade); CheckWrite(current, upgrade);
            long deadline = current.Receipt.StartedJob.EndAt;
            Require(deadline > now, "HQ upgrade must have a real deadline");
            if (deadline <= start + 1800) Advance(deadline);
            Advance(start + 1800);
            var farmState = current.State.Building(farm);
            long amount = BuildingPresenter.BufferNow(farmState, now);
            Require(amount > 0, "Farm did not produce during the first 30 minutes");
            long food = current.State.Balance("food");
            Send(BuildingPresenter.CollectEndpoint, farm);
            Require(current.State.Balance("food") == food + amount, "Collect lost or duplicated food");
            var dragon = current.State.Dragon(first);
            var feed = DragonPresenter.Profile(current.State, dragon, now, Lang.Vi, Rules).Feed;
            if (feed.Enabled) Send(feed.Endpoint, feed.TargetId, feed.Payload);
            else Require(dragon.Satiety >= 100, "Feeding blocked unexpectedly");
            Require(current.State.Dragon(first).Age == AgeStage.Baby &&
                DemoGrowth.NextAt(current.State.Dragon(first)) > now, "Frozen growth must not be accelerated for Alpha");
            var attempt = Next(current, PvePresenter.ResolveEndpoint, "PVE_001",
                PvePresenter.Payload("PVE_001", new[] { first, null, null, null, null }, "nearest", Rules));
            current = Project(session, attempt);
            Require(current.Receipt?.Accepted == false && current.Receipt.ErrorCode == "DRAGON_INELIGIBLE" &&
                current.State.Pve.History.Count == 0, "Under-age dragon must not enter PvE");
            Require(current.State.Account.Uid == uid && !current.State.World.Enabled && !current.State.Core.Enabled,
                "P1 scope drifted");
        }
        // Routine non-battle replies intentionally omit archive data. Compare
        // like-for-like projections and verify the full archive independently.
        byte[] saved = IslandSnapshotCodec.EncodeView(current.State, includeHistory: false);
        using (var reopened = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            var restored = Project(reopened);
            Require(restored.Sequence == current.Sequence && restored.State.Pve.History.Count == 0 &&
                saved.SequenceEqual(IslandSnapshotCodec.EncodeView(restored.State, includeHistory: false)),
                "FTUE save changed at same timestamp on reopen");
        }
        Require(new FileInfo(Path.Combine(directory, "island.sav")).Length > 0 &&
                new FileInfo(Path.Combine(directory, "island.bak")).Length > 0, "Both save files must exist");
        Console.WriteLine("PASS Alpha P1 first 30 simulated minutes: 11 tutorial steps, harvest/build/feed, growth gate, save/reopen");
    }

    // PvE 1–4 require a mature team. A separate disposable QA fixture
    // exercises all four battles through the real session and codecs, not
    // an override of the fresh player's frozen growth or balance.
    static void AlphaFourStageReplay(string directory)
    {
        const long now = 1800000000;
        IslandReply current;
        var records = new List<byte[]>();
        using (var session = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            var initial = session.Handle(new IslandRequest());
            var island = initial.State;
            island.Account.TutorialDone = true;
            island.Account.LeaderName = Leader;
            island.Account.HqLevel = 2;
            island.Dragons.AddRange(FakeIsland.CreateBreeding(now).Dragons.Where(d =>
                d.Id == "DRG_A2" || d.Id == "DRG_A4" || d.Id == "DRG_A6"));
            island.Pve.FirstWins.Clear();
            current = Project(session);
            for (int stage = 1; stage <= 4; stage++)
            {
                string id = $"PVE_{stage:000}";
                Require(PvePresenter.LockReason(current.State, Rules.Pve.Get(id), Lang.Vi) == null, "Stage unexpectedly locked " + id);
                var party = new[] { "DRG_A2", "DRG_A4", "DRG_A6", null, null };
                var request = Next(current, PvePresenter.ResolveEndpoint, id, PvePresenter.Payload(id, party, "nearest", Rules));
                current = Project(session, request); CheckWrite(current, request);
                Require(current.Receipt.Battle is { Win: true, FirstWin: true }, "QA mature squad failed " + id);
                var bytes = BattleBytes(current.Receipt.Battle);
                records.Add(bytes);
                var duplicate = Project(session, request); CheckWrite(duplicate, request);
                Require(bytes.SequenceEqual(BattleBytes(duplicate.Receipt.Battle)) && duplicate.State.Pve.History.Count == stage,
                    "Retry duplicated battle history");
                current = duplicate;
            }
        }
        using (var reopened = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            var restored = Project(reopened);
            Require(restored.Sequence == current.Sequence && restored.State.Pve.History.Count == 4 &&
                restored.State.Account.Uid == current.State.Account.Uid, "Replay archive lost on reopen");
            var saved = IslandSnapshotCodec.EncodeView(restored.State);
            for (int i = 0; i < 4; i++)
            {
                var battle = restored.State.Pve.History[i].Outcome;
                Require(records[3-i].SequenceEqual(BattleBytes(battle)), "Battle history changed");
                var playback = DemoReplay.Playback(battle, Rules);
                Require(playback != null, "Missing replay");
                playback.AdvanceTo(ReplayPresenter.EndTick(battle));
                Require(playback.Finished, "Replay did not finish");
            }
            Require(saved.SequenceEqual(IslandSnapshotCodec.EncodeView(restored.State)), "Replay mutated saved player");
        }
        Console.WriteLine("PASS Alpha P1 PvE 001–004, idempotent retry and archived replay (mature disposable fixture)");
    }

    static async Task AlphaLaunchScope(string directory)
    {
        string executable = Path.Combine(AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "WingsToLight.IslandServer.exe" : "WingsToLight.IslandServer");
        // Use the same cases for inherited flags and individual leaks in a reply.
        var flags = new Dictionary<string, Action<IslandState, bool>>
        {
            ["WINGS_SURVIVAL"] = (s, on) => s.Core.Enabled = on,
            ["WINGS_EXPEDITIONS"] = (s, on) => s.World.Enabled = on,
            ["WINGS_RESEARCH"] = (s, on) => s.Research.Enabled = on,
            ["WINGS_DECORATIONS"] = (s, on) => s.Decor.Enabled = on,
            ["WINGS_GENETICS"] = (s, on) => s.Genome.Enabled = on,
            ["WINGS_STORY"] = (s, on) => s.StoryEnabled = on,
            ["WINGS_EVOLUTION"] = (s, on) => s.Evolution.Enabled = on,
            ["WINGS_EVOLUTION_E2"] = (s, on) => s.Evolution.SecondEnabled = on,
            ["WINGS_EVOLUTION_E3"] = (s, on) => s.Evolution.ThirdEnabled = on,
            ["WINGS_EVOLUTION_REWARDS"] = (s, on) => s.Evolution.RewardsEnabled = on,
            ["WINGS_EVOLUTION_BRANCH"] = (s, on) => s.Evolution.BranchEnabled = on,
            ["WINGS_ACHIEVEMENTS"] = (s, on) => s.AchievementsEnabled = on,
            ["WINGS_EVENTS"] = (s, on) => s.EventsEnabled = on,
            ["WINGS_FORGE"] = (s, on) => s.Forge.Enabled = on,
            ["WINGS_SCROLLS"] = (s, on) => s.ScrollsEnabled = on,
            ["WINGS_WEEKLY"] = (s, on) => s.MoreWeekly = on,
            ["WINGS_FESTIVALS"] = (s, on) => s.Festival.Enabled = on,
            ["WINGS_LAYOUTS"] = (s, on) => s.Layouts.Enabled = on,
            ["WINGS_MASTERY"] = (s, on) => s.Mastery.Enabled = on,
            ["WINGS_STATUSES"] = (s, on) => s.StatusesEnabled = on,
            ["WINGS_HISTORY"] = (s, on) => s.History.Enabled = on,
            ["WINGS_SKILL_SETS"] = (s, on) => s.SkillSets.Enabled = on,
            ["WINGS_MEMORIES"] = (s, on) => s.Memories.Enabled = on
        };
        var previous = flags.Keys.ToDictionary(name => name, name => Environment.GetEnvironmentVariable(name));
        try
        {
            foreach (var name in flags.Keys) Environment.SetEnvironmentVariable(name, "1");
            using var child = new IslandConnection(executable, directory, p1Only: true);
            var view = await child.Exchange(new IslandRequest());
            Require(view.Error == null && IslandConnection.IsP1(view) && !child.Realtime,
                "Alpha client leaked inherited experimental flags");
            // Alter only the in-memory reply. A single leaked flag must invalidate P1.
            foreach (var (flag, set) in flags)
            {
                set(view.State, true);
                Require(!IslandConnection.IsP1(view), $"P1 reply accepted {flag}");
                set(view.State, false);
                Require(IslandConnection.IsP1(view), $"P1 reply still rejected after clearing {flag}");
            }

            // Bypass the client's environment cleanup. Reopen the same two saves.
            string directUid = null, roomUid = null;
            for (int pass = 0; pass < 2; pass++)
            {
                using var direct = new ServerChild(directory + "-direct", p1Only: true);
                var serverView = direct.Send();
                var room = RoomWorkerTests.ReadP1(directory + "-room");
                Require(serverView.Error == null && IslandConnection.IsP1(serverView),
                    "Explicit P1 server mode accepted inherited feature flags");
                Require(room.Error == null && IslandConnection.IsP1(room), "P1 room inherited trial features");
                directUid ??= serverView.State.Account.Uid;
                roomUid ??= room.State.Account.Uid;
                Require(serverView.State.Account.Uid == directUid && room.State.Account.Uid == roomUid,
                    "P1 mode did not reopen the same save");
            }
        }
        finally
        {
            foreach (var pair in previous) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
        Console.WriteLine("PASS Alpha P1 private child ignores inherited feature flags");
    }

    static byte[] BattleBytes(BattleOutcome battle) =>
        IslandSnapshotCodec.EncodeViewReceipt(new FakeReceipt { Battle = battle });

    static void BreedingDraws()
    {
        const long now = 1760000000;
        string Roll(string id, int roll)
        {
            var state = FakeIsland.CreateBreeding(now);
            var start = BreedPresenter.Screen(state, "DRG_A4", "DRG_A6", now, Lang.Vi, Rules).Start;
            int count = 0;
            using var engine = new FakeServer(state, Rules, () => now, bound =>
            {
                Require(bound == 10000, "Breeding weights must be in basis points");
                count++;
                return roll;
            });
            var invalid = engine.Resolve("invalid", start.Endpoint, null, "");
            Require(!invalid.Accepted && count == 0, "Invalid pair consumed a draw");
            var receipt = engine.Resolve(id, start.Endpoint, null, start.Payload);
            Require(receipt.Accepted && count >= 23, "Server draw missing for species, rarity, element or alleles");
            int drawn = count;
            var retry = engine.Resolve(id, start.Endpoint, null, start.Payload);
            Require(count == drawn && retry == receipt, "Retry rerolled inheritance");
            var privateCopy = IslandSnapshotCodec.DecodeReceipt(IslandSnapshotCodec.EncodeReceipt(receipt));
            var publicCopy = IslandSnapshotCodec.DecodeViewReceipt(IslandSnapshotCodec.EncodeViewReceipt(receipt));
            Require(privateCopy.StartedJob.Inheritance != null && publicCopy.StartedJob.Rarity == null &&
                    publicCopy.StartedJob.Inheritance == null, "Private and public breeding receipts");
            return privateCopy.StartedJob.Rarity;
        }
        var low = Roll("pair", 0);
        Require(low == Roll("other", 0) && low != Roll("pair", 9999),
            "The request ID must not determine the server roll");
        Console.WriteLine("PASS server-controlled breeding draws, retries and private receipts");
    }

    // The test clock lives inside the server. Reopen between steps except for
    // consecutive rematches, which also exercise live updates to an open island.
    static void PlayThrough(string directory)
    {
        long now = DateTimeOffset.UtcNow.AddDays(-3).ToUnixTimeSeconds();
        IslandReply Exchange(IslandRequest request = null)
        {
            using var session = new IslandSession(directory, () => now);
            return Project(session, request);
        }
        var current = Exchange();
        var uid = current.State.Account.Uid;
        Require(current.State.Pve.History.Count == 0, "New island with someone else's battles");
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
            bool bred = current.State.Egg(eggId).Source == "breed";
            var screen = HatchPresenter.Screen(current.State, eggId, "newest", now, Lang.Vi, Rules);
            var job = Choose(screen.Start).StartedJob;
            Require(job.EggId == eggId && job.Inheritance == null, "Incubation target and privacy");
            Require(bred ? job.Rarity == null && job.SpeciesId == null && screen.Detail.RarityText == null
                         : job.Rarity != null && screen.Detail.RarityText != null, "Egg preview privacy");
            Resume(job.EndAt);
            if (bred) Require(current.State.Jobs.Single(j => j.Id == job.Id).Rarity == null,
                "Reopening the game leaked incubation rarity");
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
        var firstRecord = current.State.Pve.History.Single();
        Require(firstRecord.Sequence == current.Sequence && firstRecord.PlayedAt == now &&
                firstRecord.Tactics == "nearest" &&
                BattleBytes(firstRecord.Outcome).SequenceEqual(BattleBytes(fight.Battle)),
            "First battle and its cold retry must produce a single matching record");
        // Risk batch 6: the captured input replays the reported battle exactly,
        // and a changed dragon is detected instead of silently "reproducing".
        var captured = File.ReadAllBytes(Path.Combine(directory, BattleCapture.FileName));
        Require(BattleCapture.Replay(captured, out var replayed) &&
                BattleBytes(replayed.Battle).SequenceEqual(BattleBytes(fight.Battle)),
            "Captured battle input did not replay the same battle");
        var input = BattleCapture.Decode(captured);
        var altered = IslandSnapshotCodec.Decode(input.Island);
        altered.Dragons.Single(d => d.Id == first).Level += 20;
        Require(!BattleCapture.Replay(BattleCapture.Encode(input.Now, IslandSnapshotCodec.Encode(altered),
                input.Request, input.ReceiptHash, input.Seed.Value), out _), "Replay ignored a changed battle input");
        var replayTool = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            ArgumentList = { typeof(IslandSession).Assembly.Location, "--replay-battle",
                Path.Combine(directory, BattleCapture.FileName) },
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
        };
        using (var tool = Process.Start(replayTool))
        {
            string printed = tool.StandardOutput.ReadToEnd();
            Require(tool.WaitForExit(30000) && tool.ExitCode == 0 && printed.StartsWith("MATCH"),
                "Replay command did not reproduce the captured battle");
        }

        // All rematches share a timestamp. Sorting by time alone could retain
        // the wrong fight or lose a result. Vary slots and tactics each time.
        var expected = new List<(long sequence, long at, int slot, string tactics, byte[] outcome)>();
        using (var session = new IslandSession(directory, () => now))
        {
            current = Project(session);
            for (int i = 0; i < BattleRecord.Limit + 1; i++)
            {
                int slot = i % PveCatalog.TeamMax;
                var squad = new string[PveCatalog.TeamMax];
                squad[slot] = first;
                string tactics = PvePresenter.Tactics[i % PvePresenter.Tactics.Length];
                var command = Next(current, PvePresenter.ResolveEndpoint, "PVE_001",
                    PvePresenter.Payload("PVE_001", squad, tactics, Rules));
                current = Project(session, command);
                CheckWrite(current, command);
                var result = current.Receipt.Battle;
                expected.Insert(0, (command.Sequence, now, slot, tactics, BattleBytes(result)));
                var history = current.State.Pve.History;
                Require(history.Count == Math.Min(i + 2, BattleRecord.Limit) &&
                        history[0].Sequence == command.Sequence && !result.FirstWin, "Live battle history");
                if (i == 0)
                {
                    byte[] before = IslandSnapshotCodec.EncodeView(current.State);
                    current = Project(session, command);
                    CheckWrite(current, command);
                    Require(before.SequenceEqual(IslandSnapshotCodec.EncodeView(current.State)),
                        "Repeat battle retry duplicated rewards, daily usage or history");
                }
            }
            Require(current.State.Pve.RepeatUsed == PveCatalog.RepeatCapPerDay && current.Receipt.Battle.Rewards == null &&
                    current.Receipt.Battle.Xp == 0, "Recorded rematch exceeded daily rewards");
            var empty = Next(current, PvePresenter.ResolveEndpoint, "PVE_001",
                PvePresenter.Payload("PVE_001", null, "nearest", Rules));
            current = Project(session, empty);
            Require(current.Receipt?.ErrorCode == "LINEUP_INVALID", "Empty squad accepted");
        }

        SkillsScreenVM Skills() => SkillsPresenter.Screen(current.State, first, "SKL_001", Lang.Vi, Rules, now);
        Choose(Skills().LearnOptions.Single(x => x.ItemId == "ITM_021").Learn);
        Choose(Skills().Equip);
        Choose(Skills().Upgrade);
        var supportEgg = current.State.Eggs.Single(e => e.Source == "journey");
        Require(supportEgg.SpeciesId is "DRG_002" or "DRG_003" or "DRG_004", "TUT_021 release species");
        string second = Hatch(current.State.Eggs.Single(e => e.Source != "journey").Id);
        Resume(DemoGrowth.NextAt(current.State.Dragon(second)));
        Resume(DemoGrowth.NextAt(current.State.Dragon(second)));
        string[] parents = { first, second };
        var breed = Choose(BreedPresenter.Screen(current.State, first, second, now, Lang.Vi, Rules).Start);
        Require(breed.StartedJob.Inheritance == null && current.State.Jobs.Single().Inheritance == null &&
                breed.StartedJob.Rarity == null && current.State.Jobs.Single().Rarity == null,
            "Hidden inheritance leaked during breeding");
        DemoInheritance sealedBirth;
        using (var session = new IslandSession(directory, () => now))
        {
            var saved = session.Handle(new IslandRequest()).State;
            Require(parents.All(id => saved.Dragon(id).Inheritance != null), "Founder allele pairs missing");
            sealedBirth = saved.Jobs.Single().Inheritance;
            Require(sealedBirth != null && sealedBirth.Rarity == saved.Jobs.Single().Rarity,
                "Missing private inheritance on disk");
        }
        Resume(breed.StartedJob.EndAt);
        var egg = current.State.Eggs.Single(e => e.Source == "breed");
        Require(egg.ParentIds.SequenceEqual(parents) && egg.SpeciesId == null && egg.Rarity == null &&
                egg.Inheritance == null && HatchPresenter.HatchSeconds(egg, Rules) > 0, "Private sealed egg");
        string third = Hatch(egg.Id);
        var newborn = current.State.Dragon(third);
        var expectedBirth = new DragonState();
        sealedBirth.Reveal(expectedBirth);
        Require(newborn.Rarity == sealedBirth.Rarity && newborn.SpeciesId == sealedBirth.SpeciesId &&
                newborn.KnownGenes.OrderBy(g => g.Key).SequenceEqual(expectedBirth.KnownGenes.OrderBy(g => g.Key)),
            "Hatch must reveal exactly the saved server result");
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
        Require((island.Balance("gold"), island.Balance("food")) == wallet && island.Eggs.Single().Id == supportEgg.Id,
            "Wallet and claimed egg");
        var poll = child.Send();
        Require(poll.State.Pve.History.Count == 0, "Routine poll retransmitted the archive");
        IslandSnapshotCodec.CopyInto(island, poll.State);
        Require(island.Pve.History.Count == 10, "Lost archive after reconnect and first poll");
        var beforePlayback = IslandSnapshotCodec.EncodeView(island);
        for (int i = 0; i < island.Pve.History.Count; i++)
        {
            var saved = island.Pve.History[i];
            var original = expected[i];
            Require(saved.Sequence == original.sequence && saved.PlayedAt == original.at &&
                    saved.Tactics == original.tactics && BattleBytes(saved.Outcome).SequenceEqual(original.outcome),
                "Battle order, tactics, rewards, portraits or events changed after later commands");
            var playback = DemoReplay.Playback(saved.Outcome, Rules);
            Require(playback != null && playback.Units[0].Position == original.slot, "Restored replay formation");
            playback.AdvanceTo(ReplayPresenter.EndTick(saved.Outcome));
            Require(playback.Finished, "Restored battle cannot play to completion");
        }
        Require(beforePlayback.SequenceEqual(IslandSnapshotCodec.EncodeView(island)),
            "Watching saved fights changed the island");
        Console.WriteLine("PASS last 10 battles, live retry, reward cap, archive after 48h, poll and replay");
        Console.WriteLine("PASS tutorial, farm, HQ, PvE, skills, eggs, family and two-day return");
    }


    // Test-specific authenticated protector, because Linux CI has no Windows
    // DPAPI. The Windows workflow separately exercises the real DPAPI adapter.
    sealed class PendingTestProtector : ICampaignPendingProtector
    {
        readonly byte[] _key = RandomNumberGenerator.GetBytes(32);
        public byte[] Protect(byte[] bytes, byte[] binding)
        {
            using var gcm = new AesGcm(_key, 16);
            var result = new byte[28 + bytes.Length];
            RandomNumberGenerator.Fill(result.AsSpan(0, 12));
            gcm.Encrypt(result.AsSpan(0, 12), bytes, result.AsSpan(28), result.AsSpan(12, 16), binding);
            return result;
        }
        public byte[] Open(byte[] bytes, byte[] binding)
        {
            using var gcm = new AesGcm(_key, 16);
            var plain = new byte[bytes.Length - 28];
            gcm.Decrypt(bytes.AsSpan(0, 12), bytes.AsSpan(28), bytes.AsSpan(12, 16), plain, binding);
            return plain;
        }
    }


    sealed class PendingCasRecord : ICampaignPendingRecord
    {
        byte[] _value;
        string _uid;
        public byte[] Read(string uid) => _uid == uid ? _value?.ToArray() : null;
        public bool TryCreate(string uid, byte[] data)
        {
            if (_value != null) return false;
            _uid = uid;
            _value = data.ToArray();
            return true;
        }
        public bool TryDelete(string uid, byte[] data)
        {
            if (_uid != uid || _value == null || !_value.SequenceEqual(data)) return false;
            _value = null;
            return true;
        }
    }

    // Synthetic network faults at the authoritative transaction boundary:
    // dropped command (before commit), dropped receipt (after commit), then
    // reopen the same profile and re-read before replay. No live account.
    static async Task MobilePendingFaults(string directory)
    {
        long now = 1800000000;
        string dragonId;
        using (var fixture = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            var current = Project(fixture);
            foreach (var step in TutorialPresenter.Steps)
            {
                var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, Rules);
                if (prompt.SecondsLeft > 0) { now += prompt.SecondsLeft; current = Project(fixture); }
                var q = Next(current, step.Endpoint, prompt.TargetId, step.Endpoint == LeaderCreatePresenter.Endpoint
                    ? "template=m&name=" + Leader : prompt.Payload);
                current = Project(fixture, q);
                CheckWrite(current, q);
            }
            dragonId = current.State.Dragons.Single().Id;
        }
        now += 1800; // let the real tutorial farm produce
        var record = new PendingCasRecord();
        var protector = new PendingTestProtector();
        CampaignPending Store() => new CampaignPending("alpha-p1:synthetic", protector, record);
        async Task<IslandReply> Interrupted(string endpoint, string target, string payload, bool committed)
        {
            IslandRequest original;
            IslandReply after = null;
            using (var host = new IslandSession(directory, () => now, expeditions: false, survival: false))
            {
                var read = Project(host);
                original = Next(read, endpoint, target, payload);
                Store().Save(original);
                if (committed) after = Project(host, original); // receipt lost on transport
            }
            // Delay represents a paused app / carrier transition using the authoritative clock.
            now += 2;
            using var resumed = new IslandSession(directory, () => now, expeditions: false, survival: false);
            var first = Project(resumed);
            Require(first.State.Account.Uid == original.Uid && first.Sequence == original.Sequence - (committed ? 0 : 1),
                "Mobile snapshot before replay");
            var recovered = await Store().Recover(first, async q =>
            {
                await Task.Delay(30); // deterministic high latency relative to immediate calls
                Require(q.Id == original.Id && q.Sequence == original.Sequence && q.Target == original.Target &&
                    q.Endpoint == original.Endpoint && q.Payload == original.Payload, "Mobile exact pending envelope");
                var reply = Project(resumed, q);
                CheckWrite(reply, original);
                Require(CampaignPending.Terminal(original, reply), "Mobile terminal receipt");
                if (after != null)
                    Require(reply.Receipt.Accepted == after.Receipt.Accepted &&
                        reply.Receipt.ErrorCode == after.Receipt.ErrorCode &&
                        (after.Receipt.Battle == null || BattleBytes(after.Receipt.Battle).SequenceEqual(BattleBytes(reply.Receipt.Battle))),
                        "Mobile lost receipt replay altered outcome");
                return reply;
            });
            Require(recovered.Error == null && recovered.Sequence == original.Sequence &&
                Store().Load(original.Uid) == null && !recovered.State.World.Enabled && !recovered.State.Core.Enabled,
                "Mobile recovery failed");
            var probe = Project(resumed);
            Require(probe.Sequence == original.Sequence && probe.State.Account.Uid == original.Uid, "Duplicate mobile mutation");
            return recovered;
        }
        await Interrupted(BuildingPresenter.CollectEndpoint, TutorialPresenter.FarmId, null, true);
        var upgraded = await Interrupted(BuildingPresenter.UpgradeEndpoint, "B_HQ", null, false);
        now = Math.Max(now, upgraded.State.Jobs.Single(j => j.Kind == JobKind.Upgrade && j.TargetId == "B_HQ").EndAt);
        // Same natural growth gate as the main journey regression.
        using (var host = new IslandSession(directory, () => now, expeditions: false, survival: false))
        {
            var current = Project(host);
            now = Math.Max(now, DemoGrowth.NextAt(current.State.Dragon(dragonId)));
            Project(host);
        }
        var fought = await Interrupted(PvePresenter.ResolveEndpoint, "PVE_001",
            PvePresenter.Payload("PVE_001", new[] { dragonId, null, null, null, null }, "nearest", Rules), true);
        Require(fought.State.Pve.History.Count == 1, "Mobile replay history duplicated or lost");
        Console.WriteLine("PASS mobile fault model: read before exact CAS-protected harvest/build/PvE replay, same UID/sequence after pause");
    }

    static async Task CampaignPendingRestart(string root)
    {
        var directory = Path.Combine(root, "island");
        var pending = Path.Combine(root, "pending");
        var protector = new PendingTestProtector();
        CampaignPending Store() => new CampaignPending(pending, "local:" + directory, protector);
        IslandRequest intro;
        using (var child = new ServerChild(directory))
        {
            intro = Next(child.Send(), "intro.complete_or_skip", payload: "mode=complete");
            Store().Save(intro);
            CheckWrite(child.Send(intro), intro);
            // Simulate the client disappearing after commit, before clearing.
        }
        using (var child = new ServerChild(directory))
        {
            var read = child.Send();
            Require(read.Sequence == intro.Sequence, "Committed sequence before client restart");
            var recovered = await Store().Recover(read, q =>
            {
                Require(q.Id == intro.Id && q.Payload == intro.Payload && q.Sequence == intro.Sequence,
                    "Recovered exact command");
                var reply = child.Send(q);
                CheckWrite(reply, intro);
                return Task.FromResult(reply);
            });
            Require(recovered.Error == null && recovered.Receipt == null && recovered.Sequence == intro.Sequence &&
                recovered.State.Account.TutorialFlags.Contains("intro_seen") && Store().Load(intro.Uid) == null,
                "Clear only after exact committed result");
            // A crash before first send must also recover the original intent.
            var create = Next(recovered, "leader.create", payload: "template=m&name=" + Leader);
            Store().Save(create);
        }
        using (var child = new ServerChild(directory))
        {
            var read = child.Send();
            var original = Store().Load(intro.Uid);
            Require(read.Sequence == intro.Sequence && original.Sequence == intro.Sequence + 1,
                "Pending unsent sequence");
            var recovered = await Store().Recover(read, q =>
            {
                Require(q.Id == original.Id && q.Sequence == original.Sequence && q.Payload == original.Payload,
                    "Recover original unsent request");
                var reply = child.Send(q);
                CheckWrite(reply, original);
                return Task.FromResult(reply);
            });
            Require(recovered.Error == null && recovered.Sequence == original.Sequence && recovered.State.Account.LeaderName == Leader &&
                Store().Load(intro.Uid) == null, "Terminal receipt consumed only once");
            Require(child.Send().Sequence == original.Sequence, "Read after restart did not mutate");
        }
        Console.WriteLine("PASS encrypted campaign journal: process restart before send and after commit, exact recovery");
    }

    static async Task PlayerConnection(string directory)
    {
        // Use the built apphost with the same runtime that is running this test.
        var runtime = RuntimeEnvironment.GetRuntimeDirectory();
        Environment.SetEnvironmentVariable("DOTNET_ROOT", Path.GetFullPath(Path.Combine(runtime, "..", "..", "..")));
        string executable = Path.Combine(AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "WingsToLight.IslandServer.exe" : "WingsToLight.IslandServer");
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

    static async Task RealtimePlayer(string realtime, string directory)
    {
        string executable = Path.Combine(AppContext.BaseDirectory,
            OperatingSystem.IsWindows() ? "WingsToLight.IslandServer.exe" : "WingsToLight.IslandServer");
        Require(Path.IsPathFullyQualified(realtime), "Use the absolute path of a staged gateway");
        var read = new IslandRequest();
        IslandRequest intro;
        string uid;
        using (var local = new IslandConnection(executable, directory))
        {
            var start = await local.Exchange(read);
            uid = start.State.Account.Uid;
            intro = Next(start, "intro.complete_or_skip", payload: "mode=skip");
            CheckWrite(await local.Exchange(intro), intro);
        }
        using (var game = IslandConnection.ForGame(executable, directory, realtime))
        {
            Require(game.Realtime, "Realtime test unexpectedly used the private pipe");
            var initial = await game.Exchange(read);
            Require(initial.State?.Account.Uid == uid && initial.Sequence == intro.Sequence,
                "Wrong island or no Colyseus session: " + initial.Error);
            CheckWrite(await game.Exchange(intro), intro);
            var create = Next(initial, LeaderCreatePresenter.Endpoint, payload: "template=m&name=" + Leader);
            CheckWrite(await game.Exchange(create), create);
            CheckWrite(await game.Exchange(create), create);
            var afterCreate = await game.Exchange(read);
            var egg = Next(afterCreate, "tutorial.find_egg");
            var found = await game.Exchange(egg);
            CheckWrite(found, egg);
            var prompt = TutorialPresenter.Current(found.State, found.Now, 15, Lang.Vi, Rules);
            var place = Next(found, prompt.Endpoint, prompt.TargetId, prompt.Payload);
            var started = await game.Exchange(place);
            CheckWrite(started, place);
            long due = started.Receipt.StartedJob.EndAt;
            Require(due > started.Now, "Expected a running incubation");
            IslandReply pushed = null;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < TimeSpan.FromSeconds(16))
            {
                if (game.TryReceivePush(out var message) && (message.Error != null || message.Now >= due))
                {
                    pushed = message;
                    break;
                }
                await Task.Delay(50);
            }
            Require(pushed?.Receipt == null && pushed?.State?.Account.LeaderName == Leader &&
                pushed.Sequence == place.Sequence && pushed.Now >= due && pushed.Now - due < 3 &&
                pushed.State.Jobs.Single().EndAt == due, "Missing on-time hatch push without polling");
            CheckWrite(await game.Exchange(place), place);
            var claim = TutorialPresenter.Current(pushed.State, pushed.Now, 15, Lang.Vi, Rules);
            var hatch = Next(pushed, claim.Endpoint, claim.TargetId, claim.Payload);
            CheckWrite(await game.Exchange(hatch), hatch);
            CheckWrite(await game.Exchange(hatch), hatch);
        }
        using var resumed = new IslandConnection(executable, directory);
        var last = await resumed.Exchange(read);
        Require(last.State?.Account.Uid == uid && last.State.Account.LeaderName == Leader &&
                last.State.StoredEggs == 0 && last.State.Dragons.Count == 1 &&
                last.State.Jobs.Count == 0 && last.Sequence == 5, "Local return lost progress");
        Console.WriteLine("PASS C# transport → Colyseus → C# worker, timed hatch push without polling, retries, one dragon after restart");
    }

    static void ServerClockAuthority(string directory)
    {
        long now = 1_800_000_000;
        using var session = new IslandSession(directory, () => now);
        var first = session.Handle(new IslandRequest());
        for (int i = 0; i < 1000; i++)
        {
            var poll = session.Handle(new IslandRequest());
            Require(poll.Now == first.Now && poll.Sequence == first.Sequence,
                "Repeated client polls cannot advance server time");
        }
        now += 300;
        var advanced = session.Handle(new IslandRequest());
        Require(advanced.Now == first.Now + 300, "Server clock must advance timers");
        now -= 1000;
        Require(session.Handle(new IslandRequest()).Now == advanced.Now,
            "Backward server clock cannot undo elapsed state");
        Console.WriteLine("PASS server clock authority through rapid client polls and backward clock");
    }

    // QA-only virtual calendar: no executable GM command or env switch in
    // either shipping server entry point. All data stays in a temp profile.
    static void VirtualCalendar(string directory)
    {
        long now = 1_800_000_000;
        IslandReply current;
        using (var session = new IslandSession(directory, () => now))
        {
            current = Project(session);
            foreach (var step in TutorialPresenter.Steps)
            {
                var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, Rules);
                Require(prompt.Def.Id == step.Id, "Unexpected virtual tutorial step");
                if (prompt.SecondsLeft > 0) { now += prompt.SecondsLeft; current = Project(session); }
                var request = step.Endpoint == LeaderCreatePresenter.Endpoint
                    ? Next(current, step.Endpoint, payload: "template=m&name=" + Leader)
                    : Next(current, step.Endpoint, prompt.TargetId, prompt.Payload);
                current = Project(session, request);
                CheckWrite(current, request);
            }
        }
        Require(current.State.Account.TutorialDone, "QA calendar needs a played island");
        var uid = current.State.Account.Uid;
        var dragon = current.State.Dragons.Single().Id;
        var seq = current.Sequence;
        var origin = now;
        var gold = current.State.Balance("gold");
        var lifetime = current.State.Quests.Lifetime.OrderBy(x=>x.Key).ToArray();
        foreach (int days in new[] {7,14,30})
        {
            now = origin + days * 86400L;
            byte[] saved;
            using (var session = new IslandSession(directory, () => now))
            {
                var next = Project(session);
                Require(next.Now == now && next.Sequence == seq && next.State.Account.Uid == uid &&
                    next.State.Dragon(dragon) != null && next.State.Account.TutorialDone,
                    "Calendar jump lost profile progress");
                Require(next.State.Quests.DayId == QuestProgress.Day(now) &&
                    next.State.Quests.WeekId == QuestProgress.Week(now) &&
                    next.State.Quests.Daily.Count == 0 && next.State.Quests.Weekly.Count == 0 &&
                    next.State.Quests.Lifetime.OrderBy(x=>x.Key).SequenceEqual(lifetime),
                    "Daily/weekly rollover changed lifetime progress");
                Require(next.State.Balance("gold") == gold, "Time jump issued unclaimed rewards");
                saved = IslandSnapshotCodec.EncodeView(next.State);
            }
            using (var reopened = new IslandSession(directory, () => now))
                Require(saved.SequenceEqual(IslandSnapshotCodec.EncodeView(Project(reopened).State)),
                    "Reopening at the same virtual date duplicated time settlement");
        }
        var forbidden = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            ArgumentList = { typeof(IslandSession).Assembly.Location, "--time-warp", directory },
            UseShellExecute = false, CreateNoWindow = true
        };
        using (var production = Process.Start(forbidden))
        {
            bool exited = production.WaitForExit(5000);
            if (!exited) production.Kill();
            Require(exited && production.ExitCode == 2, "Shipping server accepted a QA time command");
        }
        Console.WriteLine("PASS QA-only 7/14/30-day virtual calendar, weekly rollover, restart and no GM route");
    }

    static void MatchmakingAdmission()
    {
        Require(ColyseusIsland.AdmissionError(426, 0, null) == "CLIENT_UPDATE_REQUIRED", "force update");
        Require(ColyseusIsland.AdmissionError(500, 409, "Island in use") == "SESSION_IN_USE", "structured conflict");
        Require(ColyseusIsland.AdmissionError(409, 0, null) == null, "unstructured proxy conflict");
        Require(ColyseusIsland.AdmissionError(525, 525, "onAuth failed") == "AUTH_REQUIRED", "auth refusal");
        Require(ColyseusIsland.AdmissionError(525, 0, null) == null, "unstructured TLS proxy error");
        Require(ColyseusIsland.AdmissionError(503, 0, null) == "SERVER_BUSY", "maintenance or capacity");
        Require(ColyseusIsland.AdmissionError(500, 503, "Realm busy") == "SERVER_BUSY", "structured capacity");
        var retry = new CampaignReconnect();
        retry.Failed(100, 0, stagingP1: true);
        Require(!retry.CanRetry(101.99) && retry.CanRetry(102), "Staging 2s");
        retry.Failed(102, 1, stagingP1: true);
        Require(!retry.CanRetry(105.99) && retry.CanRetry(106), "Staging 4s");
        retry.Failed(106, .5, stagingP1: true);
        Require(!retry.CanRetry(113.99) && retry.CanRetry(114), "Staging 8s");
        var endpoints = WingsToLight.Core.Net.RealmInvitePolicy.StagingEndpoints("https://alpha.example.com/,https://alpha-v4.example.com/");
        var initial = endpoints.Ordered().First();
        endpoints.MarkFailed(initial);
        Require(endpoints.Ordered().First() != initial, "Staging fallback on next attempt");
        foreach (var invalid in new[] { "http://127.0.0.1:2567", "http://alpha.example.com", "https://alpha.example.com/?token=x",
            "https://user@alpha.example.com", "https://localhost", "https://alpha.example.com:8443" })
        {
            bool blocked = false;
            try { WingsToLight.Core.Net.RealmInvitePolicy.StagingEndpoints(invalid); } catch (ArgumentException) { blocked = true; }
            Require(blocked, "Unsafe staging origin");
        }
        Console.WriteLine("PASS staging origin restrictions, fallback and 2/4/8s retry schedule");
        Console.WriteLine("PASS matchmaking admission classification; no takeover or fallback on account refusals");
    }

    static async Task Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--realm-test") { await RealmJourney.Run(); return; }
        var root = Directory.CreateTempSubdirectory("Wings-");
        try
        {
            if (args.Length == 1 && args[0] == "--snapshot-test")
            {
                CheckSnapshotPublication(Path.Combine(root.FullName, "publication"));
                ProcessRestarts(Path.Combine(root.FullName, "Hồ sơ đảo"));
                return;
            }
            if (args.Length == 3 && args[0] == "--seed-late") { LateFuzzTests.Seed(args[1], int.Parse(args[2])); return; }
            if (args.Length == 1 && args[0] == "--fuzz") { FuzzTests.Run(); LateFuzzTests.Run(root.FullName); return; }
            MatchmakingAdmission();
            RoomWorkerTests.Run(root.FullName);
            FuzzTests.Run();
            LateFuzzTests.Run(Path.Combine(root.FullName, "Phá sau P1"));
            FeaturePauseTests.Run(root.FullName);
            ServerClockAuthority(Path.Combine(root.FullName, "clock"));
            VirtualCalendar(Path.Combine(root.FullName, "calendar"));
            OfflineCatchUpTests.Run(root.FullName);
            ExpeditionTests.Run(root.FullName);
            SurvivalTests.Run(root.FullName);
            ResearchTests.Run(root.FullName);
            ResearchTests.Queue(root.FullName);
            ResearchTests.Specialize(root.FullName);
            WorkforceTests.Run(root.FullName);
            BreedingDraws();
            ConfigHandoffTests.Run();
            await CampaignPendingRestart(Path.Combine(root.FullName, "pending-restart"));
            await MobilePendingFaults(Path.Combine(root.FullName, "mobile-faults"));
            await PlayerConnection(Path.Combine(root.FullName, "Trở về đảo"));
            await AlphaLaunchScope(Path.Combine(root.FullName, "alpha-child"));
            AlphaFirstThirtyMinutes(Path.Combine(root.FullName, "alpha-ftue"));
            AlphaFourStageReplay(Path.Combine(root.FullName, "alpha-pve"));
            string realtime = Environment.GetEnvironmentVariable("WINGS_TEST_REALTIME");
            if (!string.IsNullOrEmpty(realtime))
                await RealtimePlayer(realtime, Path.Combine(root.FullName, "Đảo thời gian thực"));
            CheckSnapshotPublication(Path.Combine(root.FullName, "publication"));
            ProcessRestarts(Path.Combine(root.FullName, "Hồ sơ đảo"));
            Environment.SetEnvironmentVariable("WINGS_BATTLE_CAPTURE", "1");
            PlayThrough(Path.Combine(root.FullName, "journey"));
        }
        finally { root.Delete(true); }
    }
}
