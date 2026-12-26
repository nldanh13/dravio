using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WingsToLight.Core.Network;

namespace WingsToLight.Domain.Fixtures
{
    // Separate capabilities: only the demo interface exposes fake receipt
    // arithmetic/advance. Local transport cannot be used as a demo server.
    public interface ICommandTransport : IDisposable { }
    public interface IDemoCommandTransport : ICommandTransport
    {
        FakeReceipt Resolve(string requestId, string endpoint, string targetId, string payload = null);
        List<FakeCompletion> AdvanceTo(long now);
        void ApplyReceipt(WingsToLight.Domain.State.IslandState state, FakeReceipt receipt);
    }
    public interface IAuthoritativeCommandTransport : ICommandTransport
    {
        Task<LocalTransportFrame> Operate(LocalOperation operation);
        Task<LocalTransportFrame> Submit(string endpoint);
    }

    // Capability of the existing disposable Editor route only, not a grant
    // of general P1 mutations to a future Android service.
    public interface ITutorialCommandTransport : IAuthoritativeCommandTransport { }
    public interface ILocalTutorialCommandTransport : ITutorialCommandTransport { }
    public interface ILocalP1CommandTransport : ILocalTutorialCommandTransport
    {
        Task<LocalTransportFrame> SubmitLocalP1(LocalP1Command command);
    }
}
