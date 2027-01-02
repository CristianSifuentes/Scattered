using System.Text;
using Consul;
using Microsoft.Extensions.Caching.Memory;

namespace Musa.Shared.Discovery;

public record  DiscoveryData(string Server, int Port);
