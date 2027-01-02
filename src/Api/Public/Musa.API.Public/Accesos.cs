namespace Musa.API.Public;

/// <summary>
/// Los dos códigos de la puerta exterior (D35 y D37, R-puerta-de-la-tienda): el que se escribe decide qué se abre. El de
/// operador, Musa Web y las rutas del panel; el de comprador, solo la tienda. Si falta uno o son iguales, la tienda está
/// cerrada: un descuido no la abre, ni convierte a un comprador en operador.
/// </summary>
public class Accesos(string? operador, string? comprador)
{
    private readonly CodigoDeAcceso _operador = new(operador), _comprador = new(comprador);

    public bool TiendaAbierta => _operador.Configurado && _comprador.Configurado && !_operador.EsCorrecto(comprador);

    public Acceso DeCodigo(string? intento) =>
        _operador.EsCorrecto(intento) ? Acceso.Operador : TiendaAbierta && _comprador.EsCorrecto(intento) ? Acceso.Comprador : Acceso.Ninguno;

    public Acceso DePase(string? pase) =>
        _operador.PaseValido(pase) ? Acceso.Operador : TiendaAbierta && _comprador.PaseValido(pase) ? Acceso.Comprador : Acceso.Ninguno;

    /// <summary>Lo que se guarda en el navegador de quien entró con ese acceso.</summary>
    public string? Pase(Acceso acceso) => acceso switch
    {
        Acceso.Operador => _operador.Pase,
        Acceso.Comprador => _comprador.Pase,
        _ => null
    };

    /// <summary>Atiende a quien aún no tiene pase, o quiere cambiarlo: enseña el formulario o comprueba su código. Nada más.</summary>
    public async Task Pedir(HttpContext c)
    {
        c.Response.Headers.CacheControl = "no-store";
        c.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'";
        if (!_operador.Configurado) { c.Response.StatusCode = 403; await c.Response.WriteAsync("La demostración está cerrada."); return; }

        bool entra = HttpMethods.IsPost(c.Request.Method) && EsEntrada(c.Request.Path);
        if (entra && c.Request.HasFormContentType && c.Request.ContentLength is <= 1024)
        {
            if (Pase(DeCodigo((await c.Request.ReadFormAsync())["codigo"])) is { } pase)
            {
                c.Response.Cookies.Append(CodigoDeAcceso.Cookie, pase,
                    new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromHours(12) });
                c.Response.Redirect("/"); return;
            }
            await Task.Delay(500);
        }
        c.Response.StatusCode = 401;
        if (c.Request.Path.StartsWithSegments("/api") || c.Request.Path.StartsWithSegments("/health")) return;   // a la web le basta el 401
        c.Response.ContentType = "text/html; charset=utf-8";
        await c.Response.WriteAsync(CodigoDeAcceso.Pagina(entra));
    }

    public static bool EsEntrada(PathString ruta) => ruta.Equals(CodigoDeAcceso.Ruta, StringComparison.OrdinalIgnoreCase);
}
