using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Musa.Contracts.Catalog;
using Musa.Shared.Databases.MongoDb;

namespace Musa.Services.Catalog.Api.Read;

public class AlCambiarUnProducto(VistaDelCatalogo vista) : IIntegrationMessageHandler<ProductSnapshot>
{
    public Task Handle(IntegrationMessage<ProductSnapshot> m, CancellationToken ct = default) => Actualizar.Aplicar(vista, Ficha.De(m.Content), ct);
}
