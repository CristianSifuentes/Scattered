using System.Text.Json;
using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

/// <summary>Lo que ve quien tiene el enlace: ni el correo ni la calle, porque un enlace se puede reenviar.</summary>
public record PedidoSeguido(int OrderId, DateTime OrderDate, string Status, decimal Total, string City, string Country, string? TrackingNumber,
    List<LineaDeSeguimiento> Lines);
