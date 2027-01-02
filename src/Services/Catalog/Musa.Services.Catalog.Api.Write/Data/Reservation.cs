using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Catalog.Data;

public class Reservation
{
    public int OrderId { get; set; }
    public string Status { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
}
