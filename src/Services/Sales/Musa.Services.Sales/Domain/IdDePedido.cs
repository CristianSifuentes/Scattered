using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

/// <summary>D8: el OrderId entero de Musa y el Guid del event store, con una correspondencia fija de ida y vuelta.</summary>
public static class IdDePedido
{
    private static readonly byte[] Marca = "MUSASALE"u8.ToArray();   // 8 bytes: distingue los Guid de Sales

    public static Guid AGuid(int orderId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(orderId).CopyTo(bytes, 0);
        Marca.CopyTo(bytes, 8);
        return new Guid(bytes);
    }

    public static int AEntero(Guid id)
    {
        byte[] bytes = id.ToByteArray();
        if (!bytes.AsSpan(8).SequenceEqual(Marca)) throw new ArgumentException($"{id} no es un pedido de Sales");
        return BitConverter.ToInt32(bytes, 0);
    }
}
