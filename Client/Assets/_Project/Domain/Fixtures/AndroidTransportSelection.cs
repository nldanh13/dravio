using System;
using Dravio.Core.Network;

namespace Dravio.Domain.Fixtures
{
    public interface IAndroidAuthoritativeTransportFactory
    {
        // Implement with the approved Android Auth + HTTP client, verified
        // read codec, SessionBarrier and the account-scoped pending vault.
        // An Editor fixture or demo implementation is not a valid provider.
        IAuthoritativeCommandTransport Create(AndroidTransportConfiguration configuration);
    }

    public static class AndroidTransportSelection
    {
        public static IAuthoritativeCommandTransport Create(AndroidTransportConfiguration configuration,
            IAndroidAuthoritativeTransportFactory factory)
        {
            if (configuration == null || factory == null)
                throw new InvalidOperationException("Android server/provider not approved");
            var transport = factory.Create(configuration);
            if (transport == null || transport is IDemoCommandTransport || transport is ILocalTutorialCommandTransport)
            {
                transport?.Dispose();
                throw new InvalidOperationException("Invalid Android transport");
            }
            return transport;
        }
    }
}
