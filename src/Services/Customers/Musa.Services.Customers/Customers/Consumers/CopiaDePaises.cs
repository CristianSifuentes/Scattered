using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>Mantiene la copia de países. Se crea una vez (registro de handlers): abre un scope por mensaje.</summary>
public class CopiaDePaises(IServiceScopeFactory scopes) :
    IIntegrationMessageHandler<CountryCreated>, IIntegrationMessageHandler<CountryUpdated>,
    IIntegrationMessageHandler<CountryRetired>, IIntegrationMessageHandler<CountryReactivated>
{
    public Task Handle(IntegrationMessage<CountryCreated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CountryId, m.Content.CountryCode, m.Content.Name, ct);
    public Task Handle(IntegrationMessage<CountryUpdated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CountryId, m.Content.CountryCode, m.Content.Name, ct);

    public Task Handle(IntegrationMessage<CountryRetired> m, CancellationToken ct = default) => Activar(m.Content.CountryId, false, ct);
    public Task Handle(IntegrationMessage<CountryReactivated> m, CancellationToken ct = default) => Activar(m.Content.CountryId, true, ct);

    /// <summary>Si la copia aún no tiene el país (su CountryCreated no llegó), es un error visible: reintentos y cola de muertos.</summary>
    private async Task Activar(int id, bool activo, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        CustomersDb db = scope.ServiceProvider.GetRequiredService<CustomersDb>();
        CountryCopy pais = await db.Countries.FindAsync([id], ct)
                           ?? throw new InvalidOperationException($"La copia no tiene el país {id}: falta su CountryCreated");
        pais.IsActive = activo;
        await db.SaveChangesAsync(ct);
    }

    private async Task Guardar(int id, string codigo, string nombre, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        CustomersDb db = scope.ServiceProvider.GetRequiredService<CustomersDb>();
        CountryCopy? pais = await db.Countries.FindAsync([id], ct);
        if (pais is null) db.Countries.Add(pais = new CountryCopy { CountryId = id });
        (pais.CountryCode, pais.Name) = (codigo, nombre);
        await db.SaveChangesAsync(ct);
    }
}
