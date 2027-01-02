using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

// Dominio de Sales (paso 6.2): reglas PURAS, sin base de datos, sin RabbitMQ y sin HTTP (estación 6, sección 1).

public static class ReglasDePedido
{
    public const int LargoNotas = 1000;

    /// <summary>
    /// R-mostrador-o-en-linea (D15): sucursal y empleado, los dos o ninguno; sin sucursal (en línea), dirección completa;
    /// una dirección, si viene, completa. Y las líneas: al menos una, cantidad &gt; 0, un producto una sola vez.
    /// </summary>
    public static Dictionary<string, string[]> Validar(NuevoPedido p)
    {
        var e = new Dictionary<string, string[]>();
        if (p.CustomerId <= 0) e["CustomerId"] = ["El cliente es obligatorio."];
        if (p.BranchId.HasValue != p.EmployeeId.HasValue)
            e["BranchId"] = ["Un pedido de mostrador lleva sucursal Y empleado; uno en línea, ninguno de los dos."];
        bool direccionCompleta = p.Delivery is { } d && !string.IsNullOrWhiteSpace(d.Street) && !string.IsNullOrWhiteSpace(d.City)
                                 && !string.IsNullOrWhiteSpace(d.Country);
        if (p.Delivery is not null && !direccionCompleta) e["Delivery"] = ["La dirección de envío va completa: calle, ciudad y país."];
        else if (p.BranchId is null && !direccionCompleta) e["Delivery"] = ["Un pedido en línea lleva la dirección de envío completa."];
        if (p.Lines is null || p.Lines.Count == 0) e["Lines"] = ["Un pedido tiene al menos una línea."];
        else
        {
            if (p.Lines.Any(l => l.Quantity <= 0)) e["Lines.Quantity"] = ["La cantidad de cada línea es mayor que 0."];
            if (p.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1)) e["Lines.ProductId"] = ["Un producto aparece una sola vez por pedido."];
        }
        if (p.Notes is { Length: > LargoNotas }) e["Notes"] = [$"Las notas tienen como máximo {LargoNotas} caracteres."];
        return e;
    }

    /// <summary>R-total-suma-lineas (D16): el total de un pedido nuevo es la suma de sus líneas; nunca lo manda el cliente.</summary>
    public static decimal Total(IEnumerable<Linea> lineas) => lineas.Sum(l => l.Quantity * l.UnitPrice);

    /// <summary>
    /// A-idempotency-key-24h: una clave vale 24 h. Después, la misma clave crea un pedido nuevo.
    /// </summary>
    public static bool ClaveVigente(DateTime creadaUtc, DateTime ahoraUtc) => ahoraUtc - creadaUtc < TimeSpan.FromHours(24);

    /// <summary>R-estados-en-orden (D14, spec §4): la tabla de transiciones. Lo que no está aquí, es 409.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Transiciones = new Dictionary<string, string[]>
    {
        [Estado.Created] = [Estado.Paid, Estado.Cancelled, Estado.Failed],
        [Estado.Paid] = [Estado.Dispatched, Estado.Cancelled],
        [Estado.Dispatched] = [Estado.Completed],
        [Estado.Completed] = [], [Estado.Cancelled] = [], [Estado.Failed] = []
    };

    public static bool PuedePasar(string desde, string hacia) => Transiciones.TryGetValue(desde, out var a) && a.Contains(hacia);
}
