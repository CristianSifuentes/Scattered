using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Catalog.Data;

/// <summary>Un ajuste manual aceptado, con su motivo (D33). Solo se agrega: no se edita ni se borra.</summary>
public class StockAdjustmentEntry
{
    public int StockAdjustmentId { get; set; }
    public int ProductId { get; set; }
    public int Delta { get; set; }
    public int OldStock { get; set; }
    public int NewStock { get; set; }
    public string Reason { get; set; } = null!;
    public DateTime CreatedUtc { get; set; }
}
