using System;
using Dravio.Core.Network;

namespace Dravio.UI.Navigation
{
    public enum StartupScreen { Boot, Connecting, Blocked, Tutorial, Pve }

    // Shared startup path for restricted real-state views and PlayMode
    // contract mock. Never instantiates IslandState or a fake HUD.
    public sealed class AuthoritativeStartup
    {
        readonly GameContext _ctx;
        bool _begun;
        public AuthoritativeStartup(GameContext ctx)
        {
            if (ctx == null || ctx.GameState == null || ctx.State != null || ctx.Bus == null)
                throw new ArgumentException("Authoritative startup context required");
            _ctx = ctx;
        }
        public StartupScreen Screen
        {
            get
            {
                if (!_begun) return StartupScreen.Boot;
                if (_ctx.Bus.LocalBusy) return StartupScreen.Connecting;
                var state = _ctx.GameState;
                if (!state.HasSnapshot || state.TakeoverRequired || state.CanRecoverTakeover || state.StorageBlocked)
                    return StartupScreen.Blocked;
                if (!state.Snapshot.ServerReady) return StartupScreen.Connecting;
                if (state.StepCount < 11) return StartupScreen.Tutorial;
                return _ctx.Bus.BattleAvailable ? StartupScreen.Pve : StartupScreen.Blocked;
            }
        }
        public bool Begin()
        {
            if (_begun) return false;
            _begun = true;
            return _ctx.Bus.LocalAction(LocalOperation.Connect);
        }
        public bool NextTutorial()
        {
            if (Screen != StartupScreen.Tutorial || !_ctx.GameState.CanWrite) return false;
            return _ctx.Bus.Send(_ctx.GameState.NextEndpoint, null, "tutorial");
        }
        // The island has an explicit selected instance. The adapter still builds
        // canonical payloads from its own checkpoint; no client ID injection.
        public bool NextIslandTutorial(SliceSnapshot shown, string kind, string id)
        {
            if (!_ctx.Bus.TutorialAvailable || _ctx.Bus.LocalBusy ||
                Dravio.Domain.Presenters.AuthoritativeIslandProjection.PresentedAction(_ctx.GameState, shown, kind, id) !=
                    Dravio.Domain.Presenters.IslandActionBlock.None) return false;
            return NextTutorial();
        }
        public bool Battle(BattleSelection selection) => Screen == StartupScreen.Pve && _ctx.Bus.SendBattle(selection);
    }
}
