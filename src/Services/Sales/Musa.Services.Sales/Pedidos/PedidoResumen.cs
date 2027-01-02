namespace Musa.Services.Sales;

/// <summary>Una fila de la lista de pedidos: sin líneas, notas ni dirección, que están en el detalle.</summary>
public record PedidoResumen(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status, decimal Total,
    string? TrackingNumber);
