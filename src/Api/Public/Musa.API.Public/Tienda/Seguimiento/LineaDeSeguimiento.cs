using System.Text.Json;
using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

public record LineaDeSeguimiento(string Code, string Name, int Quantity, decimal UnitPrice);
