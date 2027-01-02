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

public static class PedidosEndpoints
{
    public static void MapPedidos(this WebApplication app)
    {
        // La clave se declara como parámetro de cabecera para que Swagger la muestre y se pueda probar desde ahí; el
        // comportamiento es el de antes: sin clave, 400.
        app.MapPost("/api/sales/orders", ([Microsoft.AspNetCore.Mvc.FromHeader(Name = "Idempotency-Key")] string? clave, NuevoPedido pedido,
                ServicioDePedidos servicio, CancellationToken ct) => servicio.Crear(clave, pedido, ct));

        app.MapPost("/api/sales/orders/{id:int}/pay", (int id, CambiosDeEstado c, CancellationToken ct) => c.Pagar(id, ct));
        app.MapPost("/api/sales/orders/{id:int}/dispatch", (int id, Despacho d, CambiosDeEstado c, CancellationToken ct) => c.Despachar(id, d, ct));
        app.MapPost("/api/sales/orders/{id:int}/complete", (int id, CambiosDeEstado c, CancellationToken ct) => c.Completar(id, ct));
        app.MapPost("/api/sales/orders/{id:int}/cancel", (int id, Cancelacion? body, CambiosDeEstado c, CancellationToken ct) =>
            c.Cancelar(id, body ?? new Cancelacion(null), ct));

        // D30: la lista sale de la proyección (dbo.Orders), que puede ir unos segundos detrás; el detalle, del event store.
        app.MapGet("/api/sales/orders", async (int? page, int? pageSize, string? status, int? customerId, int? branchId, DateOnly? from,
            DateOnly? to, int[] productId, SalesDb db, CancellationToken ct) =>
        {
            Paginado pagina = Paginado.De(page, pageSize);
            var errores = pagina.Validar();
            foreach (var (campo, mensajes) in new FiltroDePedidos(status, from, to).Validar()) errores[campo] = mensajes;
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            IQueryable<PedidoFila> q = db.Orders.AsNoTracking();
            if (status is not null) q = q.Where(o => o.Status == status);
            if (customerId is not null) q = q.Where(o => o.CustomerId == customerId);
            if (branchId is not null) q = q.Where(o => o.BranchId == branchId);
            if (from is { } desde) { DateTime inicio = desde.ToDateTime(TimeOnly.MinValue); q = q.Where(o => o.OrderDate >= inicio); }
            if (to is { } hasta) { DateTime fin = hasta.ToDateTime(TimeOnly.MaxValue); q = q.Where(o => o.OrderDate <= fin); }
            // Con varios productos, basta con que el pedido lleve uno. Es un EXISTS: el pedido sale una vez aunque lleve dos.
            if (productId.Length > 0) q = q.Where(o => db.OrderLines.Any(l => l.OrderId == o.OrderId && productId.Contains(l.ProductId)));
            int total = await q.CountAsync(ct);
            // El id desempata: sin él, dos pedidos del mismo segundo podrían repetirse o faltar entre páginas.
            var filas = await q.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId).Skip(pagina.Saltar).Take(pagina.PageSize)
                .Select(o => new PedidoResumen(o.OrderId, o.CustomerId, o.BranchId, o.EmployeeId, DateTime.SpecifyKind(o.OrderDate, DateTimeKind.Utc),
                    o.Status, o.Total, o.TrackingNumber)).ToListAsync(ct);
            return Results.Ok(new Pagina<PedidoResumen>(filas, total, pagina.Page, pagina.PageSize));
        });

        app.MapGet("/api/sales/orders/{id:int}", async (int id, IAggregateRepository<Order> pedidos, CancellationToken ct) =>
            await pedidos.GetByIdOrDefaultAsync(IdDePedido.AGuid(id), ct) is { } o
                ? Results.Ok(PedidoRespuesta.De(o))
                : Results.Problem(statusCode: 404, title: $"No existe el pedido {id}"));
    }
}
