using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Musa.Contracts.Catalog;
using Musa.Shared.Databases.MongoDb;

namespace Musa.Services.Catalog.Api.Read;

/// <summary>Dónde viven las fichas. Una interfaz para probar la regla de la versión sin MongoDB.</summary>
public interface IFichas
{
    /// <summary>Cambia la ficha si existe con una versión menor. Falso si no existe o si la que hay es igual o más nueva.</summary>
    Task<bool> CambiarSiEsMenor(Ficha ficha, CancellationToken ct);
    /// <summary>Agrega la ficha. Falso si ya existe.</summary>
    Task<bool> Agregar(Ficha ficha, CancellationToken ct);
}
