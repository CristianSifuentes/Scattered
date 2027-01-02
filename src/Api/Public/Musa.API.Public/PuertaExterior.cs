using Microsoft.Extensions.FileProviders;

namespace Musa.API.Public;

/// <summary>
/// La puerta exterior (D34, R-puerta-exterior): lo que llega de fuera de la Mac, por Tailscale, solo puede ver la web y las APIs que
/// la web usa. Es una lista de lo PERMITIDO: una ruta nueva nace cerrada. En local no cambia nada.
/// </summary>
public static class PuertaExterior
{
    private static readonly PathString[] Apis =
        ["/api/catalog/products", "/api/catalog/categories", "/api/customers", "/api/organization", "/api/sales/orders"];

    /// <summary>¿Viene de fuera? Todo lo que no se pida como localhost, o que un intermediario haya reenviado.</summary>
    public static bool EsExterior(string? host, bool reenviada) =>
        reenviada || host?.Trim('[', ']').ToLowerInvariant() is not ("localhost" or "127.0.0.1" or "::1");

    /// <summary>¿Puede llegar a un servicio desde fuera, con ese acceso? Cada uno tiene su lista, y no se suman (D37).</summary>
    public static bool Permitida(Acceso acceso, PathString ruta) => acceso switch
    {
        Acceso.Operador => ApiAbierta(ruta),
        Acceso.Comprador => ruta.StartsWithSegments(Tienda.TiendaEndpoints.Base),
        _ => false
    };

    /// <summary>¿Puede llegar el operador a un servicio desde fuera?</summary>
    public static bool ApiAbierta(PathString ruta) =>
        ruta.Equals("/health", StringComparison.OrdinalIgnoreCase) || Apis.Any(a => ruta.StartsWithSegments(a));

    /// <summary>
    /// Desde fuera, sin un código no se ve nada (D35). Con él, lo permitido a ese acceso sigue su camino y todo lo demás termina
    /// aquí: un archivo de su web, su página de inicio o 404. Nada de lo demás llega a Swagger, a los paneles ni a las rutas
    /// antiguas; y con el código de comprador, tampoco a las del panel (D37).
    /// </summary>
    public static void UsarPuertaExterior(this WebApplication app, IFileProvider? web, IFileProvider? tienda, Accesos accesos)
    {
        static bool Fuera(HttpContext c) => EsExterior(c.Request.Host.Host,
            c.Request.Headers.ContainsKey("X-Forwarded-For") || c.Request.Headers.ContainsKey("X-Forwarded-Host"));
        Acceso De(HttpContext c) => accesos.DePase(c.Request.Cookies[CodigoDeAcceso.Cookie]);
        app.MapWhen(c => Fuera(c) && (De(c) is Acceso.Ninguno || Accesos.EsEntrada(c.Request.Path)), sinPase => sinPase.Run(accesos.Pedir));
        app.MapWhen(c => Fuera(c) && !Permitida(De(c), c.Request.Path), fuera =>
            fuera.Run(c => MusaWeb.Responder(c, De(c) is Acceso.Comprador ? tienda : web)));
    }
}
