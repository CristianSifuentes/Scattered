using System.Text.Json;
using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

/// <summary>
/// La compra de un invitado en una sola petición (D38): 1) valida; 2) busca al cliente por su correo o lo crea; 3) pide el pedido
/// a Sales, y si aún no conoce al cliente —se entera por un evento— insiste; 4) si el total no es el que vio el comprador, lo
/// cancela y lo dice. Todo se puede repetir con la misma clave sin comprar dos veces.
/// </summary>
public class Compras(Coleccion coleccion, ServiciosDeMusa musa, Seguimiento seguimiento, int tipoDeCliente, ILogger<Compras> logger)
{
    /// <summary>Lo que se espera a que Sales conozca al cliente, y el tope de la compra entera (spec §8).</summary>
    public static readonly TimeSpan EsperaDeVentas = TimeSpan.FromSeconds(5), Tope = TimeSpan.FromSeconds(15), Pausa = TimeSpan.FromMilliseconds(250);

    private record Cliente(int CustomerId, string Email, bool IsActive);
    private record PaginaDeClientes(List<Cliente> Items);
    private record Direccion(string Street, string City, string Country);
    private record LineaDePedido(int ProductId, int Quantity, decimal UnitPrice);
    private record Pedido(int OrderId, DateTime OrderDate, string Status, decimal Total, Direccion? Delivery, List<LineaDePedido> Lines, string? TrackingNumber);

    public async Task<IResult> Comprar(string? clave, Compra recibida, CancellationToken ct)
    {
        Compra compra = recibida.Limpia();
        var errores = ReglasDeCompra.Validar(clave, compra, coleccion);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        if (!seguimiento.Configurado) { logger.LogError("Falta Shop:TrackingKey: la tienda no vende"); throw new ServicioCaido("La tienda"); }

        using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
        tope.CancelAfter(Tope);
        try { return await Hacer(ReglasDeCompra.Clave(clave!, compra), compra, tope.Token); }
        catch (OperationCanceledException ex) when (!ct.IsCancellationRequested) { throw new ServicioCaido("La compra", ex); }
    }

    private async Task<IResult> Hacer(string clave, Compra compra, CancellationToken ct)
    {
        var leerProductos = Productos(ct);
        var paises = coleccion.Envios(await musa.Leer<List<PaisDeOrganizacion>>(Microservices.Customers, "/api/organization/countries", ct));
        var productos = await leerProductos;
        if (paises.Find(p => p.Id == compra.CountryId) is not { } pais) return Campo("CountryId", "No enviamos a ese país.");
        if (compra.Lines!.Where(l => !productos.TryGetValue(l.Code, out var p) || !p.IsActive).Select(l => l.Code).ToList() is { Count: > 0 } retiradas)
            return Conflicto("unavailable", "Una pieza ya no está a la venta.", retiradas);

        if (await ClienteDe(compra, ct) is not { IsActive: true } cliente) return Campo("Email", "No se puede comprar con este correo. Prueba con otro.");

        var pedido = new
        {
            customerId = cliente.CustomerId, delivery = new Direccion(compra.Street!, compra.City!, pais.Name),
            lines = compra.Lines!.Select(l => new { productId = productos[l.Code].ProductId, quantity = l.Quantity })
        };
        for (DateTime limite = DateTime.UtcNow + EsperaDeVentas; ; await Task.Delay(Pausa, ct))
        {
            (int estado, JsonElement cuerpo) = await musa.Enviar(Microservices.Sales, "/api/sales/orders", pedido, clave, ct);
            if (estado is 200 or 201) return await Aceptar(cuerpo.Deserialize<Pedido>(JsonSerializerOptions.Web)!, compra, ct);

            string codigo = cuerpo.TryGetProperty("code", out JsonElement x) ? x.GetString() ?? "" : "";
            if (codigo == "out_of_stock")
            {
                var ahora = await Productos(ct);
                return Conflicto("sold_out", "Se agotó mientras comprabas.", compra.Lines!.Where(l => ahora[l.Code].Stock < l.Quantity).Select(l => l.Code));
            }
            if (codigo == "inactive_reference") return Conflicto("unavailable", "Una pieza ya no está a la venta.", []);
            if (codigo is "in_progress") continue;   // la misma compra, a la vez: la corta el tope de la compra entera
            if (codigo is not "unknown_reference" || DateTime.UtcNow >= limite)
            {
                logger.LogWarning("Sales no aceptó una compra de la tienda: {Estado} {Codigo}", estado, codigo);
                throw new ServicioCaido("Sales");
            }
        }
    }

