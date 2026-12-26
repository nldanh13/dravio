using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

internal static class OfflineCatchUpTests
{
    const string Farm = TutorialPresenter.FarmId;
    const string Build = "build_steps", BuildOrFight = "build_steps_or_pve_win";
    static readonly P1Rules Rules = P1Rules.Default;
    // UTC Monday, so this one boundary exercises both daily and weekly reset.
    static readonly long Midnight = new DateTimeOffset(2030, 1, 7, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Offline catch-up: " + message);
    }

    static long Count(Dictionary<string, long> counts, string key) =>
        counts.TryGetValue(key, out var count) ? count : 0;

    // Use the serialized player view, not shared references into a live server.
    static IslandReply Exchange(IslandSession session, IslandRequest request = null)
    {
        using var bytes = new MemoryStream();
        session.Handle(request ?? new IslandRequest()).Write(bytes);
        bytes.Position = 0;
        var reply = IslandReply.Read(bytes);
        Require(reply.Error == null && reply.State != null, reply.Error ?? "missing state");
        return reply;
    }

    internal static void Run(string root)
    {
        HatchAcrossRestart(Path.Combine(root, "hatch-retry"));
        foreach (long offset in new[] { -1L, 0L, 1L })
            Compare(Path.Combine(root, "offline-midnight-" + offset), Midnight + offset);
        Console.WriteLine("PASS offline 14h vs checkpoint reads: 00:00 UTC daily/weekly, farm output, storm, save and exact retry");
    }

    static void HatchAcrossRestart(string directory)
    {
        long now = Midnight;
        IslandRequest claim;
        string hatchling;
        int active;
        using (var initial = new IslandSession(directory, () => now))
        {
            var first = initial.Handle(new IslandRequest());
            var s = first.State;
            s.Account.TutorialDone = true;
            s.Account.LeaderName = "An";
            var fixture = FakeIsland.Create(now);
            active = s.ActiveCap;
            s.Dragons.AddRange(fixture.Dragons.Take(active));
            var egg = fixture.Eggs.First();
            s.Eggs.Add(egg);
            var start = new IslandRequest
            {
                Uid = s.Account.Uid, Sequence = first.Sequence + 1, Id = Guid.NewGuid().ToString("N"),
                Endpoint = HatchPresenter.StartEndpoint, Target = egg.Id,
                Payload = $"egg_id={egg.Id}&slot_id=1&preview_id=pv_{egg.Id}"
            };
            var started = Exchange(initial, start);
            Require(started.Receipt?.Accepted == true && started.State.Egg(egg.Id) == null &&
                started.State.IncubatingCount == 1, "one egg must reserve one place");
            var job = started.State.Jobs.Single(j => j.Kind == JobKind.Incubate);
            now = job.EndAt;
            claim = new IslandRequest
            {
                Uid = start.Uid, Sequence = start.Sequence + 1, Id = Guid.NewGuid().ToString("N"),
                Endpoint = HatchPresenter.ClaimEndpoint, Target = job.Id, Payload = "job_id=" + job.Id
            };
        }

        using (var ready = new IslandSession(directory, () => now))
        {
            Require(Exchange(ready).State.IncubatingCount == 1, "ready egg must survive a restart");
            var result = Exchange(ready, claim);
            Require(result.Receipt?.Accepted == true && result.Receipt.HatchPreserved, "active roster is full");
            hatchling = result.Receipt.NewDragon.Id;
        }
        // The client lost the reply after commit. The same ID must recover exactly that dragon.
        using var resumed = new IslandSession(directory, () => now);
        Exchange(resumed);
        var retry = Exchange(resumed, claim);
        Require(retry.Sequence == claim.Sequence && retry.Receipt?.RequestId == claim.Id &&
            retry.Receipt.NewDragon?.Id == hatchling && retry.Receipt.HatchPreserved, "hatch receipt changed");
        Require(retry.State.Dragons.Count == active && retry.State.Preserved.Single().Id == hatchling &&
            retry.State.IncubatingCount == 0 && retry.State.OwnedCount == active + 1, "duplicate hatch or stale reservation");
        Console.WriteLine("PASS hatch across restart, full active roster and exact claim retry");
    }

