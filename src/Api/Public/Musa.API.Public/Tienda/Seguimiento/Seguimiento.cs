using System.Security.Cryptography;
using System.Text;

namespace Musa.API.Public.Tienda;

/// <summary>
/// R-seguimiento-propio (D39): los números de pedido son seguidos, así que el enlace lleva además una firma que solo sabe hacer
/// el servidor. No se guarda nada. Sin una clave larga no hay firmas, y la tienda no vende. Cambiarla invalida todos los enlaces.
/// </summary>
public class Seguimiento(string? clave)
{
    public const int LargoMinimo = 32;
    private readonly byte[] _clave = Encoding.UTF8.GetBytes(clave?.Trim() ?? "");

    public bool Configurado => _clave.Length >= LargoMinimo;

    /// <summary>128 bits: no se acierta probando.</summary>
    public string Firmar(int pedido) => Configurado
        ? Convert.ToHexStringLower(HMACSHA256.HashData(_clave, Encoding.UTF8.GetBytes($"musa-seguimiento-v1:{pedido}")).AsSpan(0, 16))
        : throw new InvalidOperationException("Falta Shop:TrackingKey");

    public bool EsSuya(int pedido, string? firma) => Configurado && firma is { Length: 32 } &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(firma), Encoding.UTF8.GetBytes(Firmar(pedido)));
}
