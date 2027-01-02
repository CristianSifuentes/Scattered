using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

public static class ReservasEndpoints
{
    /// <summary>
    /// POST /api/catalog/reservations y DELETE /api/catalog/reservations/{orderId}: SOLO de servicio a servicio (Sales, en
    /// su saga). Nunca se publican en un gateway (estación 6, sección 2).
    /// </summary>
    public static void MapReservas(this WebApplication app)
    {
        app.MapPost("/api/catalog/reservations", async (ReservationRequest pedido, ServicioDeReservas reservas) =>
            await reservas.Reservar(pedido) switch
            {
                { Tipo: "Creada", Reserva: { } r } => Results.Created($"/api/catalog/reservations/{r.OrderId}", r),
                { Tipo: "Existente", Reserva: { } r } => Results.Ok(r),
                { Tipo: "Invalida", Errores: { } e } => Results.ValidationProblem(e),
                { Detalle: var d } => Results.Problem(statusCode: 409, title: d)
            });

        app.MapDelete("/api/catalog/reservations/{orderId:int}", async (int orderId, ServicioDeReservas reservas) =>
        {
            await reservas.Liberar(orderId, Estados.Released);
            return Results.NoContent();   // liberada, o ya no retenía nada (idempotente)
        });
    }
}
