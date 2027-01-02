namespace Musa.Shared.Discovery;

public interface IServiceDiscovery
{
    Task<string> GetFullAddress(string serviceKey, CancellationToken cancellationToken = default);
    Task<DiscoveryData> GetDiscoveryData(string serviceKey, CancellationToken cancellationToken = default);
}
