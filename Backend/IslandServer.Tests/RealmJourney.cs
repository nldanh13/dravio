using System.Text.Json;
using Dravio.Domain.Fixtures;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Navigation;

namespace Dravio.IslandServer.Tests;

// Runs only inside Backend/Realm/test/journey.test.mjs, on a disposable realm.
// No fixture endpoints, special accounts or level overrides on the game host.
internal static class RealmJourney
{
    static void Check(bool result, string where)
    {
        if (!result) throw new InvalidOperationException("Realm journey: " + where);
    }

    static void Seed(string path, string leader)
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var session = new IslandSession(path, () => now, true);
        var reply = session.Handle(new IslandRequest());
        var island = reply.State;
        island.Account.TutorialDone = true;
        island.Account.LeaderName = leader;
        island.Account.HqLevel = 5;
        if (leader == "Rồng Biển") island.World.Discovered.Add("POI_002");
        island.Dragons.AddRange(FakeIsland.CreateBreeding(now).Dragons
            .Where(d => d.Id == "DRG_A2" || d.Id == "DRG_A4" || d.Id == "DRG_A6"));
        void Send(string endpoint, string payload)
        {
            reply = session.Handle(new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = island.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Payload = payload
            });
            Check(reply.Receipt.Accepted, endpoint);
        }
        Send("mission.preview", "poi_id=POI_001&dragon_ids=DRG_A2&mission_type=scout");
        Send("mission.start", "preview_id=" + island.World.Preview.Id);
        string profile = System.Text.Encoding.UTF8.GetString(RealmProjection.Encode(island, now));
        Check(!profile.Contains(island.Account.Uid) && !profile.Contains("DRG_A2"), "private data");
        using var projection = JsonDocument.Parse(profile);
        var team = projection.RootElement.GetProperty("team");
        Check(team.GetArrayLength() > 0, "eligible formation");
        var pve = P1Rules.Default.Pve;
        foreach (var unit in team.EnumerateArray())
        {
            var element = unit.GetProperty("element").GetString();
            var factors = unit.GetProperty("factors");
            foreach (string defender in pve.ElementStatus.Keys)
                Check(factors.GetProperty(defender).GetInt32() == pve.FactorPercent(element, defender),
                    "integer combat factor with unchanged Realm scale");
        }
    }

    static async Task<JsonElement> Wait(RealmSocket socket, string op, string kind = "state")
    {
        for (int i = 0; i < 500 && !socket.Closed; i++)
        {
            while (socket.Read(out var message))
            {
                using var frame = JsonDocument.Parse(message);
                var data = frame.RootElement;
                if (data.GetProperty("ack").GetString() != op) continue;
                Check(data.GetProperty("op").GetString() == kind, op);
                return data.Clone();
            }
            await Task.Delay(10);
        }
        throw new TimeoutException(op);
    }

    static Task<JsonElement> Send(RealmSocket socket, string op, string id = null, string name = null,
        string text = null, int x = 1, int y = 4, string kind = "state")
    {
        Check(socket.TrySend(JsonSerializer.Serialize(new { op, id, name, text, x, y })), "send " + op);
        return Wait(socket, op, kind);
    }

    internal static async Task Run()
    {
        var config = JsonSerializer.Deserialize<Dictionary<string,string>>(Console.ReadLine());
        if (config.TryGetValue("seed", out var directory))
        {
            Seed(Path.Combine(directory, "one"), "Rồng Biển");
            Seed(Path.Combine(directory, "two"), "Mây Trắng");
            return;
        }
        string origin = config["origin"], a = config["a"], b = config["b"];
        var uri = new Uri(config["social"]);
        // Unreachable primary first: the fallback origin must still seat the island.
        using var left = IslandConnection.ForRealm("http://127.0.0.1:1/," + origin, a, config["social"]);
        using var right = IslandConnection.ForRealm(origin, b, config["social"]);
        Check(!left.TrySocial(out _, out _) && !right.TrySocial(out _, out _),
            "no social credentials before admitted read");
        var views = await Task.WhenAll(left.Exchange(new IslandRequest()), right.Exchange(new IslandRequest()));
        foreach (var view in views)
            Check(view.Error == null && view.State.World.Enabled && view.State.World.Missions.Count == 1,
                "C# server to Unity projection");
        Check(views[0].State.Account.Uid != views[1].State.Account.Uid, "independent profiles");
        // Actual C# matchmaking sees an existing owner's conflict, not a
        // generic disconnect. A served conflict never tries the dead fallback.
        using (var duplicate = new ColyseusIsland(origin + ",http://127.0.0.1:1/", a))
        {
            var blocked = await duplicate.Exchange(new IslandRequest());
            Check(blocked.Error == "SESSION_IN_USE" && blocked.State == null, "existing owner not replaced");
        }
        using (var invalid = new ColyseusIsland(origin, new string('e', 64)))
        {
            var denied = await invalid.Exchange(new IslandRequest());
            Check(denied.Error == "AUTH_REQUIRED" && denied.State == null, "invalid credential not treated as transport loss");
        }
        using (var crowded = new ColyseusIsland(origin, config["c"]))
        {
            var denied = await crowded.Exchange(new IslandRequest());
            Check(denied.Error == "SERVER_BUSY" && denied.State == null, "capacity rejection is retryable");
        }
        var stillOwner = await left.Exchange(new IslandRequest());
        Check(stillOwner.Error == null && stillOwner.Sequence == views[0].Sequence &&
            stillOwner.State.Account.Uid == views[0].State.Account.Uid, "rejection did not alter owner or progress");
        // The shared Unity preparation flow proposes a team from the admitted snapshot.
        // Merely previewing/applying a draft has no server write; explicitly send its normal action.
        var beforeFight = stillOwner.State;
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var draft = new PveSquadDraft(beforeFight, DeepLink.Parse("pve_prep?stage=PVE_001&draft=1"), now, P1Rules.Default);
        var plan = draft.SuggestedAdditions(beforeFight, now, P1Rules.Default);
        string selected = plan.FirstOrDefault(id => id != null);
        Check(selected != null && selected != "DRG_A2", "suggestion skips dragon on expedition");
        Check(draft.At(0) == null && draft.ApplySuggestedAdditions(beforeFight, now, P1Rules.Default, plan),
            "explicitly apply proposed team");
        var action = draft.Preview(beforeFight, now, Lang.En, P1Rules.Default).Fight;
        Check(action.Enabled && action.Endpoint == PvePresenter.ResolveEndpoint, "prepared proposal is eligible");
        var readOnly = await left.Exchange(new IslandRequest());
        Check(readOnly.Sequence == stillOwner.Sequence, "draft did not mutate server");
        // A PvE battle through the realm leaves a replayable input (battle-inputs.mjs).
        var fightRequest = new IslandRequest
        {
            Id = Guid.NewGuid().ToString("N"), Uid = views[0].State.Account.Uid, Sequence = views[0].Sequence + 1,
            Endpoint = action.Endpoint, Target = action.TargetId, Payload = action.Payload,
        };
        var fight = await left.Exchange(fightRequest);
        Check(fight.Error == null && fight.Receipt?.Battle != null &&
            fight.Receipt.Battle.Team.SequenceEqual(new[] { selected }), "PvE battle through the realm using the suggested team");
        Check(left.RemoteRealm && right.RemoteRealm, "realm sources");
        // The UI gets credentials from the admitted island connection, not
        // process environment. The two clients can never borrow each other's token.
        Check(left.TrySocial(out var leftUri, out var leftCode) && leftUri == uri && leftCode == a,
            "left social binding");
        Check(right.TrySocial(out var rightUri, out var rightCode) && rightUri == uri && rightCode == b,
            "right social binding");
        using (var noSocial = IslandConnection.ForRealm(origin, a, "ws://invalid.example/"))
            Check(noSocial.RemoteRealm && !noSocial.TrySocial(out _, out _), "invalid social disabled");
        using var first = new RealmSocket(leftUri, leftCode);
        var A = await Wait(first, "auth");
        using var second = new RealmSocket(rightUri, rightCode);
        var B = await Wait(second, "auth");
        string me = A.GetProperty("me").GetString(), peer = B.GetProperty("me").GetString();
        bool Npc(JsonElement actor) => actor.TryGetProperty("npc", out var flag) && flag.GetBoolean();
        Check(B.GetProperty("actors").EnumerateArray().Count(actor => !Npc(actor)) == 2, "nearby real flight markers");
        Check(B.GetProperty("actors").EnumerateArray().Any(Npc) && B.GetProperty("players").GetArrayLength() == 2,
            "NPC marker separate from online roster");
        Check(A.GetProperty("sites").GetArrayLength() == 1 && B.GetProperty("sites").GetArrayLength() == 0,
            "account discoveries remain private");
        Check((await Send(first, "watch", x:31, y:23)).GetProperty("sites").GetArrayLength() == 0,
            "distant island sites filtered");
        var far = await Send(second, "watch", x:31, y:23);
        Check(!far.GetProperty("actors").EnumerateArray().Any(actor => !Npc(actor)), "distant player markers filtered");
        await Send(first, "accept", peer, kind:"error");
        await Send(first, "challenge", peer);
        var result = await Send(second, "accept", me);
        var duel = result.GetProperty("duel");
        Check(duel.GetProperty("rounds").GetArrayLength() > 1, "replay");
        await Send(second, "accept", me, kind:"error");
        var other = (await Send(first, "refresh")).GetProperty("duel");
        Check(other.GetProperty("id").GetString() == duel.GetProperty("id").GetString() &&
            other.GetProperty("win").GetBoolean() != duel.GetProperty("win").GetBoolean(), "mirrored winner");
        Check(A.GetProperty("supportAvailable").GetBoolean(), "opt-in support channel");
        var req = Guid.NewGuid().ToString("N");
        var ticketPayload = JsonSerializer.Serialize(new { op="ticket", id=req, category="progress" });
        Check(first.TrySend(ticketPayload), "send support ticket");
        var ticket = await Wait(first,"ticket");
        string ticketId = ticket.GetProperty("ticketReceipt").GetString();
        Check(Guid.TryParse(ticketId,out _) && ticket.GetProperty("tickets").GetArrayLength()==1,"stored receipt");
        Check(first.TrySend(ticketPayload),"retry support ticket");
        Check((await Wait(first,"ticket")).GetProperty("ticketReceipt").GetString()==ticketId,"idempotent support receipt");
        Check((await Send(second,"refresh")).GetProperty("tickets").GetArrayLength()==0,"support isolation");
        // Config hand-off rides on every state push; mail is opt-in and private.
        var beat = A.GetProperty("config");
        Check(beat.GetProperty("config_version").GetInt32() == 1 &&
            beat.GetProperty("config_sha256").GetString().Length == 64, "config version heartbeat");
        Check(A.GetProperty("mail").GetArrayLength() == 0, "empty private mailbox");
        Check(first.TrySend("{\"op\":\"config\",\"version\":1}"), "report applied config");
        await Wait(first, "config");
        Check(first.TrySend("{\"op\":\"config\",\"version\":99}"), "report unknown config");
        Check((await Wait(first, "config", "error")).GetProperty("code").GetString() == "CONFIG_UPDATE_REQUIRED",
            "unknown config refused");
        var created = await Send(first, "create", name:"Mây Cam");
        Check(created.GetProperty("guildLog")[0].GetProperty("action").GetString()=="create","guild create event");
        var guild = created.GetProperty("guildId").GetString();
        var joinLog=await Send(second,"join",guild);
        Check(joinLog.GetProperty("guildLog").GetArrayLength()==1 && joinLog.GetProperty("guildLog")[0].GetProperty("action").GetString()=="join","guild log starts at admission");
        Check(created.GetProperty("governance").GetProperty("rank").GetInt32()==5 &&
            joinLog.GetProperty("governance").GetProperty("rank").GetInt32()==1,"server-owned ranks");
        await Task.Delay(750); // Allow the existing command-rate budget to refill.
        var rankPayload=JsonSerializer.Serialize(new {op="set_rank", requestId=Guid.NewGuid().ToString("N"), id=peer, rank=4});
        Check(first.TrySend(rankPayload),"promote officer");
        var promoted=await Wait(first,"set_rank");
        Check(promoted.GetProperty("governanceAudit")[0].GetProperty("action").GetString()=="set_rank","governance audit");
        Check(first.TrySend(rankPayload),"retry promotion");
        Check((await Wait(first,"set_rank")).GetProperty("governanceAudit").GetArrayLength()==1,"promotion replay");
        var officer=await Send(second,"refresh");
        Check(officer.GetProperty("governance").GetProperty("rank").GetInt32()==4 &&
            officer.GetProperty("governance").GetProperty("probationUntil").GetInt64()>officer.GetProperty("now").GetInt64(),"officer probation");
        await Task.Delay(500);
        await Send(first, "chat", text:"Xin chào!");
        var raid = await Send(first, "rally");
        var joined = await Send(second, "support", raid.GetProperty("rally").GetProperty("id").GetString());
        Check(joined.GetProperty("rally").GetProperty("count").GetInt32() == 2 &&
            joined.GetProperty("chat").GetArrayLength() == 1, "guild raid and chat");
        var message = joined.GetProperty("chat")[0];
        await Send(second, "report", message.GetProperty("id").GetString());
        var muted = await Send(second, "block", me);
        Check(muted.GetProperty("chat").GetArrayLength()==0 &&
            muted.GetProperty("blocked")[0].GetString()==me,"server chat mute");
        var unmuted = await Send(second, "unblock", me);
        Check(unmuted.GetProperty("chat").GetArrayLength()==1,"server chat unmute");
        first.Dispose();
        await Task.Delay(350);
        using var resumed = new RealmSocket(leftUri, leftCode);
        var restored = await Wait(resumed, "auth");
        Check(restored.GetProperty("tickets")[0].GetProperty("id").GetString()==ticketId,"support survives reconnect");
        Check(restored.GetProperty("guildId").GetString() == guild &&
            restored.GetProperty("duel").GetProperty("id").GetString() == duel.GetProperty("id").GetString(),
            "recovered after disconnection");
        Check(restored.GetProperty("governance").GetProperty("rank").GetInt32()==5,"leadership survives reconnect");
        // Simulate reconnect after a committed response was lost to the game.
        // The client refuses an unresolved command on a new room until a read.
        left.Dispose();
        Check(!left.TrySocial(out _, out _), "closed connection cannot issue social credentials");
        using var recovered = IslandConnection.ForRealm(origin, a, config["social"]);
        Check((await recovered.Exchange(fightRequest)).Error == "DISCONNECTED", "no write before sync");
        IslandReply checkpoint = null;
        for (int i = 0; i < 15; i++)
        {
            await Task.Delay(200);
            checkpoint = await recovered.Exchange(new IslandRequest());
            if (checkpoint.Error == null) break;
            Check(checkpoint.Error == "SESSION_IN_USE", "old reservation may still drain, never take over");
        }
        Check(checkpoint?.Error == null && checkpoint?.State?.Account?.Uid == fightRequest.Uid &&
            checkpoint.Sequence == fight.Sequence, "restored exact committed checkpoint");
        var replay = await recovered.Exchange(fightRequest);
        Check(replay.Error == null && replay.Sequence == fight.Sequence &&
            replay.Receipt?.RequestId == fightRequest.Id && replay.Receipt.Battle != null,
            "same pending request returns original battle receipt");
        Console.WriteLine("PASS invited Realm source shares only its own social credential and resumes same UID/receipt");
        Console.WriteLine("Realm journey passed");
    }
}
