using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>Las llamadas de la tienda a los demás servicios, por su nombre en el descubrimiento.</summary>
public class ServiciosDeMusa(IHttpClientFactory http, IServiceDiscovery discovery)
{
    public const string Cliente = "tienda";
    private static readonly TimeSpan Tope = TimeSpan.FromSeconds(5);

    public async Task<T> Leer<T>(string servicio, string ruta, CancellationToken ct, TimeSpan? espera = null)
    {
        using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
        tope.CancelAfter(espera ?? Tope);
        try
        {
            string direccion = await discovery.GetFullAddress(servicio, tope.Token);
            return await http.CreateClient(Cliente).GetFromJsonAsync<T>($"{direccion}{ruta}", tope.Token) ?? throw new ServicioCaido(servicio);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or JsonException or ArgumentException)   // Argument: no está en Consul
        {
            throw new ServicioCaido(servicio, ex);
        }
    }

    /// <summary>
    /// Envía y devuelve el estado con su cuerpo; un 5xx es un servicio caído. El cliente HTTP de Musa repite solo los fallos
    /// pasajeros: aquí no compra dos veces, porque todo lo que se envía se puede repetir (correo único, clave de idempotencia).
    /// </summary>
    public async Task<(int Estado, JsonElement Cuerpo)> Enviar(string servicio, string ruta, object cuerpo, string? clave, CancellationToken ct)
    {
        try
        {
            string direccion = await discovery.GetFullAddress(servicio, ct);
            using var peticion = new HttpRequestMessage(HttpMethod.Post, $"{direccion}{ruta}") { Content = JsonContent.Create(cuerpo) };
            if (clave is not null) peticion.Headers.Add("Idempotency-Key", clave);
            using HttpResponseMessage r = await http.CreateClient(Cliente).SendAsync(peticion, ct);
            if ((int)r.StatusCode >= 500) throw new ServicioCaido(servicio);
            return ((int)r.StatusCode, await r.Content.ReadFromJsonAsync<JsonElement>(ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or ArgumentException)
        {
            throw new ServicioCaido(servicio, ex);
        }
    }

    /// <summary>Lee, o null si responde 404.</summary>
    public async Task<T?> LeerSiExiste<T>(string servicio, string ruta, CancellationToken ct) where T : class
    {
        try { return await Leer<T>(servicio, ruta, ct); }
        catch (ServicioCaido ex) when (ex.InnerException is HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound }) { return null; }
    }
}
