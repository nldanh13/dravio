using Dravio.Core;
using Dravio.Domain.State;
using Dravio.UI.Media;

namespace Dravio.UI.Navigation
{
    /// <summary>Phụ thuộc dùng chung cho view. Bootstrap dựng một lần (CLIENT_ARCHITECTURE §2 Core/DI).</summary>
    public sealed class GameContext
    {
        public IslandState State;
        public IClock Clock;
        public P1Rules Rules;
        public CommandBus Bus;
        public UiRoot Root;
        public PortraitService Portraits;
        /// <summary>UID hiện tại, dùng làm tiền tố cho cài đặt cục bộ theo người chơi.</summary>
        public string Uid;

        public long Now => Clock.NowSeconds;
    }
}
