using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

/// <summary>
/// Catalog escucha a Sales (paso 6.4, cola catalog-sales con inbox en musa_catalog): OrderCreated confirma la reserva;
/// OrderCancelled y OrderFailed la liberan (la compensación de la saga, decidida por evento: estación 6, sección 2).
/// El registro de handlers lo crea una vez: abre un scope por mensaje.
/// </summary>
public class EventosDeVentas(IServiceScopeFactory scopes) :
    IIntegrationMessageHandler<Musa.Contracts.Sales.OrderCreated>, IIntegrationMessageHandler<Musa.Contracts.Sales.OrderCancelled>,
    IIntegrationMessageHandler<Musa.Contracts.Sales.OrderFailed>
{
    // SAGA, paso 3: aquí Catalog se entera por RabbitMQ de que el pedido se creó, y confirma la reserva
    public async Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderCreated> m, CancellationToken ct = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        string resultado = await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().Confirmar(m.Content.OrderId,
            m.Content.Lines.Select(l => new ServicioDeReservas.LineaAConfirmar(l.ProductId, l.Quantity)).ToList());
        if (resultado is not "Confirmada") Console.Error.WriteLine($"[reservas] pedido {m.Content.OrderId}: {resultado}");
    }

    // SAGA, compensación: aquí Catalog se entera por RabbitMQ de que el pedido se canceló o falló, y devuelve el stock
    public Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderCancelled> m, CancellationToken ct = default) => Liberar(m.Content.OrderId);
    public Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderFailed> m, CancellationToken ct = default) => Liberar(m.Content.OrderId);

    private async Task Liberar(int orderId)
    {
        using IServiceScope scope = scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().Liberar(orderId, Estados.Released);
    }
}
