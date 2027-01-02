namespace Musa.Services.Catalog;

public class ReservasOptions
{
    /// <summary>Plazo de una reserva sin confirmar (anexo de contratos: 15 minutos).</summary>
    public int ExpiryMinutes { get; set; } = 15;
    /// <summary>Cada cuánto el barrido busca reservas vencidas.</summary>
    public int SweepSeconds { get; set; } = 30;
}
