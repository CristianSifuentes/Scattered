using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Customers;

/// <summary>Validaciones de forma comunes (puras). Devuelven errores por campo, como ValidationProblem.</summary>
public static class Forma
{
    public static void Texto(Dictionary<string, string[]> e, string campo, string? valor, int largo, bool obligatorio = true)
    {
        if (string.IsNullOrWhiteSpace(valor)) { if (obligatorio) e[campo] = [$"{campo} es obligatorio."]; }
        else if (valor.Trim().Length > largo) e[campo] = [$"{campo} tiene como máximo {largo} caracteres."];
    }

    /// <summary>Regla R-emails-unicos (forma): un email con usuario, @ y dominio con punto. Único lo garantiza la base.</summary>
    public static void Email(Dictionary<string, string[]> e, string? email)
    {
        Texto(e, "Email", email, 120);
        if (e.ContainsKey("Email")) return;
        string v = email!.Trim();
        int arroba = v.IndexOf('@');
        if (arroba <= 0 || arroba != v.LastIndexOf('@') || !v[(arroba + 1)..].Contains('.') || v.EndsWith('.') || v.Contains(' '))
            e["Email"] = ["El email no es válido."];
    }

    /// <summary>
    /// Regla R-maestro-retirado (D28): lo retirado no se acepta en un alta ni al cambiar la referencia. Lo que ya lo usaba
    /// (<paramref name="anterior"/> igual a <paramref name="id"/>) sigue siendo válido. No opina de lo que no existe.
    /// </summary>
    public static void NoRetirado(Dictionary<string, string[]> e, string campo, string que, int id, int? anterior, bool? activo)
    {
        if (activo == false && anterior != id) e[campo] = [$"{que} {id} está retirado: no se puede usar en algo nuevo."];
    }

    public static void Id(Dictionary<string, string[]> e, string campo, int valor)
    {
        if (valor <= 0) e[campo] = [$"{campo} es obligatorio."];
    }
}
