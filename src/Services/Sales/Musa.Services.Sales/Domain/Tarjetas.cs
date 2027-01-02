using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>
/// A-tarjeta-en-notas (D13): Sales no guarda tarjetas. Un número de 13 a 19 dígitos (con espacios o guiones) que pasa
/// el algoritmo de Luhn se reemplaza antes de guardar. Así una tarjeta escrita en Notes nunca llega al event store.
/// </summary>
public static partial class Tarjetas
{
    public const string Reemplazo = "[tarjeta eliminada]";

    [GeneratedRegex(@"(?<!\d)(?:\d[ -]?){12,18}\d(?!\d)")]
    private static partial Regex Candidato();

    public static string? Limpiar(string? texto) => texto is null ? null :
        Candidato().Replace(texto, m => Luhn(new string(m.Value.Where(char.IsDigit).ToArray())) ? Reemplazo : m.Value);

    public static bool Luhn(string digitos)
    {
        int suma = 0;
        bool doble = false;
        for (int i = digitos.Length - 1; i >= 0; i--)
        {
            int d = digitos[i] - '0';
            if (doble && (d *= 2) > 9) d -= 9;
            suma += d;
            doble = !doble;
        }
        return digitos.Length >= 13 && suma % 10 == 0;
    }
}