    /// <summary>Un pedido creado vale solo si cuesta lo que el comprador vio; si no, se cancela y el stock vuelve por su evento.</summary>
    private async Task<IResult> Aceptar(Pedido pedido, Compra compra, CancellationToken ct)
    {
        if (pedido.Status is "Cancelled" or "Failed") return Conflicto("cancelled", "Ese pedido se canceló. Vuelve a confirmar la compra.", []);
        if (pedido.Total == compra.ExpectedTotal || pedido.Status != "Created")
            return Results.Ok(new PedidoCreado(pedido.OrderId, pedido.Status, pedido.Total, seguimiento.Firmar(pedido.OrderId)));

        (int estado, _) = await musa.Enviar(Microservices.Sales, $"/api/sales/orders/{pedido.OrderId}/cancel",
            new { reason = "Tienda: el precio cambió mientras se compraba" }, null, ct);
        if (estado is not (200 or 409)) logger.LogError("No se pudo cancelar el pedido {OrderId}, creado con otro precio: {Estado}", pedido.OrderId, estado);
        return Conflicto("price_changed", "El precio cambió mientras comprabas. No se hizo el pedido.", [], pedido.Total);
    }

    public async Task<IResult> Seguir(int id, string firma, CancellationToken ct)
    {
        if (!seguimiento.EsSuya(id, firma) || await musa.LeerSiExiste<Pedido>(Microservices.Sales, $"/api/sales/orders/{id}", ct) is not { } p)
            return Results.Problem(statusCode: 404, title: "No encontramos ese pedido.");
        var productos = (await Productos(ct)).Values.ToDictionary(x => x.ProductId);
        return Results.Ok(new PedidoSeguido(p.OrderId, p.OrderDate, p.Status, p.Total, p.Delivery?.City ?? "", p.Delivery?.Country ?? "", p.TrackingNumber,
            p.Lines.Select(l => new LineaDeSeguimiento(productos.GetValueOrDefault(l.ProductId)?.ProductCode ?? "", productos.GetValueOrDefault(l.ProductId)?.Name ?? "",
                l.Quantity, l.UnitPrice)).ToList()));
    }

    /// <summary>El cliente de ese correo, tal como está: ni se cambia ni se enseña. Si no existe se crea; si otra petición lo creó antes, vale ese.</summary>
    private async Task<Cliente?> ClienteDe(Compra c, CancellationToken ct)
    {
        if (await Buscar() is { } conocido) return conocido;
        (int estado, JsonElement cuerpo) = await musa.Enviar(Microservices.Customers, "/api/customers/customers",
            new { c.FirstName, c.LastName, c.Email, c.CountryId, c.City, CustomerTypeId = tipoDeCliente }, null, ct);
        if (estado == 201) return cuerpo.Deserialize<Cliente>(JsonSerializerOptions.Web);
        if (estado == 409) return await Buscar();
        logger.LogError("Customers no aceptó a un comprador: {Estado}", estado);   // sin sus datos
        throw new ServicioCaido("Customers");

        async Task<Cliente?> Buscar() => (await musa.Leer<PaginaDeClientes>(Microservices.Customers,
            $"/api/customers/customers?pageSize=100&search={Uri.EscapeDataString(c.Email!)}", ct)).Items.Find(x => x.Email.Equals(c.Email, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Los productos de la colección, también los retirados: un pedido antiguo tiene que poder decir qué llevaba.</summary>
    private async Task<Dictionary<string, ProductoDeCatalogo>> Productos(CancellationToken ct) =>
        (await musa.Leer<List<ProductoDeCatalogo>>(Microservices.Catalog, "/api/catalog/products?includeInactive=true", ct))
            .Where(p => coleccion.Contiene(p.ProductCode)).ToDictionary(p => p.ProductCode, StringComparer.OrdinalIgnoreCase);

    private static IResult Campo(string campo, string mensaje) => Results.ValidationProblem(new Dictionary<string, string[]> { [campo] = [mensaje] });

    /// <summary>409 con «code», para que la web sepa qué enseñar, y las piezas afectadas.</summary>
    private static IResult Conflicto(string codigo, string titulo, IEnumerable<string> piezas, decimal? total = null) => Results.Problem(statusCode: 409, title: titulo,
        extensions: new Dictionary<string, object?> { ["code"] = codigo, ["codes"] = piezas.ToList(), ["total"] = total });
}
