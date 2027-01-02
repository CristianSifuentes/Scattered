using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>Los filtros de la lista de pedidos (D30). Los días son UTC, como OrderDate, y los dos extremos entran.</summary>
public record FiltroDePedidos(string? Status, DateOnly? From, DateOnly? To)
{
    public Dictionary<string, string[]> Validar()
    {
        var e = new Dictionary<string, string[]>();
        if (Status is not null && !ReglasDePedido.Transiciones.ContainsKey(Status))
            e["Status"] = [$"El estado es uno de: {string.Join(", ", ReglasDePedido.Transiciones.Keys)}."];
        if (From > To) e["From"] = ["La fecha inicial no puede ser posterior a la final."];
        return e;
    }
}
