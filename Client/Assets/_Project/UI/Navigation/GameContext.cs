using Dravio.Core;
using Dravio.Domain.State;
using Dravio.UI.Media;

namespace Dravio.UI.Navigation
{
    /// <summary>Phụ thuộc dùng chung cho view. Bootstrap dựng một lần (CLIENT_ARCHITECTURE §2 Core/DI).</summary>
    public sealed class GameContext
    {
        // Legacy demo only. Local slice must not fabricate fields to populate it.
        public IslandState State;
        public Dravio.Core.Network.GameState GameState;
        public IClock Clock;
        public P1Rules Rules;
        public CommandBus Bus;
        public AuthoritativeStartup Startup;
        public UiRoot Root;
        public PortraitService Portraits;
        /// <summary>UID hiện tại, dùng làm tiền tố cho cài đặt cục bộ theo người chơi.</summary>
        public string Uid;

        public long Now => Clock.NowSeconds;
#if UNITY_EDITOR
        // Set only by the dedicated breeding and growth playtests. The clock jump
        // cannot resolve a pending confirmation or claim an incubated egg.
        public bool BreedingDemo;
        bool CanAdvanceDemo =>
            BreedingDemo && GameState == null && State != null && State.Online && !State.Syncing &&
            State.Pending.Count == 0 && Clock is ServerSyncedClock && Bus != null;

        public bool CanSkipDemoJob(string id) => CanAdvanceDemo &&
            !string.IsNullOrEmpty(id) && State.Jobs.Exists(j => j.Id == id && j.EndAt > Now &&
                (j.Kind == JobKind.Breed || j.Kind == JobKind.Incubate));

        public void SkipDemoJob(string id)
        {
            if (CanSkipDemoJob(id)) Bus.AdvanceDemoJob(this, id);
        }

        public long DemoGrowthDeadline(string id)
        {
            if (!CanAdvanceDemo || State.Jobs.Count != 0 || string.IsNullOrEmpty(id)) return 0;
            var d = State.Dragon(id);
            if (d == null || d.Evolving || (d.Task != null && d.Task.EndAt > Now)) return 0;
            long end = DemoGrowth.NextAt(d);
            return end > Now ? end : 0;
        }

        public void SkipDemoGrowth(string id, long deadline)
        {
            if (deadline > 0 && deadline == DemoGrowthDeadline(id))
                Bus.AdvanceDemoGrowth(this, id, deadline);
        }

        // Only after every job has been settled. The clock moves to a recorded
        // cooldown, never to a timestamp entered by the player.
        public long DemoRestDeadline
        {
            get
            {
                if (!CanAdvanceDemo || State.Jobs.Count != 0) return 0;
                long end = 0;
                foreach (var d in State.Dragons)
                    if (d.BreedReadyAt > end) end = d.BreedReadyAt;
                return end > Now ? end : 0;
            }
        }
#endif
        /// <summary>Đầu phiên (giây unix), đặt ở lần HUD đầu tiên; thẻ nhắc liên kết không hiện trong 60 giây đầu.</summary>
        public long SessionStart = -1;
        /// <summary>Kết quả trận gần nhất (biên nhận battle.resolve) cho battle_replay và "⟲ Xem lại".</summary>
        public Dravio.Domain.Presenters.BattleOutcome LastBattle;
    }
}
