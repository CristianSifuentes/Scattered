namespace Musa.Services.Catalog.Domain;

public record ReservationRequest(int OrderId, List<ReservationLineRequest> Lines);
