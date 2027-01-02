namespace Musa.Services.Catalog.Domain;

// Reservas de stock (paso 4.3, D5): la parte pura. La atomicidad la garantiza la base (un UPDATE condicional por línea, en
// una transacción); aquí, lo que se decide sin base: si la petición es válida y si una reserva venció.

public static class ReglasDeReserva
{
    public static Dictionary<string, string[]> Validar(ReservationRequest r)
    {
        var e = new Dictionary<string, string[]>();
        if (r.OrderId <= 0) e["OrderId"] = ["El pedido es obligatorio."];
        if (r.Lines is null || r.Lines.Count == 0) e["Lines"] = ["Una reserva tiene al menos una línea."];
        else
        {
            if (r.Lines.Any(l => l.Quantity <= 0)) e["Lines.Quantity"] = ["La cantidad de cada línea es mayor que 0."];
            if (r.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1)) e["Lines.ProductId"] = ["Un producto aparece una sola vez por reserva."];
        }
        return e;
    }

    /// <summary>Regla R-reserva-vence: una reserva pendiente vence cuando pasa su plazo (15 minutos por defecto).</summary>
    public static bool Vencida(string status, DateTime expiresUtc, DateTime ahoraUtc) =>
        status == Estados.Pending && ahoraUtc >= expiresUtc;

    /// <summary>
    /// A-reserva-vence-al-confirmar: qué hace Catalog con un OrderCreated cuya reserva NO estaba pendiente (la confirmación
    /// condicional no la tomó). Confirmada → nada; liberada (el pedido se canceló antes) → nada; vencida o inexistente →
    /// reservar de nuevo, y si no hay stock, ReservationLost. Nunca una pieza vendida y devuelta a la vez.
    /// </summary>
    public static string AlConfirmar(string? status) => status switch
    {
        Estados.Confirmed => "YaConfirmada",
        Estados.Released => "Liberada",
        _ => "Rehacer"   // Expired, o la reserva no existe
    };

    /// <summary>Se puede liberar mientras retiene stock: pendiente o confirmada (cancelar un pedido devuelve el stock).</summary>
    public static bool RetieneStock(string status) => status is Estados.Pending or Estados.Confirmed;
}
