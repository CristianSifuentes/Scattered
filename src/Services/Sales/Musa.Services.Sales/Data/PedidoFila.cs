using Microsoft.EntityFrameworkCore;
using Musa.Services.Sales.Copias;

namespace Musa.Services.Sales;

/// <summary>dbo.Orders: la proyección con las columnas de SQLDeep (Pedidos) + envío y número de guía.</summary>
public class PedidoFila
{
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public int? BranchId { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public string? Notes { get; set; }
    public string? DeliveryStreet { get; set; }
    public string? DeliveryCity { get; set; }
    public string? DeliveryCountry { get; set; }
    public string? TrackingNumber { get; set; }
}
