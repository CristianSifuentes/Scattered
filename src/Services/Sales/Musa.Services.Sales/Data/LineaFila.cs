using Microsoft.EntityFrameworkCore;
using Musa.Services.Sales.Copias;

namespace Musa.Services.Sales;

public class LineaFila
{
    public int OrderLineId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
