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

public record PedidoRespuesta(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status,
    decimal Total, string? Notes, Entrega? Delivery, List<Linea> Lines, string? TrackingNumber, string? Reason = null)
{
    public static PedidoRespuesta De(Order o) => new(o.OrderId, o.CustomerId, o.BranchId, o.EmployeeId, o.OrderDate, o.Status,
        o.Total, o.Notes, o.Delivery, o.Lines, o.TrackingNumber, o.Reason);
}
