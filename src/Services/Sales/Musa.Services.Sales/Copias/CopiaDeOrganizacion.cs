using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

public class CopiaDeOrganizacion(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<BranchOpened>, IIntegrationMessageHandler<BranchUpdated>,
    IIntegrationMessageHandler<EmployeeHired>, IIntegrationMessageHandler<EmployeeUpdated>
{
    public Task Handle(IntegrationMessage<BranchOpened> m, CancellationToken ct = default) => Sucursal(m.Content.BranchId, m.Content.Name, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<BranchUpdated> m, CancellationToken ct = default) => Sucursal(m.Content.BranchId, m.Content.Name, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<EmployeeHired> m, CancellationToken ct = default) =>
        Empleado(m.Content.EmployeeId, m.Content.BranchId, m.Content.FirstName, m.Content.LastName, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<EmployeeUpdated> m, CancellationToken ct = default) =>
        Empleado(m.Content.EmployeeId, m.Content.BranchId, m.Content.FirstName, m.Content.LastName, m.Content.IsActive, ct);

    private Task Sucursal(int id, string nombre, bool activa, CancellationToken ct) => Aplicar(async db =>
    {
        BranchCopy b = await Fila(db.Branches, id);
        (b.BranchId, b.Name, b.IsActive) = (id, nombre, activa);
    }, ct);

    private Task Empleado(int id, int sucursal, string nombre, string apellido, bool activo, CancellationToken ct) => Aplicar(async db =>
    {
        EmployeeCopy e = await Fila(db.Employees, id);
        (e.EmployeeId, e.BranchId, e.FirstName, e.LastName, e.IsActive) = (id, sucursal, nombre, apellido, activo);
    }, ct);
}
