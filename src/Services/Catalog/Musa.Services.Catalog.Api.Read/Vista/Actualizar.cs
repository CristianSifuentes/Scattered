using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Musa.Contracts.Catalog;
using Musa.Shared.Databases.MongoDb;

namespace Musa.Services.Catalog.Api.Read;

/// <summary>
/// R-vista-por-version (D57): una ficha entra solo si es más nueva que la que hay. Los mensajes pueden llegar repetidos, en
/// desorden o a la vez: gana siempre la versión mayor, así que no hace falta inbox.
/// </summary>
public static class Actualizar
{
    public static async Task<bool> Aplicar(IFichas fichas, Ficha nueva, CancellationToken ct = default) =>
        await fichas.CambiarSiEsMenor(nueva, ct)
        || await fichas.Agregar(nueva, ct)
        || await fichas.CambiarSiEsMenor(nueva, ct);   // otro la agregó en medio, quizá con una versión menor
}
