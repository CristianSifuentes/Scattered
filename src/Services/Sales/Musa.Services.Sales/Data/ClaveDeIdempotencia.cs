using Microsoft.EntityFrameworkCore;
using Musa.Services.Sales.Copias;

namespace Musa.Services.Sales;

public class ClaveDeIdempotencia
{
    public string IdempotencyKey { get; set; } = "";
    public int OrderId { get; set; }
    public DateTime CreatedUtc { get; set; }
}
