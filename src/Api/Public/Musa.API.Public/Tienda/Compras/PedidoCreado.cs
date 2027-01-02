using System.Text.Json;
using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

public record PedidoCreado(int OrderId, string Status, decimal Total, string Signature);
