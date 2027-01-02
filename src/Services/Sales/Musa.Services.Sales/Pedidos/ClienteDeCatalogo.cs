using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Services.Sales.Domain;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.EventSourcing;
using Contrato = Musa.Contracts.Sales;

namespace Musa.Services.Sales;

/// <summary>
/// La reserva de stock en Catalog (D5): la ÚNICA llamada síncrona del sistema. Topes de la estación 6 (sección 2): 2 s por
/// intento y 2 reintentos con espera creciente. Reservar es idempotente por OrderId en Catalog, así que reintentar es seguro.
/// </summary>
public class ClienteDeCatalogo(IHttpClientFactory http, IServiceDiscovery discovery, ILogger<ClienteDeCatalogo> logger)
{
    public static readonly TimeSpan PorIntento = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan[] Esperas = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)];

    public record LineaReservada(int ProductId, int Quantity, decimal UnitPrice);
    public record Resultado(HttpStatusCode Estado, List<LineaReservada>? Lineas = null, string? Detalle = null);

    public async Task<Resultado> Reservar(int orderId, IEnumerable<LineaPedida> lineas, CancellationToken ct)
    {
        string catalogo = await discovery.GetFullAddress(DiscoveryServices.Microservices.Catalog, ct);
        var cuerpo = new { orderId, lines = lineas.Select(l => new { productId = l.ProductId, quantity = l.Quantity }) };
        for (int intento = 0; ; intento++)
        {
            try
            {
                using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
                tope.CancelAfter(PorIntento);
                using HttpResponseMessage r = await http.CreateClient("catalog").PostAsJsonAsync($"{catalogo}/api/catalog/reservations", cuerpo, tope.Token);
                if (r.IsSuccessStatusCode)
                {
                    JsonElement d = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
                    return new Resultado(HttpStatusCode.Created, d.GetProperty("lines").EnumerateArray()
                        .Select(l => new LineaReservada(l.GetProperty("productId").GetInt32(), l.GetProperty("quantity").GetInt32(),
                            l.GetProperty("unitPrice").GetDecimal())).ToList());
                }
                if (r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
                    return new Resultado(r.StatusCode, Detalle: await Titulo(r, ct));
                logger.LogWarning("Catalog respondió {Estado} al reservar el pedido {OrderId}", r.StatusCode, orderId);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                logger.LogWarning("Catalog no respondió al reservar el pedido {OrderId} (intento {Intento}): {Error}", orderId, intento + 1, ex.Message);
            }
            if (intento == Esperas.Length)
            {
                // D27 (R-reserva-liberada-al-rendirse): sin respuesta o con 5xx no sabemos si Catalog reservó. Si lo hizo tarde,
                // esas unidades quedarían retenidas 15 minutos sin poder venderse; se pide liberarlas antes de responder.
                // Si la liberación también falla, la reserva vence sola, como antes.
                await Liberar(orderId);
                return new Resultado(HttpStatusCode.ServiceUnavailable, Detalle: "Catalog no respondió a la reserva.");
            }
            await Task.Delay(Esperas[intento], ct);
        }
    }

    /// <summary>Compensación de la saga: libera lo reservado. Si falla, la reserva vence sola a los 15 minutos.</summary>
    public async Task Liberar(int orderId)
    {
        try
        {
            using var tope = new CancellationTokenSource(PorIntento);
            string catalogo = await discovery.GetFullAddress(DiscoveryServices.Microservices.Catalog, tope.Token);
            await http.CreateClient("catalog").DeleteAsync($"{catalogo}/api/catalog/reservations/{orderId}", tope.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning("No se pudo liberar la reserva del pedido {OrderId}; vencerá sola: {Error}", orderId, ex.Message);
        }
    }

    private static async Task<string?> Titulo(HttpResponseMessage r, CancellationToken ct)
    {
        try { return (await r.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("title").GetString(); }
        catch { return null; }
    }
}
