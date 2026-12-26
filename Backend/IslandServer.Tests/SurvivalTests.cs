using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;

namespace WingsToLight.IslandServer.Tests;

// Exercise the same projected snapshots and server clock the player sees.
internal static class SurvivalTests
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Island core: " + message);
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
        long now = 1800000000;
        string directory = Path.Combine(root, "Lõi Đảo");
        IslandSession session = null;
        IslandReply reply = null;
        var read = new IslandRequest();
        void Reopen(bool enabled)
        {
            session?.Dispose();
            session = new IslandSession(directory, () => now, expeditions: true, survival: enabled);
            reply = session.Handle(read);
            Require(View(reply).Core.Enabled == enabled, "server feature flag");
        }
        void Advance(long at)
        {
            Require(at >= now, "monotonic time");
            now = at;
            reply = session.Handle(read);
        }
        IslandRequest Send(string endpoint, string payload = null, string error = null, string target = null)
        {
            var q = new IslandRequest
            {
                Id = Guid.NewGuid().ToString("N"), Uid = reply.State.Account.Uid, Sequence = reply.Sequence + 1,
                Endpoint = endpoint, Payload = payload, Target = target
            };
            reply = session.Handle(q);
            Require(reply.Receipt?.Accepted == (error == null) && reply.Receipt.ErrorCode == error,
                $"{endpoint} expected {error ?? "success"}, got {reply.Receipt?.ErrorCode}");
            return q;
        }
        CorePhase Phase()
        {
            var view = View(reply);
            return view.Core.Phase(view, now);
        }

        try
        {
            Reopen(true);
            Require(Phase() == CorePhase.Dormant, "sleeping core");
            Send("core.tend", "dragon_id=", "FEATURE_LOCKED");
            foreach (var step in TutorialPresenter.Steps)
            {
                var prompt = TutorialPresenter.Current(reply.State, now, 15, Lang.Vi, P1Rules.Default);
                if (prompt.SecondsLeft > 0) Advance(now + prompt.SecondsLeft);
                if (step.Endpoint == LeaderCreatePresenter.Endpoint)
                    Send(step.Endpoint, "template=m&name=Phi Long");
                else Send(step.Endpoint, prompt.Payload, target: prompt.TargetId);
                if (step.Endpoint == "tutorial.hatch_complete")
                    Require(Phase() == CorePhase.Awakening, "awakening after hatch");
                if (step.Endpoint == "tutorial.feed")
                    Require(Phase() == CorePhase.Calm, "first feed lights the island");
            }
            Require(IslandSnapshotCodec.Encode(reply.State)[4] == 2, "v2 until first action");
            Reopen(false);
            Send("core.tend", "dragon_id=", "FEATURE_LOCKED");
            Reopen(true);
            Send(BuildingPresenter.UpgradeEndpoint, target: "B_HQ");
            long upgraded = reply.Receipt.StartedJob.EndAt;
            Send("core.tend", "dragon_id=", "BUSY");
            Advance(upgraded);
            string first = reply.State.Dragons.Single().Id;
            if (reply.State.Dragon(first).Age == AgeStage.Baby)
                Send("core.tend", "dragon_id=" + first, "DRAGON_INELIGIBLE");
            Send("core.tend", "dragon_id=&seconds=0", "TARGET_INVALID");
            Send("core.tend", "dragon_id=not_owned", "TARGET_INVALID");
            Send("core.tend", "dragon_id=");
            var c = View(reply).Core;
            Require(c.TendEndsAt == now + 30 && c.StormAt == now + 45 && c.EndsAt == now + 165 &&
                c.StageId == "PVE_001" && Phase() == CorePhase.Tending, "leader timeline");
            Require(IslandSnapshotCodec.Encode(reply.State)[4] == 4, "v4 from v2");
            string old = "storm_at=" + c.StormAt;
            Advance(c.TendEndsAt);
            Require(Phase() == CorePhase.Warning && reply.State.Core.Tended == 1, "warning");
            Send("core.shelter", old, "PREVIEW_EXPIRED");
            long revision = reply.State.Revision;
            Advance(c.StormAt);
            Require(Phase() == CorePhase.Storm && reply.State.Revision > revision, "push on storm onset");
            Send("core.shelter", old);
            Require(Phase() == CorePhase.Recovery && reply.State.Core.Sheltered == 1 &&
                reply.State.Core.LastResult == "sheltered" && reply.State.Core.NextAt == now + 60, "shelter");
            Send("core.tend", "dragon_id=", "BUSY");
            Advance(now + 60);
            Require(Phase() == CorePhase.Calm, "recovered");
            var starter = reply.State.Dragon(first);
            if (starter.Age == AgeStage.Baby) Advance(DemoGrowth.NextAt(starter));
            Send("core.tend", IslandCorePresenter.Payload(View(reply), now, "core.tend", first, null));
            Advance(reply.State.Core.StormAt);
            Send("core.defend", IslandCorePresenter.Payload(View(reply), now, "core.defend", null, new[] { first }));
            Require(View(reply).Core.LastBattle?.Team.Single() == first, "new island starter can defend alone");
            Advance(reply.State.Core.NextAt);
            Send("core.tend", "dragon_id=");
            c = View(reply).Core;
            Advance(c.EndsAt);
            Send("core.shelter", "storm_at=" + c.StormAt, "PREVIEW_EXPIRED");
            Require(Phase() == CorePhase.Recovery && reply.State.Core.Missed == 1 &&
                reply.State.Core.NextAt == c.EndsAt + IslandCoreState.RecoverySeconds, "expiry boundary");

            // Migrate an expedition save with a real reserved dragon, then
            // keep the world and the defense timers running independently.
            directory = Path.Combine(root, "Bão băng");
            Reopen(false);
            var s = reply.State;
            s.Account.TutorialDone = true;
            s.Account.HqLevel = 3;
            s.Dragons.AddRange(FakeIsland.CreateBreeding(now).Dragons.Take(6));
            foreach (var d in s.Dragons)
            {
                d.Age = AgeStage.Adult;
                d.Evolving = false;
                d.Task = null;
                d.Satiety = d.Health = d.Energy = 100;
            }
            string scout = s.Dragons[0].Id, tender = s.Dragons[1].Id;
            string team = string.Join(",", s.Dragons.Skip(1).Select(d => d.Id));
            Send("mission.preview", $"poi_id=POI_001&dragon_ids={scout}&mission_type=scout");
            Send("mission.start", "preview_id=" + s.World.Preview.Id);
            Require(IslandSnapshotCodec.Encode(s)[4] == 3, "v3 before tending");
            Reopen(true);
            Send("core.tend", "dragon_id=" + scout, "DRAGON_INELIGIBLE");
            Send("core.tend", "dragon_id=" + tender);
            Reopen(true);
            s = reply.State;
            c = s.Core;
            Require(c.TendEndsAt == now + 15 && c.TenderId == tender && s.Dragon(tender).Task.Kind == "core" &&
                s.World.Missions.Count == 1 && IslandSnapshotCodec.Encode(s)[4] == 4, "v4 retains trip + assignment");
            var bad = View(reply);
            bad.Dragon(tender).Task = null;
            try { IslandSnapshotCodec.Encode(bad); throw new Exception("orphan task accepted"); }
            catch (InvalidDataException) { }
            Send("core.tend", "dragon_id=", "BUSY");
            Send(BuildingPresenter.UpgradeEndpoint, error: "BUSY", target: "B_HQ");
            Send("UI_dragon_profile_feed", error: "BUSY", target: tender);
            Send(SkillsPresenter.UpgradeEndpoint, "dragon_id=" + tender, "BUSY", tender);
            Send(GearPresenter.UnequipEndpoint, "dragon_id=" + tender, "BUSY");
            Require(!Expeditions.Eligible(s.Dragon(tender), now) &&
                DragonPresenter.RosterBlock(s, s.Dragon(tender), now) == "DRAGON_BUSY", "dragon reserved");
            Advance(c.TendEndsAt);
            Require(s.Dragon(tender).Task == null && c.Tended == 1 && c.TenderId == null, "released");
            string order = "storm_at=" + c.StormAt + "&dragon_ids=";
            Advance(c.StormAt);
            Send("core.shelter", old, "PREVIEW_EXPIRED");
            Send("core.defend", order, "TARGET_INVALID");
            Send("core.defend", order + scout, "DRAGON_INELIGIBLE");
            Send("core.defend", order + tender + "," + tender, "TARGET_INVALID");
            Send("core.defend", order + team + "," + scout, "TARGET_INVALID");
            Send("core.defend", order + tender + "&win=true", "TARGET_INVALID");
            var wallet = s.Balances.ToArray();
            var request = Send("core.defend", order + team);
            var client = View(reply);
            var battle = client.Core.LastBattle;
            string match = client.Core.LastId;
            Require(battle?.Team.Count == 5 && battle.Log.Count > 0 && DemoReplay.Playback(battle, P1Rules.Default) != null &&
                match != request.Id && c.LastAt == now && c.LastResult == (battle.Win ? "won" : "lost") &&
                c.Defended == (battle.Win ? 1 : 0), "five-dragon practice replay");
            Require(s.Balances.SequenceEqual(wallet) && s.Pve.FirstWins.Count == 0 && s.Pve.History.Count == 0 &&
                s.Pve.RepeatUsed == 0 && reply.Receipt.Battle == null, "practice isolated from campaign");
            var poll = View(session.Handle(read));
            Require(poll.Core.LastBattle == null, "heartbeat omits replay");
            IslandSnapshotCodec.CopyInto(client, poll);
            Require(client.Core.LastBattle == battle, "heartbeat retains matching replay");
            var other = View(session.Handle(read));
            other.Account.Uid = "other";
            IslandSnapshotCodec.RetainFlightReplay(other, client);
            Require(other.Core.LastBattle == null, "never transfer between profiles");
            Reopen(true);
            Require(View(reply).Core.LastBattle?.Log.Count == battle.Log.Count, "replay on restart");
            reply = session.Handle(request);
            Require(reply.Receipt.Accepted && View(reply).Core.LastId == match && View(reply).Core.LastBattle != null,
                "duplicate command preserves defense and replay");
            Send("core.defend", order + team, "PREVIEW_EXPIRED");
            Advance(reply.State.Core.NextAt);
            Send("core.tend", "dragon_id=" + tender);
            Require(reply.State.Core.StageId == (battle.Win ? "PVE_002" : "PVE_001"), "wave progression");
            now += 3 * 86400;
            Reopen(false);
            s = reply.State;
            Require(s.Core.Tended == 2 && s.Core.Missed == 1 && s.Core.LastResult == "missed" && s.Core.NextAt == 0 &&
                s.Core.LastId == match && s.Dragon(tender).Task == null && s.Dragon(scout).Task == null &&
                reply.FinishedWhileAway == 2 && s.Balances.SequenceEqual(wallet), "offline timers with feature disabled");
            Reopen(true);
            Require(Phase() == CorePhase.Calm && reply.State.Core.Missed == 1 && View(reply).Core.LastBattle != null,
                "no recurring penalties, previous replay retained");
            Console.WriteLine("PASS island core: awakening, tending, storm, shelter, 5-dragon defense, replay, v2/v3 saves and offline recovery");
        }
        finally { session?.Dispose(); }
    }
}
