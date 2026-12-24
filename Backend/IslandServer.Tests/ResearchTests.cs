using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;

namespace Dravio.IslandServer.Tests;

// D12 through the same session, clock and save the player uses.
internal static class ResearchTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Research: " + message);
    }

    static IslandState View(IslandReply reply)
    {
        using var data = new MemoryStream();
        reply.Write(data);
        data.Position = 0;
        return IslandReply.Read(data).State;
    }

    internal static void Run(string root)
    {
        Catalog();
        long now = 1800000000;
        string directory = Path.Combine(root, "Học viện");
        IslandSession session = null;
        IslandReply reply = null;
        void Reopen(bool enabled = true)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: false, survival: false, research: enabled);
            reply = session.Handle(new IslandRequest());
        }
        void At(long time) { now = time; reply = session.Handle(new IslandRequest()); }
        IslandRequest Send(string endpoint, string payload, string error = null, string target = null)
        {
            var q = new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Payload = payload, Target = target
            };
            reply = session.Handle(q);
            Require(reply.Receipt?.ErrorCode == error && reply.Receipt.Accepted == (error == null),
                $"{endpoint} {payload}: expected {error ?? "success"}, got {reply.Receipt?.ErrorCode}");
            return q;
        }
        string Node(string id, int level, int slot = 0) => $"slot={slot}&tech={id}&level={level}";
        BuildingState Farm() => reply.State.Buildings.First(b => b.TypeId == "BLD_004");

        try
        {
            Reopen();
            Require(View(reply).Research.Enabled && IslandSnapshotCodec.Encode(reply.State)[4] == 2,
                "the flag reaches the player and an island without research keeps its save version");
            Send(ResearchState.StartEndpoint, Node("TEC_001", 1), "FEATURE_LOCKED"); // tutorial first
            Grow(reply.State);
            string build = $"type={ResearchCatalog.AcademyType}&{FreeCell(reply.State)}&rot=0";
            Send(ResearchState.StartEndpoint, Node("TEC_001", 1), "REQ_MISSING"); // no academy yet
            Reopen(false);
            Grow(reply.State);
            Send(CatalogPresenter.BuildEndpoint, build, "FEATURE_LOCKED");
            Send(ResearchState.StartEndpoint, Node("TEC_001", 1), "FEATURE_LOCKED");
            Reopen();
            Send(CatalogPresenter.BuildEndpoint, build);
            At(reply.Receipt.StartedJob.EndAt);
            Require(reply.State.Buildings.Single(b => b.TypeId == ResearchCatalog.AcademyType).Level == 1, "academy built");

            // First node: free, instant, and the farm keeps what it made at the old rate.
            long rate = Farm().RatePerHourMilli, cap = Farm().BufferCap, food = BuildingPresenter.BufferNow(Farm(), now);
            Send(ResearchState.StartEndpoint, Node("TEC_001", 1));
            Require(reply.State.Research.LevelOf("TEC_001") == 1 && Farm().RatePerHourMilli == rate * 105 / 100 &&
                BuildingPresenter.BufferNow(Farm(), now) == food, "first node applies at once and only from now on");

            Send(ResearchState.StartEndpoint, Node("TEC_001", 1), "LEVEL_INVALID");
            Send(ResearchState.StartEndpoint, Node("TEC_001", 3), "LEVEL_INVALID");
            Send(ResearchState.StartEndpoint, Node("TEC_013", 1), "HQ_LOCKED");
            Send(ResearchState.StartEndpoint, Node("TEC_012", 1), "FEATURE_LOCKED"); // cargo, while expeditions are off
            Send(ResearchState.StartEndpoint, Node("TEC_011", 1), "FEATURE_LOCKED"); // no effect in the game yet
            Send(ResearchState.StartEndpoint, Node("TEC_999", 1), "TARGET_INVALID");
            Send(ResearchState.StartEndpoint, Node("TEC_002", 1, 1), "TARGET_INVALID"); // second slot is a node, never for sale
            Send(ResearchState.QueueEndpoint, Node("TEC_002", 1), "NOT_READY");
            Send(ResearchState.CancelEndpoint, "slot=0", "NOT_READY");

            // Cost is taken once, at the start, also when the request is repeated.
            var level = ResearchCatalog.P2.Get("TEC_002").Levels[0];
            long before = reply.State.Balance(level.cost[0].res);
            var start = Send(ResearchState.StartEndpoint, Node("TEC_002", 1));
            reply = session.Handle(start);
            Require(reply.Receipt.Accepted && reply.State.Balance(level.cost[0].res) == before - level.cost[0].amount, "charged once");
            Send(ResearchState.StartEndpoint, Node("TEC_003", 1), "SLOT_BUSY");
            before = reply.State.Balance("wood");
            Send(ResearchState.QueueEndpoint, Node("TEC_002", 2)); // follows the level in progress
            Send(ResearchState.QueueEndpoint, Node("TEC_003", 1), "QUEUE_FULL");
            Require(reply.State.Balance("wood") == before, "a reservation takes nothing");

            // Cancel: half back, and the reservation that needed this level is released.
            var paid = level.cost[0];
            before = reply.State.Balance(paid.res);
            Send(ResearchState.CancelEndpoint, "slot=0");
            Require(reply.State.Balance(paid.res) == before + paid.amount / 2 &&
                reply.State.Research.Slots[0].TechId == null && reply.State.Research.Slots[0].QueuedId == null, "cancel");

            // Offline: the level ends, the reserved one starts at that very second, both end while away.
            Send(ResearchState.StartEndpoint, Node("TEC_002", 1));
            Send(ResearchState.QueueEndpoint, Node("TEC_004", 1));
            long first = reply.State.Research.Slots[0].EndAt;
            Require(View(reply).Research.Slots[0].QueuedId == "TEC_004", "slot reaches the player");
            Require(first - now == ResearchState.Seconds(ResearchCatalog.P2.Get("TEC_002"), 1, 1, 3), "duration");
            long second = first + ResearchState.Seconds(ResearchCatalog.P2.Get("TEC_004"), 1, 1, 3);
            session.Dispose();
            session = null;
            now = second + 7200;
            Reopen();
            Require(reply.State.Research.LevelOf("TEC_002") == 1 && reply.State.Research.LevelOf("TEC_004") == 1 &&
                reply.FinishedWhileAway == 2, "offline chain");
            var row = BuildingCatalog.P1.Get("BLD_004").Level(Farm().Level);
            Require(Farm().BufferCap == row.Capacity + (long)row.RatePerHour, "buffer grows by one hour");

            // A reserved node without resources waits, then starts once it can be paid for.
            Send(ResearchState.StartEndpoint, Node("TEC_003", 1));
            Send(ResearchState.QueueEndpoint, Node("TEC_008", 1));
            var combat = ResearchCatalog.P2.Get("TEC_008").Levels[0].cost[0];
            long kept = reply.State.Balance(combat.res);
            reply.State.Balances[combat.res] = 0;
            At(reply.State.Research.Slots[0].EndAt);
            Require(reply.State.Research.Slots[0].TechId == null && reply.State.Research.Slots[0].QueuedId == "TEC_008", "waits");
            reply.State.Balances[combat.res] = kept;
            At(now + 5);
            Require(reply.State.Research.Slots[0].TechId == "TEC_008" && reply.State.Research.Slots[0].StartAt == now, "resumes");

            // Faster building, stronger dragons.
            Send(BuildingPresenter.UpgradeEndpoint, null, target: Farm().Id);
            long plain = BuildingCatalog.P1.Get("BLD_004").Level(Farm().Level + 1).SecondsEachStep;
            Require(reply.Receipt.StartedJob.EndAt - now == (plain * 100 + 104) / 105, "build speed");
            var dragon = reply.State.Dragons[0];
            var battle = new DemoBattle(new BattleOutcome(), P1Rules.Default, 0u);
            var weak = battle.FormationStats(reply.State, dragon);
            At(Math.Max(reply.State.Research.Slots[0].EndAt, reply.Receipt.StartedJob.EndAt));
            var strong = battle.FormationStats(reply.State, dragon);
            Require(strong.atk == weak.atk + weak.atk * 5 / 100 && strong.hp == weak.hp && strong.def == weak.def, "attack");
            Require(Farm().RatePerHourMilli == (long)Math.Round(BuildingCatalog.P1.Get("BLD_004").Level(Farm().Level).RatePerHour * 1000) * 105 / 100,
                "a level-up keeps the bonus");

            // Nests: one more per node, and eggs started from now on hatch faster.
            Require(reply.State.HatchSlots == 1, "one nest to begin with");
            reply.State.Research.Levels["TEC_005"] = 3;
            reply.State.Research.Levels["TEC_016"] = 1;
            reply.State.Research.Levels["TEC_028"] = 2;
            At(now + 1);
            Require(reply.State.HatchSlots == 2 && View(reply).HatchSlots == 2, "second nest");
            reply.State.Eggs.Clear();
            reply.State.Jobs.RemoveAll(j => j.Kind == JobKind.Incubate);
            foreach (string id in new[] { "one", "two" })
                reply.State.Eggs.Add(new EggState { Id = id, SpeciesId = "DRG_001", Rarity = "common", ReceivedAt = now });
            long hatch = HatchPresenter.HatchSeconds(reply.State.Eggs[0], P1Rules.Default);
            foreach (string id in new[] { "one", "two" })
            {
                Send(HatchPresenter.StartEndpoint, $"egg_id={id}&slot_id=1&preview_id=pv_{id}");
                Require(reply.Receipt.StartedJob.EndAt - now == (hatch * 100 + 109) / 110, "hatch speed");
            }
            Require(reply.State.FreeNests == 0, "both nests busy");

            // Resistance: the same fight, seed and team lasts longer on our side.
            int Damage()
            {
                var fight = new BattleOutcome { StageId = "PVE_005" };
                fight.Team.Add(dragon.Id);
                Require(new DemoBattle(fight, P1Rules.Default, 7u).Run(reply.State, P1Rules.Default.Pve.Get("PVE_005"),
                    new[] { dragon.Id, null, null, null, null }, PvePresenter.Tactics[0]), "battle runs");
                return fight.Log.Where(e => e.Target == dragon.Id && !e.Heal).Take(5).Sum(e => (int)e.Amount);
            }
            int bare = Damage();
            reply.State.Research.Levels["TEC_018"] = 3;
            Require(Damage() < bare, "element resistance");

            // Switching the feature off stops new research, never takes earned effects away.
            long earned = Farm().RatePerHourMilli;
            Reopen(false);
            Require(Farm().RatePerHourMilli == earned && reply.State.Research.LevelOf("TEC_008") == 1, "rollback keeps progress");
            Send(ResearchState.StartEndpoint, Node("TEC_009", 1), "FEATURE_LOCKED");
            byte[] save = IslandSnapshotCodec.Encode(reply.State);
            Require(save[4] == 5 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v5");
        }
        finally { session?.Dispose(); }
        Console.WriteLine("PASS research");
    }

    internal static void Queue(string root)
    {
        long now = 1800000000;
        string directory = Path.Combine(root, "Hàng chờ");
        IslandSession session = null;
        IslandReply reply = null;
        void Reopen(bool enabled = true)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: false, survival: false, research: enabled);
            reply = session.Handle(new IslandRequest());
        }
        void Send(string endpoint, string target, string payload = null, string error = null)
        {
            reply = session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Target = target, Payload = payload
            });
            Require(reply.Receipt.ErrorCode == error, $"{endpoint} {target} {payload}: expected {error ?? "success"}, got {reply.Receipt.ErrorCode}; {reply.State.Builds.Orders.Count} waiting of {BuildQueue.Capacity(reply.State)}, {reply.State.BuildJobCount} running");
        }
        long Total() => reply.State.Balances.Values.Sum();

        try
        {
            Reopen();
            Grow(reply.State);
            var s = reply.State;
            s.Account.BuildersOwned = 1;
            s.Account.HqLevel = 10;
            s.Buildings.Single(b => b.TypeId == BuildingCatalog.Hq).Level = 10;
            var farm = s.Buildings.First(b => b.TypeId == "BLD_004");
            var mine = s.Buildings.First(b => b.Id != farm.Id && b.TypeId != BuildingCatalog.Hq &&
                BuildingCatalog.P1.Get(b.TypeId).Produces != null && b.Level >= 1);
            string F = farm.Id, M = mine.Id;
            int mineLevel = mine.Level;
            Send(BuildQueue.QueueEndpoint, "nowhere", error: "NOT_OWNED");
            Send(BuildQueue.QueueEndpoint, F); // builder free: starts at once
            Require(s.BuildJobOn(F) != null && s.Builds.Orders.Count == 0, "starts at once");
            long firstEnd = s.BuildJobOn(F).EndAt;
            long before = Total();
            Send(BuildQueue.QueueEndpoint, F);
            Send(BuildQueue.QueueEndpoint, M);
            long held = s.Builds.Orders.Sum(o => o.Cost.Sum(c => c.amount));
            Require(held > 0 && Total() == before - held, "reserved in full");
            Require(s.Builds.Orders[0].Level == 3 && View(reply).Builds.Orders.Count == 2, "levels follow each other");
            Send(BuildQueue.QueueEndpoint, F, error: "QUEUE_FULL");
            Send(BuildingPresenter.UpgradeEndpoint, M, error: "BUSY");
            Send(BuildQueue.UnqueueEndpoint, F, "index=1", "TARGET_INVALID"); // that place holds the mine
            Send(BuildQueue.RaiseEndpoint, F, "index=0", "TARGET_INVALID");
            Send(BuildQueue.RaiseEndpoint, M, "index=1");
            Require(s.Builds.Orders[0].BuildingId == M, "raised");
            Send(BuildQueue.UnqueueEndpoint, M, "index=0");
            Send(BuildQueue.UnqueueEndpoint, F, "index=0");
            Require(Total() == before && s.Builds.Orders.Count == 0, "full refund before the start");

            // Three nodes, never more than five places; a skipped level is impossible.
            foreach (string id in new[] { "TEC_015", "TEC_051", "TEC_052" }) s.Research.Levels[id] = 1;
            for (int i = 0; i < 5; i++) Send(BuildQueue.QueueEndpoint, i % 2 == 0 ? F : M);
            Send(BuildQueue.QueueEndpoint, M, error: "QUEUE_FULL");
            Require(s.Builds.Orders.Where(o => o.BuildingId == F).Select(o => o.Level).SequenceEqual(new[] { 3, 4, 5 }), "one level each");
            byte[] save = IslandSnapshotCodec.Encode(s);
            Require(save[4] == 6 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v6");

            // Away for days, feature switched off meanwhile: paid work still runs, one after another without a gap.
            long expected = firstEnd;
            foreach (var o in s.Builds.Orders)
                expected += BuildingCatalog.P1.Get(s.Building(o.BuildingId).TypeId).Level(o.Level).SecondsEachStep;
            now = expected - 1;
            Reopen(false);
            Require(reply.State.Builds.Orders.Count == 0 && reply.State.BuildJobCount == 1 &&
                reply.State.Jobs.Single(j => j.Kind == JobKind.Upgrade).EndAt == expected, "no gap while away");
            now = expected;
            reply = session.Handle(new IslandRequest());
            Require(reply.State.Building(F).Level == 5 && reply.State.Building(M).Level == mineLevel + 2, "all levels done");
            Send(BuildQueue.QueueEndpoint, F, error: "FEATURE_LOCKED");

            // Cancelling the running step returns the next ones that needed it.
            Reopen();
            before = Total();
            Send(BuildQueue.QueueEndpoint, F);
            Send(BuildQueue.QueueEndpoint, F);
            var job = reply.State.BuildJobOn(F);
            long half = job.Cost.Sum(c => c.amount / 2), full = job.Cost.Sum(c => c.amount);
            Send(BuildingPresenter.CancelEndpoint, null, $"job_id={job.Id}&preview_id=1");
            reply = session.Handle(new IslandRequest());
            Require(reply.State.Builds.Orders.Count == 0 && reply.State.BuildJobCount == 0 && Total() == before - full + half,
                "a step that cannot follow is paid back");
        }
        finally { session?.Dispose(); }
        Console.WriteLine("PASS build queue");
    }

    static void Catalog()
    {
        var all = ResearchCatalog.P2.All;
        Require(all.Count == 52 && all.All(t => t.Levels.Length is 1 or 3), "52 nodes");
        var playable = all.Where(t => t.Playable).Select(t => t.Id).ToHashSet();
        Require(playable.SetEquals(new[] { "TEC_001", "TEC_002", "TEC_003", "TEC_004", "TEC_008", "TEC_009", "TEC_013", "TEC_022", "TEC_050",
            "TEC_005", "TEC_007", "TEC_012", "TEC_016", "TEC_018", "TEC_028", "TEC_037",
            "TEC_015", "TEC_023", "TEC_051", "TEC_052" }),
            "nodes that change the game: " + string.Join(", ", playable));
        Require(!BuildingCatalog.P1.All.Any(d => d.TypeId == ResearchCatalog.AcademyType), "P1 building list is unchanged");
        // D12-Detail §3.2 example: 76.8 minutes, academy 9, older era = 66% off.
        var wood = ResearchCatalog.P2.Get("TEC_013");
        Require(ResearchState.TimeCut(wood, 9, 10) == 66 && ResearchState.TimeCut(wood, 25, 10) == 70 &&
            ResearchState.Seconds(wood, 3, 9, 10) == 27 * 60, "time cuts");
    }

    // The tutorial is covered elsewhere: jump to the state a player has at main hall 3.
    static void Grow(IslandState island)
    {
        if (!island.Account.TutorialDone)
        {
            var grown = FakeIsland.Create(1799990000);
            island.Buildings.Clear();
            island.Buildings.AddRange(grown.Buildings);
            island.Dragons.Clear();
            island.Dragons.AddRange(grown.Dragons);
            island.Jobs.Clear();
            island.Account.TutorialDone = true;
            island.Account.BuildersOwned = 3;
        }
        var hq = island.Buildings.Single(b => b.TypeId == BuildingCatalog.Hq);
        hq.Level = 3;
        var farm = island.Buildings.First(b => b.TypeId == "BLD_004");
        var one = BuildingCatalog.P1.Get("BLD_004").Level(1);
        farm.Level = 1;
        farm.Step = 0;
        farm.RatePerHourMilli = (long)one.RatePerHour * 1000;
        farm.BufferCap = one.Capacity;
        island.Account.HqLevel = 3;
        foreach (string res in new[] { "gold", "food", "wood", "stone", "crystal" }) island.Balances[res] = 50000;
    }

    static string FreeCell(IslandState island)
    {
        for (int y = CatalogPresenter.UnlockedMin; y < CatalogPresenter.UnlockedMax - 3; y++)
        for (int x = CatalogPresenter.UnlockedMin; x < CatalogPresenter.UnlockedMax - 3; x++)
            if (CatalogPresenter.PlaceBlock(island, BuildingCatalog.P1, 3, x, y, Core.Text.Lang.Vi) == null) return $"x={x}&y={y}";
        throw new InvalidOperationException("No free cell");
    }
}
