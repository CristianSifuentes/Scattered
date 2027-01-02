using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>
/// /api/shop (D37): lo único de Musa que ve un comprador. Aquí no hay nada del panel; quién puede llegar lo decide
/// <see cref="PuertaExterior"/>.
/// </summary>
public static class TiendaEndpoints
{
    public const string Base = "/api/shop";

    public static void AddTienda(this IServiceCollection servicios, IConfiguration configuracion)
    {
        string[] Lista(string clave) => configuracion.GetSection(clave).Get<string[]>() ?? [];   // sin lista, no se vende nada
        servicios.AddSingleton(new Coleccion(Lista("Shop:Collection"), Lista("Shop:Countries")));
        servicios.AddHttpClient(ServiciosDeMusa.Cliente);
        servicios.AddScoped<ServiciosDeMusa>();
        servicios.AddSingleton<PausaDeLectura>();
        servicios.AddScoped<Escaparate>();
        servicios.AddSingleton(new Seguimiento(configuracion["Shop:TrackingKey"]));
        servicios.AddScoped(s => new Compras(s.GetRequiredService<Coleccion>(), s.GetRequiredService<ServiciosDeMusa>(), s.GetRequiredService<Seguimiento>(),
            configuracion.GetValue("Shop:CustomerTypeId", 1), s.GetRequiredService<ILogger<Compras>>()));
    }

    public static void MapTienda(this WebApplication app)
    {
        RouteGroupBuilder tienda = app.MapGroup(Base).AddEndpointFilter(async (contexto, siguiente) =>
        {
            try { return await siguiente(contexto); }
            catch (ServicioCaido ex)
            {
                contexto.HttpContext.RequestServices.GetRequiredService<ILogger<ServiciosDeMusa>>().LogWarning(ex, "La tienda no pudo responder");
                return Results.Problem(statusCode: 503, title: "La tienda no responde en este momento. Inténtalo de nuevo en unos segundos.");
            }
        });

        tienda.MapGet("/products", async (Escaparate escaparate, CancellationToken ct) => Results.Ok(await escaparate.Piezas(ct)));

        tienda.MapGet("/products/{code}", async (string code, Coleccion coleccion, Escaparate escaparate, CancellationToken ct) =>
            coleccion.Contiene(code) && (await escaparate.Piezas(ct)).Find(p => p.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) is { } pieza
                ? Results.Ok(pieza)
                : Results.Problem(statusCode: 404, title: "Esa pieza no está en la tienda."));

        tienda.MapGet("/countries", async (Coleccion coleccion, ServiciosDeMusa musa, CancellationToken ct) => Results.Ok(
            coleccion.Envios(await musa.Leer<List<PaisDeOrganizacion>>(DiscoveryServices.Microservices.Customers, "/api/organization/countries", ct))));

        tienda.MapPost("/orders", ([Microsoft.AspNetCore.Mvc.FromHeader(Name = "Idempotency-Key")] string? clave, Compra compra, Compras compras,
            CancellationToken ct) => compras.Comprar(clave, compra, ct));

        tienda.MapGet("/orders/{id:int}/{firma}", (int id, string firma, Compras compras, CancellationToken ct) => compras.Seguir(id, firma, ct));
    }
}
