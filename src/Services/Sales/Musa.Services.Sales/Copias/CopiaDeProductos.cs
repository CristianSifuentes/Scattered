using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

/// <summary>
/// Productos: ProductCreated trae la foto completa; ProductUpdated solo detalles; PriceChanged solo precio; ProductRetired
/// solo el retiro (anexo: cada dato tiene un solo evento que lo cambia). Un cambio sobre un producto que la copia no tiene
/// es un error visible: se reintenta y termina en la cola de muertos, en vez de inventar datos.
/// </summary>
public class CopiaDeProductos(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<ProductCreated>, IIntegrationMessageHandler<ProductUpdated>,
    IIntegrationMessageHandler<PriceChanged>, IIntegrationMessageHandler<ProductRetired>,
    IIntegrationMessageHandler<ProductReactivated>
{
    public Task Handle(IntegrationMessage<ProductCreated> m, CancellationToken ct = default) => Aplicar(async db =>
    {
        ProductCopy p = await Fila(db.Products, m.Content.ProductId);
        (p.ProductId, p.ProductCode, p.Name, p.Price, p.IsActive) =
            (m.Content.ProductId, m.Content.ProductCode, m.Content.Name, m.Content.Price, m.Content.IsActive);
    }, ct);

    public Task Handle(IntegrationMessage<ProductUpdated> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => (p.ProductCode, p.Name) = (m.Content.ProductCode, m.Content.Name), ct);
    public Task Handle(IntegrationMessage<PriceChanged> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.Price = m.Content.NewPrice, ct);
    public Task Handle(IntegrationMessage<ProductRetired> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.IsActive = false, ct);
    public Task Handle(IntegrationMessage<ProductReactivated> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.IsActive = true, ct);

    private Task Existente(int id, Action<ProductCopy> cambio, CancellationToken ct) => Aplicar(async db =>
        cambio(await db.Products.FindAsync([id], ct)
               ?? throw new InvalidOperationException($"La copia no tiene el producto {id}: falta su ProductCreated")), ct);
}
