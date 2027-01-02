namespace Musa.Services.Catalog;

public record ReservaHecha(int OrderId, string Status, DateTime ExpiresUtc, IReadOnlyList<LineaReservada> Lines);
