using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

/// <summary>
/// Lo que se ve al mirar la tienda (D58): sale de Catalog.Api.Read, que puede ir un poco atrasado. Si no responde o su vista no
/// está completa, de Catalog.Api.Write (R-lectura-con-respaldo, D59). Comprar no pasa por aquí: va siempre a Write.
/// </summary>
public class Escaparate(Coleccion coleccion, ServiciosDeMusa musa, PausaDeLectura pausa, ILogger<Escaparate> logger)
{
    private static readonly TimeSpan EsperaDeRead = TimeSpan.FromSeconds(2);

    public async Task<List<Pieza>> Piezas(CancellationToken ct)
    {
        if (!pausa.Activa)
        {
            try
            {
                var fichas = await musa.Leer<List<FichaDeCatalogo>>(Microservices.CatalogRead, "/api/catalog/products", ct, EsperaDeRead);
                return coleccion.Elegir(fichas);
            }
            catch (ServicioCaido ex)
            {
                pausa.Empezar();
                logger.LogWarning(ex, "Escaparate: Catalog.Api.Read no respondió; se lee de Write durante {Segundos} s", PausaDeLectura.Duracion.TotalSeconds);
            }
        }
        var productos = musa.Leer<List<ProductoDeCatalogo>>(Microservices.Catalog, "/api/catalog/products", ct);
        var categorias = musa.Leer<List<CategoriaDeCatalogo>>(Microservices.Catalog, "/api/catalog/categories", ct);
        await Task.WhenAll(productos, categorias);
        return coleccion.Elegir(await productos, await categorias);
    }
}
