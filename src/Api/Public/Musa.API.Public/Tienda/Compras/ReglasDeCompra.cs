using System.Security.Cryptography;
using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>Las reglas puras de una compra (R-compra-de-invitado). Los largos son los de las tablas de Customers y Sales.</summary>
public static class ReglasDeCompra
{
    public const int MaximoPorPieza = 10, LargoClaveMinimo = 8, LargoClaveMaximo = 100;

    public static Dictionary<string, string[]> Validar(string? clave, Compra c, Coleccion coleccion)
    {
        var e = new Dictionary<string, string[]>();
        void Texto(string campo, string? valor, int largo)
        {
            if (string.IsNullOrWhiteSpace(valor)) e[campo] = ["Este campo es obligatorio."];
            else if (valor.Length > largo) e[campo] = [$"Como máximo {largo} caracteres."];
        }
        if (clave is null || clave.Length is < LargoClaveMinimo or > LargoClaveMaximo) e["Idempotency-Key"] = ["La cabecera Idempotency-Key es obligatoria."];
        Texto("FirstName", c.FirstName, 60); Texto("LastName", c.LastName, 60); Texto("Email", c.Email, 120);
        Texto("Street", c.Street, 200); Texto("City", c.City, 60);
        if (!e.ContainsKey("Email") && !System.Text.RegularExpressions.Regex.IsMatch(c.Email!, @"^[^\s@]+@[^\s@]+\.[^\s@.]+$")) e["Email"] = ["El correo no es válido."];
        if (c.CountryId <= 0) e["CountryId"] = ["Elige un país."];
        if (c.Lines is not { Count: > 0 }) e["Lines"] = ["La bolsa está vacía."];
        else if (c.Lines.Any(l => l?.Code is null || !coleccion.Contiene(l.Code))) e["Lines"] = ["Hay una pieza que no está en la tienda."];
        else if (c.Lines.Any(l => l.Quantity is < 1 or > MaximoPorPieza)) e["Lines"] = [$"De cada pieza se pueden llevar de 1 a {MaximoPorPieza}."];
        else if (c.Lines.GroupBy(l => l.Code, StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) e["Lines"] = ["Cada pieza va una sola vez."];
        return e;
    }

    /// <summary>
    /// La clave que recibe Sales: la del comprador unida a lo que compra. Repetir lo mismo da el mismo pedido; la misma clave
    /// con otra compra es otra compra, y nunca coincide con una clave del panel.
    /// </summary>
    public static string Clave(string clave, Compra c) =>
        "shop-" + Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { clave, compra = c })));
}
