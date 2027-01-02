using Microsoft.Extensions.FileProviders;

namespace Musa.API.Public;

/// <summary>Musa Web compilada, servida por el gateway: un solo origen para la web y la API, sin CORS.</summary>
public static partial class MusaWeb
{
    /// <summary>Los archivos de una web (Musa Web o la tienda), o null si no está configurada o no se ha compilado.</summary>
    public static IFileProvider? Archivos(IConfiguration configuracion, string clave = "Web:Root") =>
        configuracion[clave] is { Length: > 0 } carpeta && File.Exists(Path.Combine(carpeta, "index.html"))
            ? new PhysicalFileProvider(Path.GetFullPath(carpeta)) : null;

    /// <summary>
    /// Los archivos compilados llevan su huella en el nombre (main-G7DQRPKO.js) y pueden guardarse un año. La página y las fotos
    /// (PINT-101.webp), no: si se guardaran, un cambio no se vería.
    /// </summary>
    public static bool TieneHuella(string archivo) => Huella().IsMatch(archivo);

    [System.Text.RegularExpressions.GeneratedRegex(@"-[A-Z0-9]{8}\.[a-z0-9]+$")]
    private static partial System.Text.RegularExpressions.Regex Huella();

    /// <summary>La página de inicio de esa ruta: la de su idioma, si la web se compiló en varios (/en/…), o la principal.</summary>
    private static IFileInfo PaginaDe(string ruta, IFileProvider web)
    {
        string primero = ruta.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        IFileInfo suya = web.GetFileInfo($"/{primero}/index.html");
        return primero != "" && suya.Exists ? suya : web.GetFileInfo("/index.html");
    }

    public static async Task Responder(HttpContext c, IFileProvider? web)
    {
        string ruta = c.Request.Path.Value ?? "/";
        bool leer = HttpMethods.IsGet(c.Request.Method) || HttpMethods.IsHead(c.Request.Method);
        if (web is null || !leer || c.Request.Path.StartsWithSegments("/api")) { c.Response.StatusCode = 404; return; }

        IFileInfo archivo = web.GetFileInfo(ruta);   // PhysicalFileProvider no sale de su carpeta ni sirve archivos ocultos
        bool existe = archivo.Exists && !archivo.IsDirectory;
        if (!existe && Path.HasExtension(ruta)) { c.Response.StatusCode = 404; return; }   // un script que falta no es la página
        if (!existe) archivo = PaginaDe(ruta, web);   // las rutas de la web las resuelve Angular

        c.Response.ContentType = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider()
            .TryGetContentType(archivo.Name, out string? tipo) ? tipo : "application/octet-stream";
        c.Response.ContentLength = archivo.Length;
        c.Response.Headers.CacheControl = TieneHuella(archivo.Name) ? "public, max-age=31536000, immutable" : "no-cache";
        c.Response.Headers.XContentTypeOptions = "nosniff";
        c.Response.Headers["Referrer-Policy"] = "same-origin";
        c.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
        if (HttpMethods.IsGet(c.Request.Method)) await c.Response.SendFileAsync(archivo);
    }
}
