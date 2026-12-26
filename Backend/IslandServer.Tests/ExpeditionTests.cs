using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// Exercise the same command, snapshot and save/restart boundaries as the player.
internal static class ExpeditionTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Expedition: " + message);
    }

    static IslandState View(IslandReply reply)
    {
        using var stream = new MemoryStream();
        reply.Write(stream);
        stream.Position = 0;
        var client = new IslandState();
        IslandSnapshotCodec.CopyInto(client, IslandReply.Read(stream).State);
        return client;
    }

    static void FromTutorial(string root)
    {
        string directory = Path.Combine(root, "Từ đảo mới");
        long now = 1800000000;
        using var game = new IslandSession(directory, () => now, true);
        var reply = game.Handle(new IslandRequest());
        void Advance(long time)
        {
            Require(time >= now, "monotonic clock");
            now = time;
            reply = game.Handle(new IslandRequest());
        }
        void Send(string endpoint, string target = null, string payload = null)
        {
            reply = game.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Target = target, Payload = payload
            });
            Require(reply.Receipt?.Accepted == true, $"{endpoint} failed: {reply.Receipt?.ErrorCode}");
        }
        foreach (var step in TutorialPresenter.Steps)
        {
            var prompt = TutorialPresenter.Current(reply.State, now, 15, Lang.Vi, P1Rules.Default);
            if (prompt.SecondsLeft > 0) Advance(now + prompt.SecondsLeft);
            if (step.Endpoint == LeaderCreatePresenter.Endpoint)
                Send(step.Endpoint, payload: "template=m&name=Phi Long");
            else Send(step.Endpoint, prompt.TargetId, prompt.Payload);
        }
        Require(!WorldMapPresenter.Available(View(reply)), "world before HQ3");
        for (int level = 2; level <= 3; level++)
        {
            Send(BuildingPresenter.UpgradeEndpoint, "B_HQ");
            Advance(reply.Receipt.StartedJob.EndAt);
            Require(reply.State.Account.HqLevel == level, "upgrade to HQ" + level);
        }
        Require(WorldMapPresenter.Available(View(reply)), "world at HQ3");
        var d = reply.State.Dragons.Single();
        if (d.Age == AgeStage.Baby) Advance(DemoGrowth.NextAt(d));
        foreach (string mode in new[] { "scout", "gather" })
        {
            Send("mission.preview", "POI_001", $"poi_id=POI_001&dragon_ids={d.Id}&mission_type={mode}");
            string quote = View(reply).World.Preview.Id;
            Send("mission.start", quote, "preview_id=" + quote);
            var flight = View(reply).World.Missions.Single();
            long food = reply.State.Balance("food");
            Advance(flight.HomeAt);
            Require((flight.Cargo > 0) == (mode == "gather") && reply.State.Balance("food") == food + flight.Cargo,
                "first journey cargo");
            Require(reply.State.World.Discovered.Contains("POI_001") && d.Task == null, "first journey return");
        }
        Console.WriteLine("PASS new island → tutorial → HQ3 → scout → gather → automatic deposit");
    }

    internal static void Run(string root)
    {
        FromTutorial(root);
        string directory = Path.Combine(root, "Bay qua biển");
        long now = 1800000000;
        var read = new IslandRequest();
        IslandSession session = null;
        IslandReply reply = null;
        void Reopen(bool enabled)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, enabled);
            reply = session.Handle(read);
            Require(View(reply).World.Enabled == enabled, "flag belongs to the server");
        }

        IslandRequest Command(string endpoint, string payload, string error = null)
        {
            var request = new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Payload = payload
            };
            reply = session.Handle(request);
            Require(reply.Receipt?.Accepted == (error == null) && reply.Receipt.ErrorCode == error,
                $"{endpoint}, expected {error ?? "success"}, got {reply.Receipt?.ErrorCode}");
            return request;
        }

        // Prospecting opens the far deposits and shows what lies around a landing; the other node shortens the flight.
        void Research()
        {
            var s = reply.State;
            var w = s.World;
            const string d = "DRG_A2";
            void Rest() { s.Dragon(d).Task = null; s.Dragon(d).Energy = 100; w.Missions.Clear(); }
            Rest();
            s.Account.HqLevel = 10;
            w.Discovered.Add("POI_009");
            w.Discovered.Add("POI_010");
            Preview("POI_010", "gather", d, "FEATURE_LOCKED");
            s.Research.Levels["TEC_011"] = 1;
            Preview("POI_010", "gather", d);
            long rate = w.Preview.RateTenths, travel = w.Preview.ArriveAt - w.Preview.StartAt;
            Preview("POI_009", "gather", d);
            Require(w.Preview.Resource == "crystal" && w.Preview.RateTenths == rate / 24 && w.Preview.Cargo > 0, "crystal is slow to gather");
            s.Research.Levels["TEC_020"] = 3;
            Preview("POI_010", "gather", d);
            Require(Math.Abs((w.Preview.ArriveAt - w.Preview.StartAt) * 115 - travel * 100) <= 115, "15% faster");
            s.Research.Levels.Remove("TEC_020");
            Require(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }.Select(Expeditions.RespawnSeconds).SequenceEqual(new[] { 1800, 1800, 2700, 2700, 3600, 3600, 7200, 7200 }), "respawn");
            foreach (var (level, seen) in new[] { (0, "POI_008"), (1, "POI_008"), (2, "POI_006 POI_008 POI_009 POI_010"), (3, "POI_005 POI_006 POI_007 POI_008 POI_009 POI_010") })
            {
                Rest();
                w.Remaining.Clear();
                w.RespawnAt.Clear();
                w.Discovered.Clear();
                w.Discovered.Add(WorldMapPresenter.HomeId);
                s.Research.Levels.Remove("TEC_011");
                if (level > 0) s.Research.Levels["TEC_011"] = level;
                Preview("POI_008", "scout", d);
                var flight = Launch();
                now = flight.ArriveAt;
                reply = session.Handle(read);
                s = reply.State;
                w = s.World;
                Require(string.Join(" ", w.Discovered.Where(p => p != WorldMapPresenter.HomeId).Order()) == seen, "in sight at level " + level + ": " + string.Join(" ", w.Discovered));
                now = flight.HomeAt;
                reply = session.Handle(read);
                s = reply.State;
                w = s.World;
            }
            Reopen(true);
        }

        // Each deeper tier of the ruin opens with its research node and pays its first win once.
        void Ruins()
        {
            const string ruin = "POI_021", team = "DRG_A2,DRG_A4,DRG_A6";
            var s = reply.State;
            void Fight(int tier, string error = null) => Command("mission.preview",
                $"poi_id={ruin}&dragon_ids={team}&mission_type=combat&tier={tier}", error);
            void Rest(int level)
            {
                foreach (string id in team.Split(',')) { s.Dragon(id).Task = null; s.Dragon(id).Level = level; s.Dragon(id).Energy = s.Dragon(id).Satiety = 100; }
            }
            Expedition Home()
            {
                var m = Launch();
                now = m.HomeAt;
                Reopen(true);
                s = reply.State;
                return s.World.LastReturn;
            }
            s.World.Missions.Clear();
            s.Account.HqLevel = 18;
            s.World.Discovered.Add(ruin);
            Rest(60);
            Fight(2, "FEATURE_LOCKED");
            s.Research.Levels["TEC_021"] = 1;
            foreach (int bad in new[] { 0, 1, 5 }) Fight(bad, "TARGET_INVALID");
            Command("mission.preview", $"poi_id=POI_020&dragon_ids={team}&mission_type=combat&tier=2", "TARGET_INVALID");
            Command("mission.preview", $"poi_id=POI_001&dragon_ids=DRG_A2&mission_type=gather&tier=2", "TARGET_INVALID");
            Fight(3, "FEATURE_LOCKED");
            Rest(1);
            Fight(2);
            long gold = s.Balance("gold");
            var trip = Home();
            Require(!trip.Won && trip.Gift == 0 && s.World.Cleared.Count == 0 && s.Balance("gold") == gold, "a lost ruin pays nothing");
            Rest(60);
            Fight(2);
            Require(View(reply).World.Preview.StageId == "PVE_015", "tier picks its guards");
            var fight = Launch();
            Require(!fight.Won && fight.Gift == 0, "no result before landing");
            now = fight.ArriveAt;
            reply = session.Handle(read);
            Require(View(reply).World.Missions.Single() is { Won: true, GiftId: "gold", Gift: 1400 } && s.Balance("gold") == gold + 1400, "first win pays on landing");
            now = fight.HomeAt;
            Reopen(true);
            s = reply.State;
            Require(s.Balance("gold") == gold + 1400 && View(reply).World.Cleared.SetEquals(new[] { "PVE_015" }), "paid tier survives a restart");
            Rest(60);
            Fight(2);
            trip = Home();
            Require(trip.Won && trip.Gift == 0 && s.Balance("gold") == gold + 1400, "second win is practice");
            s.Research.Levels["TEC_033"] = s.Research.Levels["TEC_041"] = 1;
            foreach (var (tier, prize) in new[] { (3, 1900), (4, 2700) })
            {
                gold = s.Balance("gold");
                Rest(60);
                Fight(tier);
                Require(Home() is { Won: true } win && win.Gift == prize && s.Balance("gold") == gold + prize, "tier " + tier);
            }
        }

        void Preview(string poi, string mode, string dragons, string error = null) =>
            Command("mission.preview", $"poi_id={poi}&dragon_ids={dragons}&mission_type={mode}", error);

        Expedition Launch()
        {
            var preview = View(reply).World.Preview;
            var q = Command("mission.start", "preview_id=" + preview.Id);
            var m = View(reply).World.Missions.Last();
            Require(m.Id != preview.Id && m.Path.SequenceEqual(preview.Path), "server reserves the confirmed path");
            reply = session.Handle(q);
            Require(reply.Receipt.Accepted && View(reply).World.Missions.Count(x => x.Id == m.Id) == 1,
                "duplicate request replayed one receipt");
            return m;
        }

        try
        {
            Reopen(false);
            var s = reply.State;
            Require(IslandSnapshotCodec.Encode(s)[4] == 2, "disabled islands still use v2");
            s.Account.TutorialDone = true;
            s.Account.HqLevel = 3;
            s.Dragons.AddRange(FakeIsland.CreateBreeding(now).Dragons.Where(d =>
                d.Id == "DRG_A2" || d.Id == "DRG_A4" || d.Id == "DRG_A6"));
            const string a = "DRG_A2", b = "DRG_A4", c = "DRG_A6";
            const string first = "POI_001", second = "POI_002";
            Preview(first, "scout", a, "FEATURE_LOCKED");
            Reopen(true);
            s = reply.State;
            s.Account.HqLevel = 2;
            Preview(first, "scout", a, "FEATURE_LOCKED");
            s.Account.HqLevel = 3;
            Preview("POI_009", "scout", a, "FEATURE_LOCKED");
            Preview(first, "gather", a, "TARGET_INVALID");
            Preview(first, "scout", a + "," + b, "TARGET_INVALID");
            Command("mission.preview", $"poi_id={first}&dragon_ids={a}&mission_type=scout&cargo=999", "TARGET_INVALID");
            Preview(first, "scout", a);
            string invalidated = s.World.Preview.Id;
            Preview(first, "scout", a);
            Command("mission.start", "preview_id=" + invalidated, "PREVIEW_EXPIRED");
            Reopen(true);
            var scout = Launch();
            Require(scout.ArriveAt == now + 240 && scout.HomeAt == now + 480, "30 tiles/h");
            var malformed = View(reply);
            malformed.World.Missions[0].Path = new[] { WorldMapPresenter.HomeId, "POI_024", first };
            try { IslandSnapshotCodec.Encode(malformed); throw new Exception("invalid path accepted"); }
            catch (InvalidDataException) { }
            Preview(second, "scout", b, "BUSY");
            Require(PvePresenter.Ineligible(reply.State.Dragon(a), now) != null, "flight reserves dragon");
            now += 80;
            Command("mission.recall", "mission_id=" + scout.Id);
            var reversed = View(reply).World.Missions.Single();
            Require(reversed.HomeAt == now + 80 && reversed.Progress(now) == scout.Progress(now) &&
                reversed.Progress(now + 40) < reversed.Progress(now), "recall from true position");
            now += 80;
            Reopen(true);
            Require(!reply.State.World.Discovered.Contains(first) && reply.State.Dragon(a).Task == null, "no phantom discovery");
            Preview(first, "scout", a);
            scout = Launch();
            now = scout.ArriveAt;
            reply = session.Handle(read);
            Require(View(reply).World.Discovered.Contains(first), "discovered on arrival");
            now = scout.HomeAt;
            Reopen(true);
            s = reply.State;
            Preview(first, "gather", a + "," + a, "TARGET_INVALID");
            Preview(first, "gather", a + "," + b + "," + c, "TARGET_INVALID");
            int level = s.Dragon(a).Level;
            s.Dragon(a).Level = 5; // small enough for the load, not the site, to be the limit
            Preview(first, "gather", a);
            long plain = reply.State.World.Preview.Cargo;
            long slow = reply.State.World.Preview.RateTenths;
            s.Research.Levels["TEC_024"] = 3; // gathering +15%
            Preview(first, "gather", a);
            Require(reply.State.World.Preview.RateTenths == slow * 115 / 100 && reply.State.World.Preview.Cargo == plain, "gathering research");
            s.Research.Levels["TEC_012"] = 3; // cargo +15%
            Preview(first, "gather", a);
            Require(plain > 0 && reply.State.World.Preview.Cargo == plain * 115 / 100, "cargo research");
            s.Research.Levels.Clear();
            s.Dragon(a).Level = level;
            Preview(first, "gather", a + "," + b);
            var gather = Launch();
            s.Feeding.Enabled = false; // only the cargo may move the balance
            long food = s.Balance("food");
            Require(gather.Cargo > 0 && gather.Cargo <= 1200 && gather.EnergyCost <= 100, "bounded quote");
            Preview(first, "gather", c, "BUSY");
            Preview(second, "scout", a, "BUSY");
            now = gather.ArriveAt + (gather.ReturnAt - gather.ArriveAt) / 2;
            long partial = gather.Gathered(now);
            Require(partial > 0 && partial < gather.Cargo, "partial cargo");
            var recall = Command("mission.recall", "mission_id=" + gather.Id);
            var returning = View(reply).World.Missions.Single();
            Require(returning.Cargo == partial && s.Balance("food") == food &&
                s.World.Stock(first, now) == 1200 - partial, "cargo is in flight");
            now += 3 * 86400;
            Reopen(false);
            Require(reply.FinishedWhileAway == 1, "returning mission in welcome summary");
            reply = session.Handle(recall);
            Require(reply.Receipt.Accepted && reply.State.Balance("food") == food + partial &&
                reply.State.Dragon(a).Task == null && reply.State.Dragon(b).Task == null,
                "offline return while disabled, duplicate recall cannot mint");
            Reopen(true);
            s = reply.State;
            Require(s.Balance("food") == food + partial && s.World.LastReturn.Id == gather.Id, "credit persists once");
            Command("mission.claim", "mission_id=" + gather.Id, "FEATURE_LOCKED");
            s.World.Remaining[first] = 3;
            Preview(first, "gather", c);
            gather = Launch();
            now = gather.HomeAt;
            reply = session.Handle(read);
            Require(s.Balance("food") == food + partial + 3 && s.World.Stock(first, now) == 0, "depletion");
            Preview(first, "gather", b, "BUSY");
            now = gather.ReturnAt + 1800;
            Require(s.World.Stock(first, now) == 1200, "resource respawn");
            Preview("POI_020", "scout", c);
            scout = Launch();
            long before = s.Balance("gold");
            Reopen(true);
            s = reply.State;
            Require(s.Balance("gold") == before, "no gift before landing");
            now = scout.ArriveAt;
            reply = session.Handle(read);
            Require(s.Balance("gold") == before + 200, "first landing gift");
            now = scout.HomeAt;
            Reopen(true);
            s = reply.State;
            Require(s.Balance("gold") == before + 200, "gift is paid once");
            Preview("POI_020", "combat", a + "," + b);
            int wins = s.Pve.FirstWins.Count;
            long gold = s.Balance("gold");
            var encounter = Launch();
            Require(!encounter.Won && encounter.Battle == null && encounter.StageId == "PVE_005",
                "no result before arrival");
            Reopen(true);
            Require(View(reply).World.Missions.Single().Battle == null, "sealed across restart");
            now = encounter.HomeAt;
            reply = session.Handle(read);
            s = View(reply);
            var battle = s.World.LastReturn.Battle;
            Require(battle?.Log.Count > 0 && DemoReplay.Playback(battle, P1Rules.Default) != null, "practice replay");
            var poll = View(session.Handle(read));
            Require(poll.World.LastReturn.Battle == null, "no replay retransmit on routine updates");
            IslandSnapshotCodec.CopyInto(s, poll);
            Require(s.World.LastReturn.Battle == battle, "retain local replay through poll");
            var heartbeat = View(session.Handle(read));
            IslandSnapshotCodec.RetainFlightReplay(heartbeat, s);
            Require(heartbeat.World.LastReturn.Battle == battle, "coalesced unread arrival retains replay");
            var alien = View(session.Handle(read));
            alien.Account.Uid = Guid.NewGuid().ToString("N");
            IslandSnapshotCodec.RetainFlightReplay(alien, s);
            Require(alien.World.LastReturn.Battle == null, "never transfer a replay between profiles");
            var otherTrip = View(session.Handle(read));
            otherTrip.World.LastReturn.Id = Guid.NewGuid().ToString("N");
            IslandSnapshotCodec.RetainFlightReplay(otherTrip, s);
            Require(otherTrip.World.LastReturn.Battle == null, "never transfer a replay to another trip");
            Reopen(true);
            s = View(reply);
            Require(s.World.LastReturn.Battle?.Log.Count == battle.Log.Count, "replay on reconnect");
            Require(s.World.LastReturn.StageId == "PVE_005" && s.Balance("gold") == gold &&
                s.Pve.FirstWins.Count == wins, "practice pays no second campaign reward");
            Research();
            Ruins();
            Console.WriteLine("PASS world: gated travel, fog, busy dragons, practice, recall, cargo, restart and resupply");
        }
        finally { session?.Dispose(); }
    }
}