    static void Compare(string root, long endAt)
    {
        var setup = Path.Combine(root, "setup");
        var stepped = Path.Combine(root, "stepped");
        var offline = Path.Combine(root, "offline");
        long now = Midnight - 6 * 3600;
        long departure, expectedCarry, tenderAt, stormAt, stormEndsAt, initialLifetime, initialTends, initialMisses;
        string dragonId, uid;
        IslandReply before;
        using (var server = new IslandSession(setup, () => now, expeditions: false, survival: true))
        {
            var current = Exchange(server);
            void At(long at)
            {
                Require(at >= now, "setup clock went backwards");
                now = at; current = Exchange(server);
            }
            void Send(string endpoint, string target = null, string payload = null)
            {
                var request = new IslandRequest { Id = Guid.NewGuid().ToString("N"), Uid = current.State.Account.Uid,
                    Sequence = current.Sequence + 1, Endpoint = endpoint, Target = target, Payload = payload };
                current = Exchange(server, request);
                Require(current.Receipt?.Accepted == true && current.Sequence == request.Sequence,
                    $"{endpoint} failed: {current.Receipt?.ErrorCode}");
            }

            foreach (var step in TutorialPresenter.Steps)
            {
                var prompt = TutorialPresenter.Current(current.State, now, 15, Lang.Vi, Rules);
                Require(prompt.Def?.Id == step.Id, "unexpected tutorial step");
                if (prompt.SecondsLeft > 0) At(now + prompt.SecondsLeft);
                Send(step.Endpoint, prompt.TargetId,
                    step.Endpoint == LeaderCreatePresenter.Endpoint ? "template=m&name=Bao An" : prompt.Payload);
            }
            Send(BuildingPresenter.UpgradeEndpoint, "B_HQ");
            At(current.Receipt.StartedJob.EndAt);

            departure = endAt - BuildingPresenter.NextLevel(current.State.Building(Farm), Rules.Buildings).SecondsEachStep;
            At(departure);
            Send(TutorialPresenter.CollectEndpoint, Farm); // Avoid starting with a full buffer.
            var oldFarm = current.State.Building(Farm);
            expectedCarry = Math.Min(oldFarm.BufferCap * 1000,
                oldFarm.CarryMilli + oldFarm.RatePerHourMilli * (endAt - oldFarm.LastSettledAt) / 3600);
            Require(expectedCarry > 0 && expectedCarry < oldFarm.BufferCap * 1000, "fixture must accrue below the old cap");
            Send(BuildingPresenter.UpgradeEndpoint, Farm);
            Require(current.Receipt.StartedJob.EndAt == endAt, "fixture upgrade deadline");
            dragonId = current.State.Dragons.Single().Id;
            Send("core.tend", payload: "dragon_id=" + dragonId);
            before = current;
            uid = before.State.Account.Uid;
            initialLifetime = Count(before.State.Quests.Lifetime, Build);
            initialTends = before.State.Core.Tended;
            initialMisses = before.State.Core.Missed;
            (tenderAt, stormAt, stormEndsAt) =
                (before.State.Core.TendEndsAt, before.State.Core.StormAt, before.State.Core.EndsAt);
            Require(before.State.Quests.DayId != QuestProgress.Day(Midnight) &&
                before.State.Quests.WeekId != QuestProgress.Week(Midnight), "fixture must start in the old day and week");
        }

        // Both scenarios reopen the exact same committed test snapshot.
        foreach (string directory in new[] { stepped, offline })
        {
            Directory.CreateDirectory(directory);
            File.Copy(Path.Combine(setup, "island.sav"), Path.Combine(directory, "island.sav"));
        }

        var returnAt = departure + 14 * 3600;
        IslandReply frequent;
        using (var server = new IslandSession(stepped, () => now, expeditions: false, survival: true))
        {
            foreach (long at in new[] { departure, tenderAt, stormAt, endAt - 1, endAt, stormEndsAt,
                stormEndsAt + IslandCoreState.RecoverySeconds, Midnight, returnAt }.Distinct().OrderBy(t => t))
            {
                now = at;
                var check = Exchange(server);
                if (at == endAt - 1)
                    Require(check.State.Building(Farm).Level == 1, "upgrade settled before the deadline");
                if (at == endAt)
                    Require(check.State.Building(Farm).Level == 2 && check.State.Building(Farm).CarryMilli == expectedCarry,
                        "upgrade did not settle at the deadline using the old production rate");
            }
            frequent = Exchange(server);
        }

        IslandReply slept;
        using (var server = new IslandSession(offline, () => returnAt, expeditions: false, survival: true))
        {
            slept = Exchange(server);
            Require(slept.LastVisitAt == departure && slept.FinishedWhileAway == 2 && slept.GrownWhileAway == 1,
                "offline report should count farm, tending and the dragon's growth once");
        }

        Verify(frequent);
        Verify(slept);
        var onlineFarm = frequent.State.Building(Farm);
        var offlineFarm = slept.State.Building(Farm);
        Require((onlineFarm.CarryMilli, onlineFarm.RatePerHourMilli, onlineFarm.BufferCap, onlineFarm.LastSettledAt) ==
            (offlineFarm.CarryMilli, offlineFarm.RatePerHourMilli, offlineFarm.BufferCap, offlineFarm.LastSettledAt),
            "production split depends on opening the island");
        Require(DragonMeters(frequent.State) == DragonMeters(slept.State), "dragon recovery depends on opening the island");

        // Reopen again at the same time, then collect and retry the exact command.
        using (var reopened = new IslandSession(offline, () => returnAt, expeditions: false, survival: true))
        {
            var stable = Exchange(reopened);
            Require(stable.FinishedWhileAway == 0 && stable.GrownWhileAway == 0 &&
                IslandSnapshotCodec.EncodeView(stable.State).SequenceEqual(IslandSnapshotCodec.EncodeView(slept.State)),
                "reopen duplicated elapsed work or changed saved state");
            long expected = BuildingPresenter.BufferNow(offlineFarm, returnAt);
            var collect = new IslandRequest { Id = Guid.NewGuid().ToString("N"), Uid = uid,
                Sequence = stable.Sequence + 1, Endpoint = TutorialPresenter.CollectEndpoint, Target = Farm };
            var collected = Exchange(reopened, collect);
            Require(expected > 0 && collected.Receipt?.Accepted == true &&
                collected.State.Balance("food") == stable.State.Balance("food") + expected, "wrong collected output");
            var retry = Exchange(reopened, collect);
            Require(retry.Receipt?.Accepted == true && retry.Sequence == collected.Sequence &&
                retry.State.Balance("food") == collected.State.Balance("food") &&
                BuildingPresenter.BufferNow(retry.State.Building(Farm), returnAt) == 0, "retry paid twice");
        }

        void Verify(IslandReply reply)
        {
            var s = reply.State;
            var q = s.Quests;
            long inNewPeriod = endAt >= Midnight ? 1 : 0;
            Require(reply.Now == returnAt && reply.Sequence == before.Sequence && s.Account.Uid == uid,
                "elapsed time changed profile or command sequence");
            Require(q.DayId == QuestProgress.Day(returnAt) && q.WeekId == QuestProgress.Week(returnAt) &&
                Count(q.Lifetime, Build) == initialLifetime + 1 &&
                Count(q.Daily, Build) == inNewPeriod && Count(q.Weekly, BuildOrFight) == inNewPeriod,
                "completion was attributed to the wrong UTC period");
            Require(s.Building(Farm).Level == 2 && s.BuildJobOn(Farm) == null &&
                s.Building(Farm).LastSettledAt == endAt && s.Building(Farm).CarryMilli == expectedCarry,
                "farm output was not split at its upgrade deadline");
            Require(s.Core.Tended == initialTends + 1 && s.Core.Missed == initialMisses + 1 &&
                s.Core.Phase(s, returnAt) == CorePhase.Calm && s.Core.TenderId == null &&
                s.Dragon(dragonId)?.Task == null, "storm did not settle once or kept its worker reserved");
            Require(s.Dragons.Count == before.State.Dragons.Count && s.Dragon(dragonId).Health >= 30 &&
                s.Balances.OrderBy(x => x.Key).SequenceEqual(before.State.Balances.OrderBy(x => x.Key)),
                "offline settlement granted or removed assets");
        }

        (AgeStage, int, int, int) DragonMeters(IslandState state)
        {
            var d = state.Dragon(dragonId);
            return (d.Age, d.Satiety, d.Energy, d.Health);
        }
    }
}
