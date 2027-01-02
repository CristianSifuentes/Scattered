using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

/// <summary>Resultado de reservar: Creada (201), Existente (200, idempotente), SinStock (409) o Invalida (400).</summary>
public record ResultadoDeReserva(string Tipo, ReservaHecha? Reserva = null, string? Detalle = null,
    Dictionary<string, string[]>? Errores = null);
