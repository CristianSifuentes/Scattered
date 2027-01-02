using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

public class ReservasOptions
{
    /// <summary>Plazo de una reserva sin confirmar (anexo de contratos: 15 minutos).</summary>
    public int ExpiryMinutes { get; set; } = 15;
    /// <summary>Cada cuánto el barrido busca reservas vencidas.</summary>
    public int SweepSeconds { get; set; } = 30;
}
