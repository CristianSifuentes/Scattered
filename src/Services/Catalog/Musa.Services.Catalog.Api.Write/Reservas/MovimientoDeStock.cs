using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

/// <summary>
/// El ÚNICO sitio que cambia el stock: lo usan las reservas y el ajuste manual (D32, R-ajuste-atomico). La suma la hace la
/// base dentro del UPDATE; leer, sumar en memoria y escribir el total perdía los cambios que entraban en medio.
/// </summary>
public static class MovimientoDeStock
{
    /// <summary>
    /// Mueve el stock de un producto en la transacción en curso, con un UPDATE condicional (nunca negativo). Devuelve stock
    /// anterior, nuevo y precio del día, o null si no se pudo (sin stock suficiente, o retirado al reservar).
    /// </summary>
    public static async Task<(int anterior, int nuevo, decimal precio)?> Mover(CatalogDb db, IDbContextTransaction transaccion, int productId, int delta,
        bool soloActivos = true)
    {
        DbConnection conexion = db.Database.GetDbConnection();
        await using DbCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion.GetDbTransaction();
        comando.CommandText =
            "UPDATE dbo.Products SET Stock = Stock + @delta " +
            "OUTPUT deleted.Stock, inserted.Stock, inserted.Price " +
            "WHERE ProductId = @id AND Stock + @delta >= 0" + (soloActivos ? " AND IsActive = 1" : "");
        AgregarParametro(comando, "@delta", delta);
        AgregarParametro(comando, "@id", productId);
        await using DbDataReader lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync()) return null;
        return (lector.GetInt32(0), lector.GetInt32(1), lector.GetDecimal(2));
    }

    private static void AgregarParametro(DbCommand comando, string nombre, object valor)
    {
        DbParameter p = comando.CreateParameter();
        p.ParameterName = nombre;
        p.Value = valor;
        comando.Parameters.Add(p);
    }
}
