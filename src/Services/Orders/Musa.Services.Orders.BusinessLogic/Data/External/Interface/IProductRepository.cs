using Musa.Shared.Databases.MongoDb;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace Musa.Services.Orders.BusinessLogic.Data.External;

public interface IProductRepository
{
    Task<string?> GetProductName(int id, CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> UpsertProductName(int id, string name, CancellationToken cancellationToken = default(CancellationToken));
}
