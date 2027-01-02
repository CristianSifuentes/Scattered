using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class CopiaDeClientes(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<CustomerRegistered>, IIntegrationMessageHandler<CustomerUpdated>
{
    public Task Handle(IntegrationMessage<CustomerRegistered> m, CancellationToken ct = default) =>
        Guardar(m.Content.CustomerId, m.Content.FirstName, m.Content.LastName, m.Content.Email, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<CustomerUpdated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CustomerId, m.Content.FirstName, m.Content.LastName, m.Content.Email, m.Content.IsActive, ct);

    private Task Guardar(int id, string nombre, string apellido, string email, bool activo, CancellationToken ct) => Aplicar(async db =>
    {
        CustomerCopy c = await Fila(db.Customers, id);
        (c.CustomerId, c.FirstName, c.LastName, c.Email, c.IsActive) = (id, nombre, apellido, email, activo);
    }, ct);
}
