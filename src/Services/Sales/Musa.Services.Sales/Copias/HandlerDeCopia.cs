using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

// Copias locales de Sales (D4, paso 6.1): clientes, sucursales, empleados y productos, tal como los anuncian sus dueños.
// Con ellas, Sales acepta un pedido aunque Customers u Organization estén caídos. Solo los campos que Sales usa.

/// <summary>
/// Los handlers de las copias. El registro de handlers los crea UNA vez: por eso no guardan un DbContext, sino que abren
/// un scope por mensaje. Aplicar el mismo evento dos veces deja la misma fila (además, el inbox lo ignora).
/// </summary>
public abstract class HandlerDeCopia(IServiceScopeFactory scopes)
{
    protected async Task Aplicar(Func<SalesDb, Task> cambio, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        SalesDb db = scope.ServiceProvider.GetRequiredService<SalesDb>();
        await cambio(db);
        await db.SaveChangesAsync(ct);
    }

    protected static async Task<T> Fila<T>(DbSet<T> tabla, int id) where T : class, new()
    {
        T? fila = await tabla.FindAsync(id);
        if (fila is not null) return fila;
        fila = new T();
        tabla.Add(fila);
        return fila;
    }
}
