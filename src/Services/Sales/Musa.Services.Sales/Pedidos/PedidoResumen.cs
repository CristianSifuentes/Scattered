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

/// <summary>Una fila de la lista de pedidos: sin líneas, notas ni dirección, que están en el detalle.</summary>
public record PedidoResumen(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status, decimal Total,
    string? TrackingNumber);
