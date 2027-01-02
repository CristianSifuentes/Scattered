namespace Musa.Services.Catalog;

/// <summary>Resultado de reservar: Creada (201), Existente (200, idempotente), SinStock (409) o Invalida (400).</summary>
public record ResultadoDeReserva(string Tipo, ReservaHecha? Reserva = null, string? Detalle = null,
    Dictionary<string, string[]>? Errores = null);
