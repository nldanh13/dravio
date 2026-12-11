using System;
using Dravio.Core.Network;

namespace Dravio.Domain.Fixtures
{
    public interface IAndroidAuthoritativeTransportFactory
    {
        // The approved provider must verify Auth UID, explicitly provision the
        // account vault, then build SessionBarrier(new EncryptedPendingStore(
        // vault, vault, strictCodecValidator)). It owns vault disposal on success.
        // No fixture login, implicit key replacement, or plaintext fallback.
        IAuthoritativeCommandTransport Create(AndroidTransportConfiguration configuration, IAndroidPendingVault vault);
    }

    public static class AndroidTransportSelection
    {
        public static IAuthoritativeCommandTransport Create(AndroidTransportConfiguration configuration,
            IAndroidAuthoritativeTransportFactory factory,
            Func<AndroidTransportConfiguration, IAndroidPendingVault> createVault)
        {
            // Do not open a vault or initiate Auth until a separate approved
            // Android profile and provider exist.
            if (configuration == null || factory == null || createVault == null)
                throw new InvalidOperationException("Android server/provider not approved");
            var vault = createVault(configuration);
            if (vault == null) throw new InvalidOperationException("Android secure vault unavailable");
            try
            {
                var transport = factory.Create(configuration, vault);
                if (transport == null || transport is IDemoCommandTransport || transport is ILocalTutorialCommandTransport)
                {
                    transport?.Dispose();
                    throw new InvalidOperationException("Invalid Android transport");
                }
                return transport;
            }
            catch
            {
                vault.Dispose();
                throw;
            }
        }
    }
}
