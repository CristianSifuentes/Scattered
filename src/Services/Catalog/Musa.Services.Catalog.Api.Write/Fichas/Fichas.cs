using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;

namespace Musa.Services.Catalog;

/// <summary>
/// Las fichas que Catalog.Api.Read enseña (D57). No pasan por el outbox: SQL Server numera cada cambio (RowVersion) y el relevo
/// pregunta qué productos tienen un número mayor que el último anunciado. Así nada se pierde —el cambio y su número son la
/// misma fila— y mil ventas de una pieza en un segundo son UNA ficha. La primera versión guardaba una por cambio en el outbox:
/// con carga lo duplicaba, Read iba un minuto atrasado y también los avisos de Sales (medido el 01/01/2027).
/// </summary>
public static class Fichas
{
    public const int Lote = 500;

    /// <summary>
    /// Los siguientes cambios por anunciar. MIN_ACTIVE_ROWVERSION deja fuera lo que aún está en una transacción abierta: sin eso,
    /// una que termina tarde quedaría con un número menor que el cursor y nunca se anunciaría.
    /// </summary>
    public static Task<List<ProductSnapshot>> Pendientes(CatalogDb db, long desde, CancellationToken ct) => db.Database.SqlQuery<ProductSnapshot>($"""
        SELECT TOP ({Lote}) p.ProductId, p.ProductCode, p.Name, p.CategoryId, c.Name AS CategoryName, p.Price, p.Stock, p.Description, p.IsActive,
               CAST(p.RowVersion AS BIGINT) AS Version
        FROM dbo.Products p JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
        WHERE p.RowVersion > CAST({desde} AS BINARY(8)) AND p.RowVersion < MIN_ACTIVE_ROWVERSION()
        ORDER BY p.RowVersion
        """).ToListAsync(ct);

    public static async Task<long> Cursor(CatalogDb db, CancellationToken ct) =>
        (await db.Database.SqlQuery<long>($"SELECT LastVersion AS Value FROM dbo.ReadModelCursor").ToListAsync(ct)).Single();

    /// <summary>Avanza solo si nadie lo movió mientras se publicaba: reconstruir lo pone a 0 y eso no se debe pisar.</summary>
    public static Task Avanzar(CatalogDb db, long desde, long hasta, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync($"UPDATE dbo.ReadModelCursor SET LastVersion = {hasta} WHERE LastVersion = {desde}", ct);

    /// <summary>
    /// El nombre de la categoría va dentro de cada ficha: al cambiar, sus productos necesitan un número nuevo. Se llama ANTES de
    /// guardar la categoría, para tomar los bloqueos en el orden de las demás escrituras (producto y luego categoría).
    /// </summary>
    public static Task RenovarVersiones(CatalogDb db, int categoria) =>
        db.Database.ExecuteSqlAsync($"UPDATE dbo.Products SET CategoryId = CategoryId WHERE CategoryId = {categoria}");

    /// <summary>Anunciar todo otra vez, para llenar o reconstruir la vista. Solo de servicio a servicio, como las reservas.</summary>
    public static void MapFichas(this WebApplication app) =>
        app.MapPost("/api/catalog/read-model/rebuild", async (CatalogDb db) =>
        {
            await db.Database.ExecuteSqlAsync($"UPDATE dbo.ReadModelCursor SET LastVersion = 0");
            return Results.Accepted(null, new { total = await db.Products.CountAsync() });
        });
}
