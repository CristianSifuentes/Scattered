using Musa.Contracts.Catalog;

namespace Musa.Services.Catalog.Api.Read;

public class AlCambiarUnProducto(VistaDelCatalogo vista) : IIntegrationMessageHandler<ProductSnapshot>
{
    public Task Handle(IntegrationMessage<ProductSnapshot> m, CancellationToken ct = default) => Actualizar.Aplicar(vista, Ficha.De(m.Content), ct);
}
