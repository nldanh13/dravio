using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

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
        Weekend(Path.Combine(root, "Cuối tuần nghiên cứu"));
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
            Send(ResearchState.StartEndpoint, Node("TEC_019", 1), "FEATURE_LOCKED"); // no effect in the game yet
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

            // D12.40: speedups shorten the running level, charge only what is needed, and never touch another node.
            string Speed(string item, int quantity, string target) => $"item_id={item}&quantity={quantity}&target_id={target}&preview_id=local";
            reply.State.Inventory["ITM_002"] = 3;
            reply.State.Inventory["ITM_005"] = 9;
            Send("UI_bag_use", Speed("ITM_002", 1, "research.TEC_002"), "TARGET_INVALID", "ITM_002");
            Send(ResearchState.StartEndpoint, Node("TEC_002", 1));
            long due = reply.State.Research.Slots[0].EndAt += 7200; // the first levels are too short to shorten
            Send("UI_bag_use", Speed("ITM_002", 1, "research.TEC_003"), "TARGET_INVALID", "ITM_002");
            var hurry = Send("UI_bag_use", Speed("ITM_002", 1, "research.TEC_002"), null, "ITM_002");
            reply = session.Handle(hurry);
            Require(reply.State.Research.Slots[0].EndAt == due - 60 && reply.State.Inventory["ITM_002"] == 2, "one minute, charged once");
            Reopen();
            Require(reply.State.Research.Slots[0].EndAt == due - 60, "the shorter time is saved");
            long hours = (due - 60 - now + 3599) / 3600;
            Send("UI_bag_use", Speed("ITM_005", 9, "research.TEC_002"), null, "ITM_005");
            Require(reply.State.Inventory.GetValueOrDefault("ITM_005") == 9 - hours, "never more items than needed");
            At(now + 1);
            Require(reply.State.Research.LevelOf("TEC_002") == 1 && reply.State.Research.Slots[0].TechId == null, "the level ends");
            Reopen(false);
            Send("UI_bag_use", Speed("ITM_002", 1, "research.TEC_002"), "TARGET_INVALID", "ITM_002");
            Reopen();
            reply.State.Research.Levels.Remove("TEC_002"); // the rest of the test starts from here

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
            // The profile shows the numbers the battle uses; babies do not fight.
            var age = dragon.Age;
            dragon.Age = AgeStage.Baby;
            At(now + 1);
            Require(dragon.Stats == null, "a baby has no battle numbers");
            dragon.Age = AgeStage.Adult;
            At(now + 1);
            var grown = battle.FormationStats(reply.State, dragon);
            Require((dragon.Stats.Hp, dragon.Stats.Atk, dragon.Stats.Def) == (grown.hp, grown.atk, grown.def) &&
                dragon.Stats.Spd == 30 && dragon.Stats.Crit == 5, "the profile matches the battle");
            Require(dragon.Stats.AtkBody + dragon.Stats.AtkGear <= dragon.Stats.Atk && dragon.Stats.AtkBody > 0 && dragon.Stats.HpBody + dragon.Stats.HpGear <= dragon.Stats.Hp, "the parts add up");
            var shown = IslandSnapshotCodec.DecodeView(IslandSnapshotCodec.EncodeView(reply.State)).Dragon(dragon.Id).Stats;
            Require(shown.AtkBody == dragon.Stats.AtkBody && shown.DefGear == dragon.Stats.DefGear && IslandSnapshotCodec.Encode(reply.State)[4] < 34, "sent, never saved");
            dragon.Age = age;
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

            // A formation trial counts wins and changes nothing else.
            string Lineup(string ids) => $"stage_id=PVE_001&lineup={ids}&tactics={PvePresenter.Tactics[0]}&config_version={P1Rules.Default.DataVersion}";
            Send(PvePresenter.TrialEndpoint, Lineup(dragon.Id + ",,,,"), "FEATURE_LOCKED");
            reply.State.Research.Levels["TEC_010"] = 1;
            var (xp, level1, wins, dragonGold) = (dragon.Exp, dragon.Level, reply.State.Pve.FirstWins.Count, reply.State.Balance("gold"));
            int left = reply.State.Pve.RepeatLeft(now);
            var trial = Send(PvePresenter.TrialEndpoint, Lineup(dragon.Id + ",,,,"));
            int won = reply.Receipt.TrialWins;
            Require(reply.Receipt.TrialRuns == 20 && won is >= 0 and <= 20 && reply.Receipt.Battle == null, "twenty fights");
            reply = session.Handle(trial);
            Require(reply.Receipt.TrialWins == won, "asking again gives the same answer");
            var seen = IslandSnapshotCodec.DecodeViewReceipt(IslandSnapshotCodec.EncodeViewReceipt(reply.Receipt));
            Require(seen.TrialRuns == 20 && seen.TrialWins == won, "receipt v2");
            dragon = reply.State.Dragon(dragon.Id);
            Require((dragon.Exp, dragon.Level, reply.State.Pve.FirstWins.Count, reply.State.Balance("gold"), reply.State.Pve.RepeatLeft(now)) ==
                (xp, level1, wins, dragonGold, left), "nothing is won or spent");
            Send(PvePresenter.TrialEndpoint, Lineup(",,,,"), "LINEUP_INVALID");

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
        void Reopen(bool enabled = true, bool survival = false)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: false, survival: survival, research: enabled);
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

            // Moving is free, keeps a running upgrade and never lands on another building.
            Send(BuildQueue.QueueEndpoint, F);
            before = Total();
            var (jobEnd, oldX, oldY) = (s.BuildJobOn(F).EndAt, farm.X, farm.Y);
            string free = FreeCell(s).Replace("&rot=0", "");
            Send(IslandLayout.MoveEndpoint, F, free);
            Require($"x={farm.X}&y={farm.Y}" == free && s.BuildJobOn(F).EndAt == jobEnd && Total() == before, "moved");
            Send(IslandLayout.MoveEndpoint, F, $"x={mine.X}&y={mine.Y}", "CELL_OCCUPIED");
            Send(IslandLayout.MoveEndpoint, F, "x=0&y=0", "CELL_OCCUPIED");
            Send(IslandLayout.MoveEndpoint, F, "x=-1&y=0", "TARGET_INVALID");
            Send(IslandLayout.MoveEndpoint, "nowhere", free, "NOT_OWNED");
            Send(IslandLayout.MoveEndpoint, F, $"x={farm.X + 1}&y={farm.Y}"); // may overlap where it stands now
            Send(IslandLayout.MoveEndpoint, F, $"x={oldX}&y={oldY}");
            foreach (var o in s.Builds.Orders.ToArray()) Send(BuildQueue.UnqueueEndpoint, o.BuildingId, "index=0");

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

            // A new building holds its ground while it waits, comes back in full, and is built once a builder is free.
            s = reply.State;
            Send(BuildQueue.QueueEndpoint, F);
            before = Total();
            int standing = s.Buildings.Count;
            string Buildable(IslandState on) => BuildingCatalog.P1.All.First(d => !d.Prebuilt && d.TypeId != ResearchCatalog.AcademyType && d.UnlockHq <= 10 &&
                d.Footprint <= 3 && CatalogPresenter.Count(on, d.TypeId) < BuildingCatalog.MaxAt(d, 10) && CatalogPresenter.NextCost(on, d).Count > 0).TypeId;
            string kind = Buildable(s);
            string site = $"type={kind}&{FreeCell(s)}";
            Send(BuildQueue.QueueEndpoint, null, $"type={kind}&x={farm.X}&y={farm.Y}", "CELL_OCCUPIED");
            Send(BuildQueue.QueueEndpoint, null, $"type={BuildingCatalog.Hq}&{FreeCell(s)}", "FEATURE_LOCKED");
            Send(BuildQueue.QueueEndpoint, null, site);
            string fresh = s.Builds.Orders.Single().BuildingId;
            Require(s.Building(fresh).Level == 0 && s.BuildJobOn(fresh) == null && Total() < before, "waits on its ground");
            Send(IslandLayout.MoveEndpoint, F, $"x={s.Building(fresh).X}&y={s.Building(fresh).Y}", "CELL_OCCUPIED");
            Send(BuildingPresenter.UpgradeEndpoint, fresh, error: "BUSY");
            Send(BuildQueue.QueueEndpoint, fresh);
            Send(BuildQueue.UnqueueEndpoint, fresh, "index=0");
            Require(s.Building(fresh) == null && s.Buildings.Count == standing && s.Builds.Orders.Count == 0 && Total() == before, "taken out in full");
            Send(BuildQueue.QueueEndpoint, null, site);
            fresh = s.Builds.Orders.Single().BuildingId;
            now = s.BuildJobOn(F).EndAt;
            Reopen(false);
            Require(reply.State.BuildJobOn(fresh)?.Kind == JobKind.Build, "a free builder starts it");
            now = reply.State.BuildJobOn(fresh).EndAt;
            reply = session.Handle(new IslandRequest());
            Require(reply.State.Building(fresh).Level == 1, "built");

            // Cancelling a new building also gives back the steps that waited for it. This used to break the save.
            Reopen();
            before = Total();
            Send(BuildQueue.QueueEndpoint, null, $"type={Buildable(reply.State)}&{FreeCell(reply.State)}");
            job = reply.State.Jobs.Single(j => j.Kind == JobKind.Build);
            full = job.Cost.Sum(c => c.amount);
            half = job.Cost.Sum(c => c.amount / 2);
            Send(BuildQueue.QueueEndpoint, job.TargetId);
            Require(reply.State.Builds.Orders.Count == 1, "the next step waits");
            Send(BuildingPresenter.CancelEndpoint, null, $"job_id={job.Id}&preview_id=1");
            Require(reply.State.Building(job.TargetId) == null && reply.State.Builds.Orders.Count == 0 && Total() == before - full + half,
                "a cancelled new building leaves nothing waiting");

            // The main hall waits while the island core is tended, then starts by itself even when nobody is there.
            Reopen(survival: true);
            s = reply.State;
            string hall = s.Buildings.Single(b => b.TypeId == BuildingCatalog.Hq).Id;
            Send("core.tend", null, "dragon_id=");
            Send(BuildQueue.QueueEndpoint, hall);
            Require(s.Builds.Orders.Count == 1 && s.BuildJobCount == 0, "the main hall waits for the core");
            long tended = s.Core.TendEndsAt;
            now = tended + 100;
            Reopen(survival: true);
            Require(reply.State.BuildJobOn(hall)?.StartAt == tended && reply.State.Core.TendEndsAt == 0, "no time lost after the core");
        }
        finally { session?.Dispose(); }
        Console.WriteLine("PASS build queue");
    }

    // D04.31–33 and D04-Detail §3.1.
    internal static void Specialize(string root)
    {
        long now = 1800000000;
        string directory = Path.Combine(root, "Chuyên môn");
        IslandSession session = null;
        IslandReply reply = null;
        void Reopen(bool enabled = true)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: false, survival: false, research: enabled);
            reply = session.Handle(new IslandRequest());
        }
        void At(long time) { now = time; reply = session.Handle(new IslandRequest()); }
        void Send(string endpoint, string target, string payload = null, string error = null)
        {
            reply = session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Target = target, Payload = payload
            });
            Require(reply.Receipt.ErrorCode == error, $"{endpoint} {target} {payload}: expected {error ?? "success"}, got {reply.Receipt.ErrorCode}");
        }
        void Pick(string target, string spec, string error = null) => Send(Specializations.Endpoint, target, "spec=" + spec, error);
        long Total() => reply.State.Balances.Values.Sum();
        BuildingState Of(string type) => reply.State.Buildings.First(b => b.TypeId == type);

        try
        {
            Reopen();
            Grow(reply.State);
            var s = reply.State;
            string F = Of("BLD_004").Id, H = Of(BuildingCatalog.Hq).Id;
            s.Account.HqLevel = 5;
            s.Building(H).Level = 5;
            Pick(F, "BLD_004_output", "FEATURE_LOCKED"); // the node comes first
            s.Research.Levels["TEC_014"] = 1;
            Pick("nowhere", "BLD_004_output", "NOT_OWNED");
            Pick(F, "BLD_005_output", "TARGET_INVALID");
            Pick(F, "nothing", "TARGET_INVALID");
            Pick(H, "BLD_004_output", "TARGET_INVALID");
            Send(Specializations.CancelEndpoint, F, error: "NOT_READY");

            // The first choice is free, works now, and leaves the buffer as it was.
            At(now + 3600);
            long plain = Of("BLD_004").RatePerHourMilli, cap = Of("BLD_004").BufferCap, made = BuildingPresenter.BufferNow(Of("BLD_004"), now), before = Total();
            Pick(F, "BLD_004_output");
            Require(Total() == before && Of("BLD_004").RatePerHourMilli == plain * 115 / 100 &&
                BuildingPresenter.BufferNow(Of("BLD_004"), now) == made, "first choice");
            Pick(F, "BLD_004_output", "TARGET_INVALID");
            Require(View(reply).Specs.Items[F].Id == "BLD_004_output", "reaches the player");

            // A change is paid, takes two hours and the old one works until the last second.
            long price = Specializations.ChangeCost(Of("BLD_004")).Sum(c => c.amount);
            long full = BuildingCatalog.P1.Get("BLD_004").Level(Of("BLD_004").Level + 1).CostEachStep.Sum(c => c.amount);
            Require(price * 5 >= full && price * 5 < full + 25, "a fifth of the upgrade price");
            Pick(F, "BLD_004_buffer");
            Require(Total() == before - price && Of("BLD_004").RatePerHourMilli == plain * 115 / 100, "paid, old one stays");
            Pick(F, "BLD_004_buffer", "BUSY");
            Send(Specializations.CancelEndpoint, F);
            Require(Total() >= before - price + price / 2 - 4 && Total() <= before - price + price / 2 && s.Specs.Items[F].NextId == null, "half back");
            Send(BuildingPresenter.CollectEndpoint, F);
            before = Total();
            Pick(F, "BLD_004_buffer");
            byte[] save = IslandSnapshotCodec.Encode(s);
            Require(save[4] == 7 && save.SequenceEqual(IslandSnapshotCodec.Encode(IslandSnapshotCodec.Decode(save))), "save v7");
            long end = s.Specs.Items[F].EndAt;
            Require(end == now + 7200, "two hours");
            // Away across the end, feature switched off: old rate until the end, plain rate after it.
            now = end + 3600;
            Reopen(false);
            long expected = (plain * 115 / 100 * 2 + plain) / 1000;
            Require(reply.State.Specs.Items[F].Id == "BLD_004_buffer" && Of("BLD_004").RatePerHourMilli == plain &&
                Of("BLD_004").BufferCap == cap + plain * 4 / 1000 &&
                Math.Abs(BuildingPresenter.BufferNow(Of("BLD_004"), now) - expected) <= 1, "change while away");
            Pick(F, "BLD_004_output", "FEATURE_LOCKED");

            // The second tier opens the moment the main hall reaches era IV, not later and not earlier.
            Reopen();
            s = reply.State;
            foreach (var (res, _) in BuildingCatalog.P1.Get(BuildingCatalog.Hq).Level(18).CostEachStep) s.Balances[res] = 100000000;
            s.Balances["gold"] = s.Balances["wood"] = s.Balances["stone"] = s.Balances["food"] = 100000000;
            Of(BuildingCatalog.Hq).Level = s.Account.HqLevel = 17;
            var gold = Of("BLD_005");
            Pick(gold.Id, "BLD_005_output");
            plain = gold.RatePerHourMilli * 100 / 115;
            Send(BuildingPresenter.CollectEndpoint, gold.Id);
            Send(BuildingPresenter.UpgradeEndpoint, H);
            long done = s.BuildJobOn(H).EndAt;
            gold.LastSettledAt = done - 3600; // keep the buffer below its limit over the long build
            At(done + 3600);
            Require(reply.State.Account.HqLevel == 18 && Of("BLD_005").RatePerHourMilli is var second &&
                Math.Abs(second - plain * 125 / 100) <= 2, "second tier");
            Require(Math.Abs(BuildingPresenter.BufferNow(Of("BLD_005"), now) - plain * 240 / 100 / 1000) <= 2, "one hour at each rate");

            // Nest and academy.
            string N = Of("BLD_003").Id;
            int eggs = BreedPresenter.EggCap(reply.State);
            Pick(N, "BLD_003_egg_storage");
            Require(BreedPresenter.EggCap(reply.State) == Math.Min(SpeciesCatalog.EggSlotsMax, eggs + 8), "egg storage");
            var node = ResearchCatalog.P2.Get("TEC_013");
            Require(ResearchState.TimeCut(node, 1, 5, 5) == 5 && ResearchState.TimeCut(node, 25, 10, 10) == 70, "academy cut stays under its limit");

            // Free finish: refused above the limit, then settles at once and frees the builder for the queue.
            Send(FreeFinish.BuildEndpoint, F, error: "JOB_FINISHED");
            Send(BuildingPresenter.UpgradeEndpoint, H);
            var job = reply.State.BuildJobOn(H);
            Send(FreeFinish.BuildEndpoint, H, error: "NOT_READY");
            At(job.EndAt - FreeFinish.Seconds(18) - 1);
            Send(FreeFinish.BuildEndpoint, H, error: "NOT_READY");
            At(now + 1);
            before = Total();
            Send(FreeFinish.BuildEndpoint, H);
            Require(reply.State.Account.HqLevel == 19 && reply.State.BuildJobOn(H) == null && Total() == before, "free finish");
            Send(FreeFinish.BuildEndpoint, H, error: "JOB_FINISHED");

            reply.State.Account.BuildersOwned = 1;
            Of("BLD_004").Level = 1;
            Send(BuildingPresenter.UpgradeEndpoint, F);
            Send(BuildQueue.QueueEndpoint, H);
            Send(FreeFinish.BuildEndpoint, F);
            Require(Of("BLD_004").Level == 2 && reply.State.BuildJobOn(H) != null && reply.State.Builds.Orders.Count == 0, "queue goes on");
            Require(Of("BLD_004").BufferCap > BuildingCatalog.P1.Get("BLD_004").Level(2).Capacity, "a new level keeps its specialization");

            // Research has the same limit, longer with the academy's own specialization.
            reply.State.Buildings.Add(new BuildingState { Id = "academy", TypeId = ResearchCatalog.AcademyType, Level = 1, X = 0, Y = 0 });
            foreach (var (id, level) in ResearchCatalog.P2.Get("TEC_013").Prerequisites) reply.State.Research.Levels[id] = level;
            Pick("academy", "BLD_009_free_finish");
            Require(ResearchState.FreeSeconds(reply.State) == 1200 + 600, "longer limit");
            Send(ResearchState.FinishEndpoint, null, "slot=0", "JOB_FINISHED");
            reply.State.Balances["crystal"] = 100000000;
            Send(ResearchState.StartEndpoint, null, "slot=0&tech=TEC_013&level=1");
            var slot = reply.State.Research.Slots[0];
            if (slot.EndAt - now > 1800)
            {
                Send(ResearchState.FinishEndpoint, null, "slot=0", "NOT_READY");
                At(slot.EndAt - 1800);
            }
            Send(ResearchState.FinishEndpoint, null, "slot=0");
            Require(reply.State.Research.LevelOf("TEC_013") == 1 && slot.TechId == null, "research finished for free");
        }
        finally { session?.Dispose(); }
        Console.WriteLine("PASS specialization and free finish");
    }

    // D20.35: 20% less time for a level that starts on the first weekend of the month, UTC.
    static void Weekend(string directory)
    {
        static long Utc(int year, int month, int day) => new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        long start = Utc(2027, 1, 2), end = Utc(2027, 1, 4);
        Require(ResearchWeekend.Percent == 20, "the number in GameData");
        Require(ResearchWeekend.At(Utc(2026, 12, 24)) == (start, end) && ResearchWeekend.At(start - 1) == (start, end) &&
            ResearchWeekend.At(end - 1) == (start, end) && ResearchWeekend.At(end) == (Utc(2027, 2, 6), Utc(2027, 2, 8)) &&
            ResearchWeekend.At(Utc(2028, 1, 1)).start == Utc(2028, 1, 1), "the schedule");

        var wood = ResearchCatalog.P2.Get("TEC_013");
        long full = ResearchState.Seconds(wood, 3, 1, 5), less = ResearchState.Seconds(wood, 3, 1, 5, 20);
        Require(less < full, "the test node is long enough to tell them apart");
        long now = start - 60;
        IslandSession session = null;
        IslandReply reply = null;
        void Reopen(bool events)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: false, survival: false, research: true, events: events);
            reply = session.Handle(new IslandRequest());
        }
        void Send(string endpoint, string payload)
        {
            reply = session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Payload = payload
            });
            Require(reply.Receipt.Accepted, $"{endpoint} {payload}: {reply.Receipt.ErrorCode}");
        }
        ResearchSlot Start()
        {
            if (reply.State.Research.Slots.Count > 0 && reply.State.Research.Slots[0].TechId != null) Send(ResearchState.CancelEndpoint, "slot=0");
            Send(ResearchState.StartEndpoint, "slot=0&tech=TEC_013&level=3");
            return reply.State.Research.Slots[0];
        }
        try
        {
            Reopen(true);
            Grow(reply.State);
            var s = reply.State;
            s.Buildings.Add(new BuildingState { Id = "academy", TypeId = ResearchCatalog.AcademyType, Level = 1, X = 0, Y = 0 });
            s.Research.Levels["TEC_001"] = 1;
            foreach (var (id, level) in wood.Prerequisites) s.Research.Levels[id] = level;
            s.Research.Levels["TEC_013"] = 2;
            s.Buildings.Single(b => b.TypeId == BuildingCatalog.Hq).Level = s.Account.HqLevel = 5;
            foreach (string res in new[] { "gold", "wood", "stone", "crystal" }) s.Balances[res] = 10000000;
            Require(View(reply).EventsEnabled && IslandSnapshotCodec.EncodeView(s)[4] == 22 && IslandSnapshotCodec.Encode(s)[4] < 21, "the player is told, the save is not");

            var slot = Start();
            Require(slot.EndAt - slot.StartAt == full, "nothing changes a minute before");
            Send(ResearchState.CancelEndpoint, "slot=0");
            Send(ResearchState.StartEndpoint, "slot=0&tech=TEC_003&level=1");
            Send(ResearchState.QueueEndpoint, "slot=0&tech=TEC_013&level=3");
            Require(reply.State.Research.Slots[0].EndAt == start, "the first level ends on the very second the weekend starts");
            session.Dispose(); session = null;
            now = start + 1; // the reserved node started while the player was away
            Reopen(true);
            slot = reply.State.Research.Slots[0];
            Require(slot.TechId == "TEC_013" && slot.StartAt == start && slot.EndAt - start == less, "a reserved node starts at the event's speed");

            now = end - 1;
            reply = session.Handle(new IslandRequest());
            reply.State.Research.Levels["TEC_013"] = 2;
            slot = Start();
            Require(slot.EndAt - slot.StartAt == less, "a fifth faster until the last second");
            long promised = slot.EndAt;
            now = end;
            Reopen(true);
            Require(reply.State.Research.Slots[0].EndAt == promised, "a running level keeps its time after the weekend");
            slot = Start();
            Require(slot.EndAt - slot.StartAt == full, "over");

            now = Utc(2027, 2, 6);
            reply = session.Handle(new IslandRequest());
            reply.State.Research.Levels["TEC_013"] = 2;
            slot = Start();
            promised = slot.EndAt;
            Require(slot.EndAt - slot.StartAt == less, "again next month");
            Reopen(false);
            Require(!View(reply).EventsEnabled && reply.State.Research.Slots[0].EndAt == promised, "closing the event keeps what runs");
            slot = Start();
            Require(slot.EndAt - slot.StartAt == full, "no event on this server");
        }
        finally { session?.Dispose(); }
        Console.WriteLine("PASS research weekend");
    }

    static void Catalog()
    {
        var all = ResearchCatalog.P2.All;
        Require(all.Count == 52 && all.All(t => t.Levels.Length is 1 or 3), "52 nodes");
        var playable = all.Where(t => t.Playable).Select(t => t.Id).ToHashSet();
        Require(playable.SetEquals(new[] { "TEC_001", "TEC_002", "TEC_003", "TEC_004", "TEC_008", "TEC_009", "TEC_010", "TEC_013", "TEC_022", "TEC_050",
            "TEC_005", "TEC_006", "TEC_007", "TEC_011", "TEC_012", "TEC_020", "TEC_021", "TEC_016", "TEC_017", "TEC_018", "TEC_028", "TEC_033", "TEC_037", "TEC_041",
            "TEC_015", "TEC_023", "TEC_051", "TEC_052", "TEC_014", "TEC_024", "TEC_034", "TEC_042", "TEC_026", "TEC_027", "TEC_045", "TEC_036", "TEC_044" }),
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
        for (int y = island.Land.Min; y < island.Land.Max - 3; y++)
        for (int x = island.Land.Min; x < island.Land.Max - 3; x++)
            if (CatalogPresenter.PlaceBlock(island, BuildingCatalog.P1, 3, x, y, Core.Text.Lang.Vi) == null) return $"x={x}&y={y}";
        throw new InvalidOperationException("No free cell");
    }
}
